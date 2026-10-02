using Application.DTOs;
using Application.Interfaces.Services;
using Domain.Common;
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

    private readonly ApplicationDbContext _db;
    private readonly IStorageService _storage;
    private readonly ISecureRandomService _random;
    private readonly ILogger<ModelsController> _logger;
    private readonly IStaffAudit _audit;

    public ModelsController(
        ApplicationDbContext db,
        IStorageService storage,
        ISecureRandomService random,
        ILogger<ModelsController> logger,
        IStaffAudit audit)
    {
        _db = db;
        _storage = storage;
        _random = random;
        _logger = logger;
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

    /// <summary>POST /api/v1/admin/upload-character-model (giữ tạm cho trang cũ — V08 xoá).</summary>
    [HttpPost("/api/v1/admin/upload-character-model")]
    [RequestSizeLimit(10 * 1024 * 1024)] // 10MB limit
    public async Task<IActionResult> UploadCharacterModel(IFormFile file, CancellationToken ct)
    {
        if (file == null || file.Length == 0) return BadRequest(new { message = "No file provided." });
        if (file.Length > 10 * 1024 * 1024) return BadRequest(new { message = "File exceeds 10MB limit." });

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var fileBytes = ms.ToArray();

        var validationResult = FileValidator.Validate3DModel(fileBytes, file.FileName);
        if (!validationResult.IsSuccess)
        {
            _logger.LogWarning("Blocked malicious/invalid 3D model upload: {Reason}", validationResult.Error);
            return BadRequest(new { message = validationResult.Error });
        }

        var hash = _random.GenerateFileHash(Convert.ToBase64String(fileBytes));
        var key = $"characters/model-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}-{hash[..8]}.glb";

        var url = await _storage.UploadAsync(fileBytes, key, validationResult.Value!, ct);
        if (url == null) return StatusCode(500, new { message = "Failed to upload to storage." });

        await _audit.LogAsync(StaffAuditActions.ModelFileUploaded, "model", key, file.FileName, ct: ct);
        return Ok(new { url });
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
