using System.Security.Cryptography;
using Application.DTOs;
using Application.Interfaces.Services;
using Domain.Constants;
using Domain.Entities;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApi.Security;

namespace WebApi.Controllers.Admin;

/// <summary>V07 — model 3D (bảng characters), thay cho endpoint <c>characters</c> cũ (01-CONTRACTS C.3 "Model 3D").</summary>
[Route("api/v1/admin/models")]
[Authorize(Policy = StaffPolicies.Manager)]
public class ModelsController : StaffControllerBase
{
    private const int MaxPageSize = 100;
    private const string GlbContentType = "model/gltf-binary";
    private static readonly byte[] GlbMagic = "glTF"u8.ToArray();

    private static long MaxModelBytes =>
        long.TryParse(Environment.GetEnvironmentVariable("R2_MODEL_MAX_BYTES"), out var v) && v > 0 ? v : 50L * 1024 * 1024;

    private readonly ApplicationDbContext _db;
    private readonly IStorageService _storage;
    private readonly IStaffAudit _audit;

    public ModelsController(ApplicationDbContext db, IStorageService storage, IStaffAudit audit)
    {
        _db = db;
        _storage = storage;
        _audit = audit;
    }

    /// <summary>GET /api/v1/admin/models?search=&amp;page=&amp;pageSize=</summary>
    [HttpGet("")]
    public async Task<IActionResult> List(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = _db.Characters.AsNoTracking().Where(c => !c.IsDeleted);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(s));
        }

        var total = await query.CountAsync(ct);
        var models = await query
            .Include(c => c.ProductsAsModel)
            .OrderByDescending(c => c.UpdatedAt).ThenBy(c => c.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);

        return Ok(new
        {
            items = models.Select(c => ToDto(c, LinkedDoll(c))).ToList(),
            total,
            page,
            pageSize
        });
    }

    /// <summary>GET /api/v1/admin/models/{id}</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var model = await LoadAsync(id, tracking: false, ct);
        return Ok(ToDto(model, LinkedDoll(model)));
    }

    /// <summary>POST /api/v1/admin/models — tạo model chưa có file.</summary>
    [HttpPost("")]
    public async Task<IActionResult> Create([FromBody] CreateModelRequest req, CancellationToken ct)
    {
        var regionName = await RegionNameAsync(req.RegionId, ct);
        Character model;
        try
        {
            model = Character.CreateEmpty(req.Name, req.Description, req.RegionId, regionName);
        }
        catch (ArgumentException ex)
        {
            throw new AppException("VALIDATION_ERROR", 400, ex.Message);
        }

        _db.Characters.Add(model);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.ModelCreated, "model", model.Id.ToString(), model.Name, ct: ct);

        return StatusCode(201, ToDto(model, null));
    }

    /// <summary>PUT /api/v1/admin/models/{id}</summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateModelRequest req, CancellationToken ct)
    {
        var model = await LoadAsync(id, tracking: true, ct);
        var regionName = await RegionNameAsync(req.RegionId, ct);
        try
        {
            model.UpdateDetails(req.Name, req.Description, req.RegionId, regionName, req.ModelScale, req.ModelPositionY);
        }
        catch (ArgumentException ex)
        {
            throw new AppException("VALIDATION_ERROR", 400, ex.Message);
        }

        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.ModelUpdated, "model", model.Id.ToString(), model.Name, ct: ct);
        return Ok(ToDto(model, LinkedDoll(model)));
    }

    /// <summary>DELETE /api/v1/admin/models/{id} — 409 MODEL_IN_USE nếu đang gắn búp bê (kể cả búp bê đã xoá).</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var model = await LoadAsync(id, tracking: true, ct);
        var inUse = await _db.Products.AnyAsync(p => p.ModelId == id, ct);
        if (inUse)
            throw new AppException("MODEL_IN_USE", 409, "Model is linked to a doll. Unlink it first.");

        model.SoftDelete();
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.ModelDeleted, "model", model.Id.ToString(), model.Name, ct: ct);
        return NoContent();
    }

    /// <summary>POST /api/v1/admin/models/{id}/upload-url — URL ký sẵn 15 phút để trình duyệt PUT file .glb lên R2.</summary>
    [HttpPost("{id:guid}/upload-url")]
    public async Task<IActionResult> CreateUploadUrl(Guid id, [FromBody] ModelUploadUrlRequest req, CancellationToken ct)
    {
        var model = await LoadAsync(id, tracking: false, ct);
        if (!string.Equals(Path.GetExtension(req.FileName), ".glb", StringComparison.OrdinalIgnoreCase))
            throw new AppException("MODEL_FILE_INVALID", 400, "Only .glb files are allowed.");
        if (req.SizeBytes <= 0 || req.SizeBytes > MaxModelBytes)
            throw new AppException("MODEL_FILE_TOO_LARGE", 400, "Model file is too large.", new { maxBytes = MaxModelBytes });

        var key = $"models/{model.Id}/{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant()}.glb";
        var expiresAt = DateTime.UtcNow.AddMinutes(15);
        var url = _storage.GeneratePreSignedUrl(key, GlbContentType, TimeSpan.FromMinutes(15)); // ném STORAGE_NOT_CONFIGURED nếu thiếu R2
        return Ok(new ModelUploadUrlResponse(url, key, GlbContentType, expiresAt));
    }

    /// <summary>
    /// POST /api/v1/admin/models/{id}/confirm-upload — server tự kiểm object trên R2 (kích thước, chữ ký glTF 2.0)
    /// rồi mới gắn vào model; sai thì xoá object.
    /// </summary>
    [HttpPost("{id:guid}/confirm-upload")]
    public async Task<IActionResult> ConfirmUpload(Guid id, [FromBody] ConfirmModelUploadRequest req, CancellationToken ct)
    {
        var model = await LoadAsync(id, tracking: true, ct);
        var prefix = $"models/{model.Id}/";
        if (string.IsNullOrWhiteSpace(req.Key) || !req.Key.StartsWith(prefix, StringComparison.Ordinal) || req.Key.Contains(".."))
            throw new AppException("VALIDATION_ERROR", 400, "Invalid key.");

        var info = await _storage.GetObjectInfoAsync(req.Key, ct)
            ?? throw new AppException("MODEL_FILE_INVALID", 400, "Uploaded file not found.");
        if (info.SizeBytes > MaxModelBytes)
        {
            await _storage.DeleteAsync(req.Key, ct);
            throw new AppException("MODEL_FILE_TOO_LARGE", 400, "Model file is too large.", new { maxBytes = MaxModelBytes });
        }

        // GLB: 4 byte "glTF" + uint32 little-endian version = 2.
        var head = await _storage.ReadHeadAsync(req.Key, 12, ct);
        if (head.Length < 12 || !head.AsSpan(0, 4).SequenceEqual(GlbMagic) || BitConverter.ToUInt32(head, 4) != 2)
        {
            await _storage.DeleteAsync(req.Key, ct);
            throw new AppException("MODEL_FILE_INVALID", 400, "File is not a valid glTF 2.0 binary.");
        }

        var oldKey = model.ModelKey;
        model.AttachFile(_storage.GetPublicUrl(req.Key), req.Key, info.SizeBytes, DateTime.UtcNow);
        await _db.SaveChangesAsync(ct);

        // Chỉ xoá file cũ do luồng này tạo (prefix models/) — KHÔNG đụng /models/nangtam.glb hay key characters/… cũ.
        if (!string.IsNullOrEmpty(oldKey) && oldKey != req.Key && oldKey.StartsWith("models/", StringComparison.Ordinal))
            await _storage.DeleteAsync(oldKey, ct); // best-effort; DeleteAsync tự log lỗi

        await _audit.LogAsync(StaffAuditActions.ModelFileUploaded, "model", model.Id.ToString(), $"{info.SizeBytes} bytes", ct: ct);
        return Ok(ToDto(model, LinkedDoll(model)));
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    private async Task<Character> LoadAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = _db.Characters.Include(c => c.ProductsAsModel).AsQueryable();
        if (!tracking) query = query.AsNoTracking();
        return await query.FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted, ct)
            ?? throw new AppException("NOT_FOUND", 404, "Model not found.");
    }

    private async Task<string> RegionNameAsync(Guid? regionId, CancellationToken ct)
    {
        if (regionId == null) return string.Empty;
        var name = await _db.Regions.AsNoTracking().Where(r => r.Id == regionId).Select(r => r.Name).FirstOrDefaultAsync(ct);
        return name ?? throw new AppException("NOT_FOUND", 404, "Region not found.");
    }

    private static LinkedDollRef? LinkedDoll(Character c) =>
        c.ProductsAsModel.Select(p => new LinkedDollRef(p.Id, p.Name)).FirstOrDefault();

    internal static ModelDto ToDto(Character c, LinkedDollRef? linkedDoll) => new(
        c.Id, c.Name, c.Description, c.RegionId,
        string.IsNullOrWhiteSpace(c.ModelUrl) ? null : c.ModelUrl,
        c.HasFile, c.ModelSizeBytes, c.ModelUploadedAt, c.ModelScale, c.ModelPositionY,
        linkedDoll, c.UpdatedAt);
}
