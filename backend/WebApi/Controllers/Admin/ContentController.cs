using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Domain.Common;
using WebApi.Middleware;
using WebApi.Security;
using Application.Interfaces.Persistence;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Domain.Constants;
using Domain.Exceptions;

namespace WebApi.Controllers.Admin;

[Route("api/v1/admin")]
[Authorize(Policy = StaffPolicies.Manager)]
public class ContentController : StaffControllerBase
{
    private readonly ILogger<ContentController> _logger;
    private readonly IUnitOfWork _uow;
    private readonly IStaffAudit _audit;
    private readonly IStorageService _storage;
    private readonly WebApi.Services.CommonsImageClient _commons;

    public ContentController(
        ILogger<ContentController> logger,
        IUnitOfWork uow,
        IStaffAudit audit,
        IStorageService storage,
        WebApi.Services.CommonsImageClient commons)
    {
        _logger = logger;
        _uow = uow;
        _audit = audit;
        _storage = storage;
        _commons = commons;
    }

    // \u2500\u2500 Checkpoint management \u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500

    /// <summary>GET /api/v1/admin/checkpoints — list checkpoints with optional filters.</summary>
    [HttpGet("checkpoints")]
    public async Task<IActionResult> GetCheckpoints(
        [FromQuery] string? search,
        [FromQuery] Guid? regionId,
        [FromQuery] bool? isActive,
        [FromQuery] string? provinceCode = null,
        [FromQuery] bool? isPublished = null,
        [FromQuery] string? placeType = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = _uow.Checkpoints.Query().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(provinceCode))
            query = query.Where(c => c.RegionEntity != null && c.RegionEntity.ProvinceCode == provinceCode.ToUpperInvariant());
        if (isPublished.HasValue)
            query = query.Where(c => c.IsPublished == isPublished.Value);
        var pt = ParsePlaceType(placeType);
        if (pt.HasValue)
            query = query.Where(c => c.PlaceType == pt.Value);

        if (!string.IsNullOrEmpty(search))
        {
            var s = search.ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(s) || (c.NameVi != null && c.NameVi.ToLower().Contains(s))
                                     || c.Region.ToLower().Contains(s));
        }
        if (regionId.HasValue)
            query = query.Where(c => c.RegionId == regionId.Value);
        if (isActive.HasValue)
            query = query.Where(c => c.IsActive == isActive.Value);

        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderBy(c => c.RegionEntity != null ? c.RegionEntity.SortOrder : int.MaxValue)
            .ThenBy(c => c.Region).ThenBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new
            {
                c.Id, c.Name, c.NameVi, c.Region, c.RegionId, c.Latitude, c.Longitude,
                c.Radius, c.IsActive, c.StoryAssetUrl, c.CreatedAt,
                RegionName = c.RegionEntity != null ? c.RegionEntity.Name : c.Region,
                ProvinceCode = c.RegionEntity != null ? c.RegionEntity.ProvinceCode : null,
                c.PlaceType, c.SummaryEn, c.SummaryVi, c.StoryEn, c.StoryVi, c.Sources,
                c.SortOrder, c.IsPublished, c.Slug, ImageCount = c.Images.Count
            })
            .ToListAsync(ct);
        // V3-10: place_type trả chuỗi thường như hợp đồng (spot|complex|town|vast).
        var checkpoints = rows.Select(c => new
        {
            c.Id, c.Name, c.NameVi, c.Region, c.RegionId, c.Latitude, c.Longitude,
            c.Radius, c.IsActive, c.StoryAssetUrl, c.CreatedAt, c.RegionName, c.ProvinceCode,
            PlaceType = c.PlaceType.ToDb(), c.SummaryEn, c.SummaryVi, c.StoryEn, c.StoryVi, c.Sources,
            c.SortOrder, c.IsPublished, c.Slug, c.ImageCount
        });

        return Ok(new { checkpoints, total, page, pageSize });
    }

    /// <summary>GET /api/v1/admin/checkpoints/{id} — V3-18: đủ nội dung + ảnh (kể cả chưa công khai) cho form sửa.</summary>
    [HttpGet("checkpoints/{id:guid}")]
    public async Task<IActionResult> GetCheckpoint(Guid id, CancellationToken ct)
    {
        var c = await _uow.Checkpoints.Query().AsNoTracking()
            .Include(x => x.RegionEntity).Include(x => x.Images)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c == null) return NotFound();
        return Ok(new
        {
            c.Id, c.Name, c.NameVi, c.Region, c.RegionId, RegionName = c.RegionEntity?.Name ?? c.Region,
            ProvinceCode = c.RegionEntity?.ProvinceCode, c.Latitude, c.Longitude, c.Radius, c.IsActive,
            c.StoryAssetUrl, c.CreatedAt, PlaceType = c.PlaceType.ToDb(), c.SummaryEn, c.SummaryVi,
            c.StoryEn, c.StoryVi, c.Sources, c.SortOrder, c.IsPublished, c.Slug,
            Images = c.Images.OrderBy(i => i.SortOrder).Select(i => new
            {
                i.Id, i.SortOrder, i.Width, i.Height, i.AltEn, i.AltVi, i.Credit, i.License, i.SourceUrl,
                Url = _storage.GetPublicUrl(i.R2Key),
                ThumbUrl = i.ThumbR2Key is null ? null : _storage.GetPublicUrl(i.ThumbR2Key),
            }),
        });
    }

    /// <summary>POST /api/v1/admin/checkpoints — create a new checkpoint.</summary>
    [HttpPost("checkpoints")]
    public async Task<IActionResult> CreateCheckpoint(
        [FromBody] CreateCheckpointRequest req, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        // Resolve display region name from entity if not provided
        var regionName = req.Region;
        if (req.RegionId.HasValue && string.IsNullOrWhiteSpace(regionName))
        {
            var regionEntity = await _uow.Regions.Query()
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == req.RegionId.Value, ct);
            if (regionEntity == null)
                return BadRequest(new { message = "RegionId not found." });
            regionName = regionEntity.Name;
        }

        var placeType = ParsePlaceType(req.PlaceType) ?? PlaceType.Spot;
        var checkpoint = Checkpoint.Create(
            req.Name, req.Latitude, req.Longitude,
            req.Radius ?? placeType.DefaultRadiusMeters(), regionName,
            storyAssetUrl: req.StoryAssetUrl,
            regionId: req.RegionId, nameVi: req.NameVi,
            placeType: placeType, summaryEn: req.SummaryEn, summaryVi: req.SummaryVi,
            storyEn: req.StoryEn, storyVi: req.StoryVi, sources: req.Sources,
            sortOrder: req.SortOrder);

        _uow.Checkpoints.Add(checkpoint);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Admin created checkpoint {Id} ({Name}) in {Region}", checkpoint.Id, checkpoint.Name, checkpoint.Region);
        await _audit.LogAsync(StaffAuditActions.CheckpointCreated, "checkpoint", checkpoint.Id.ToString(), checkpoint.Name, ct: ct);
        return CreatedAtAction(nameof(GetCheckpoints), new { id = checkpoint.Id },
            new { checkpoint.Id, checkpoint.Name, checkpoint.Region, checkpoint.RegionId, checkpoint.Latitude, checkpoint.Longitude, checkpoint.Radius, checkpoint.IsActive });
    }

    /// <summary>PATCH /api/v1/admin/checkpoints/{id} — update mutable fields.</summary>
    [HttpPatch("checkpoints/{id}")]
    public async Task<IActionResult> PatchCheckpoint(
        Guid id, [FromBody] PatchCheckpointRequest req, CancellationToken ct)
    {
        var checkpoint = await _uow.Checkpoints.Query()
            .Include(c => c.RegionEntity).Include(c => c.Images)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (checkpoint == null) return NotFound();

        // When RegionId changes, auto-sync the display name
        var regionName = req.Region;
        string? newProvinceCode = null;
        if (req.RegionId.HasValue)
        {
            var regionEntity = await _uow.Regions.Query()
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == req.RegionId.Value, ct);
            if (regionEntity == null)
                return BadRequest(new { message = "RegionId not found." });
            if (string.IsNullOrWhiteSpace(regionName)) regionName = regionEntity.Name;
            newProvinceCode = regionEntity.ProvinceCode ?? string.Empty;
        }

        checkpoint.Update(req.Name, regionName, req.StoryAssetUrl, req.IsActive, req.RegionId, req.NameVi);
        if (req.Radius.HasValue) checkpoint.UpdateRadius(req.Radius.Value);
        if (req.Latitude.HasValue != req.Longitude.HasValue)
            throw new AppException("VALIDATION_ERROR", 400, "latitude and longitude must be sent together.");
        if (req.Latitude.HasValue) checkpoint.UpdateCoordinates(req.Latitude.Value, req.Longitude!.Value);
        checkpoint.UpdateContent(ParsePlaceType(req.PlaceType), req.SummaryEn, req.SummaryVi,
            req.StoryEn, req.StoryVi, req.Sources, req.SortOrder);
        if (req.IsPublished == true) checkpoint.Publish(newProvinceCode);
        else if (req.IsPublished == false) checkpoint.Unpublish();
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Admin patched checkpoint {Id}", id);
        await _audit.LogAsync(StaffAuditActions.CheckpointUpdated, "checkpoint", id.ToString(), checkpoint.Name, ct: ct);
        return Ok(new
        {
            checkpoint.Id, checkpoint.Name, checkpoint.Region, checkpoint.RegionId,
            checkpoint.Latitude, checkpoint.Longitude, checkpoint.Radius,
            checkpoint.StoryAssetUrl, checkpoint.IsActive,
            PlaceType = checkpoint.PlaceType.ToDb(), checkpoint.IsPublished, checkpoint.SortOrder
        });
    }

    // ── V3-10: thứ tự + ảnh điểm đến ───────────────────────────────────────────

    private const long MaxImageBytes = 8 * 1024 * 1024;
    private static readonly string[] ImageContentTypes = ["image/jpeg", "image/png", "image/webp"];

    private static PlaceType? ParsePlaceType(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var v = value.Trim().ToLowerInvariant();
        if (v is not ("spot" or "complex" or "town" or "vast"))
            throw new AppException("VALIDATION_ERROR", 400, "placeType must be spot|complex|town|vast.");
        return PlaceTypeExtensions.FromDb(v);
    }

    private static void ValidateSortItems(IReadOnlyList<SortOrderItem>? items)
    {
        if (items is null || items.Count == 0 || items.Select(i => i.Id).Distinct().Count() != items.Count)
            throw new AppException("VALIDATION_ERROR", 400, "Body must be a non-empty [{ id, sortOrder }] list without duplicate ids.");
    }

    /// <summary>PATCH /api/v1/admin/checkpoints/reorder — body [{ id, sortOrder }], 1 SaveChanges = 1 transaction.</summary>
    [HttpPatch("checkpoints/reorder")]
    public async Task<IActionResult> ReorderCheckpoints([FromBody] List<SortOrderItem> items, CancellationToken ct)
    {
        ValidateSortItems(items);
        var order = items.ToDictionary(i => i.Id, i => i.SortOrder);
        var checkpoints = await _uow.Checkpoints.Query().Where(c => order.Keys.Contains(c.Id)).ToListAsync(ct);
        if (checkpoints.Count != order.Count) return NotFound();

        foreach (var cp in checkpoints) cp.UpdateContent(sortOrder: order[cp.Id]);
        await _uow.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.CheckpointUpdated, "checkpoint", "reorder", $"{order.Count} items", ct: ct);
        return NoContent();
    }

    /// <summary>PATCH /api/v1/admin/checkpoints/{id}/images/reorder — body [{ id, sortOrder }].</summary>
    [HttpPatch("checkpoints/{id:guid}/images/reorder")]
    public async Task<IActionResult> ReorderImages(Guid id, [FromBody] List<SortOrderItem> items, CancellationToken ct)
    {
        ValidateSortItems(items);
        var checkpoint = await _uow.Checkpoints.Query().Include(c => c.Images).FirstOrDefaultAsync(c => c.Id == id, ct);
        if (checkpoint == null) return NotFound();
        var byId = checkpoint.Images.ToDictionary(i => i.Id);
        if (items.Any(i => !byId.ContainsKey(i.Id))) return NotFound();

        foreach (var item in items) byId[item.Id].SetSortOrder(item.SortOrder);
        await _uow.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>POST /api/v1/admin/checkpoints/{id}/images/upload-url — URL ký sẵn 15 phút, prefix destinations/.</summary>
    [HttpPost("checkpoints/{id:guid}/images/upload-url")]
    public async Task<IActionResult> CreateImageUploadUrl(Guid id, [FromBody] CheckpointImageUploadUrlRequest req, CancellationToken ct)
    {
        if (!await _uow.Checkpoints.Query().AnyAsync(c => c.Id == id, ct)) return NotFound();
        if (!ImageContentTypes.Contains(req.ContentType))
            throw new AppException(AppErrors.ImageInvalid, 400, "Only JPEG, PNG or WebP images are allowed.");
        if (req.SizeBytes <= 0 || req.SizeBytes > MaxImageBytes)
            throw new AppException(AppErrors.ImageTooLarge, 400, "Image is too large.", new { maxBytes = MaxImageBytes });

        var ext = req.ContentType switch { "image/png" => "png", "image/webp" => "webp", _ => "jpg" };
        var key = $"destinations/{id}/{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}-{Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(4)).ToLowerInvariant()}.{ext}";
        var url = _storage.GeneratePreSignedUrl(key, req.ContentType, TimeSpan.FromMinutes(15)); // ném STORAGE_NOT_CONFIGURED nếu thiếu R2
        return Ok(new CheckpointImageUploadUrlResponse(url, key, req.ContentType, DateTime.UtcNow.AddMinutes(15)));
    }

    /// <summary>POST /api/v1/admin/checkpoints/{id}/images — xác minh object R2 (kích thước, chữ ký ảnh) rồi gắn vào điểm.</summary>
    [HttpPost("checkpoints/{id:guid}/images")]
    public async Task<IActionResult> AddImage(Guid id, [FromBody] AddCheckpointImageRequest req, CancellationToken ct)
    {
        var checkpoint = await _uow.Checkpoints.Query().Include(c => c.Images).FirstOrDefaultAsync(c => c.Id == id, ct);
        if (checkpoint == null) return NotFound();

        if (string.IsNullOrWhiteSpace(req.Credit) || string.IsNullOrWhiteSpace(req.License))
            throw new AppException("VALIDATION_ERROR", 400, "credit and license are required.");
        if (req.Width <= 0 || req.Height <= 0)
            throw new AppException("VALIDATION_ERROR", 400, "width and height must be positive.");

        var prefix = $"destinations/{id}/";
        foreach (var key in new[] { req.Key, req.ThumbKey })
        {
            if (key is null) continue;
            if (!key.StartsWith(prefix, StringComparison.Ordinal) || key.Contains(".."))
                throw new AppException("VALIDATION_ERROR", 400, "Invalid key.");
            await VerifyImageObjectAsync(key, ct);
        }

        var image = CheckpointImage.Create(id, req.Key, req.Width, req.Height, req.Credit, req.License,
            req.ThumbKey, req.AltEn, req.AltVi, req.SourceUrl,
            sortOrder: checkpoint.Images.Count == 0 ? 0 : checkpoint.Images.Max(i => i.SortOrder) + 1);
        checkpoint.Images.Add(image);
        await _uow.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.CheckpointUpdated, "checkpoint", id.ToString(), $"image added {image.Id}", ct: ct);
        return Ok(new
        {
            image.Id, image.SortOrder, image.Width, image.Height, image.Credit, image.License,
            Url = _storage.GetPublicUrl(image.R2Key),
            ThumbUrl = image.ThumbR2Key is null ? null : _storage.GetPublicUrl(image.ThumbR2Key),
        });
    }

    /// <summary>DELETE /api/v1/admin/checkpoints/{id}/images/{imageId}. Xoá ảnh cuối ⇒ tự gỡ công khai.</summary>
    [HttpDelete("checkpoints/{id:guid}/images/{imageId:guid}")]
    public async Task<IActionResult> DeleteImage(Guid id, Guid imageId, CancellationToken ct)
    {
        var checkpoint = await _uow.Checkpoints.Query().Include(c => c.Images).FirstOrDefaultAsync(c => c.Id == id, ct);
        var image = checkpoint?.Images.FirstOrDefault(i => i.Id == imageId);
        if (checkpoint == null || image == null) return NotFound();

        checkpoint.Images.Remove(image);
        if (checkpoint.Images.Count == 0) checkpoint.Unpublish();
        await _uow.SaveChangesAsync(ct);
        await _storage.DeleteAsync(image.R2Key, ct); // best-effort
        if (image.ThumbR2Key != null) await _storage.DeleteAsync(image.ThumbR2Key, ct);
        await _audit.LogAsync(StaffAuditActions.CheckpointUpdated, "checkpoint", id.ToString(), $"image deleted {imageId}", ct: ct);
        return NoContent();
    }

    private async Task VerifyImageObjectAsync(string key, CancellationToken ct)
    {
        var info = await _storage.GetObjectInfoAsync(key, ct)
            ?? throw new AppException(AppErrors.ImageVerifyFailed, 400, "Uploaded image not found.");
        if (info.SizeBytes > MaxImageBytes)
        {
            await _storage.DeleteAsync(key, ct);
            throw new AppException(AppErrors.ImageTooLarge, 400, "Image is too large.", new { maxBytes = MaxImageBytes });
        }
        var head = await _storage.ReadHeadAsync(key, 12, ct);
        if (!LooksLikeImage(head))
        {
            await _storage.DeleteAsync(key, ct);
            throw new AppException(AppErrors.ImageInvalid, 400, "File is not a JPEG, PNG or WebP image.");
        }
    }

    internal static bool LooksLikeImage(byte[] h) =>
        (h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) ||
        (h.Length >= 8 && h.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) ||
        (h.Length >= 12 && h.AsSpan(0, 4).SequenceEqual("RIFF"u8) && h.AsSpan(8, 4).SequenceEqual("WEBP"u8));

    /// <summary>DELETE /api/v1/admin/checkpoints/{id} — permanently remove a checkpoint.</summary>
    [HttpDelete("checkpoints/{id}")]
    public async Task<IActionResult> DeleteCheckpoint(Guid id, CancellationToken ct)
    {
        var checkpoint = await _uow.Checkpoints.Query().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (checkpoint == null) return NotFound();

        _uow.Checkpoints.Remove(checkpoint);
        await _uow.SaveChangesAsync(ct);

        _logger.LogWarning("Admin deleted checkpoint {Id} ({Name})", id, checkpoint.Name);
        await _audit.LogAsync(StaffAuditActions.CheckpointDeleted, "checkpoint", id.ToString(), checkpoint.Name, ct: ct);
        return NoContent();
    }

    // \u2500\u2500 Region management \u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500

    /// <summary>
    /// POST /api/v1/admin/checkpoints/publish-ready — công khai MỌI điểm chưa công khai đã đủ điều kiện
    /// (gắn tỉnh + câu chuyện EN/VI + ≥ 1 ảnh). Điểm thiếu thì bỏ qua, trả số lượng để Manager biết.
    /// </summary>
    [HttpPost("checkpoints/publish-ready")]
    public async Task<IActionResult> PublishReady(CancellationToken ct)
    {
        var drafts = await _uow.Checkpoints.Query()
            .Include(c => c.RegionEntity).Include(c => c.Images)
            .Where(c => c.IsActive && !c.IsPublished)
            .ToListAsync(ct);
        var ready = drafts.Where(c => c.ProvinceCode.Length > 0 && c.Images.Count > 0
            && !string.IsNullOrWhiteSpace(c.StoryEn) && !string.IsNullOrWhiteSpace(c.StoryVi)).ToList();
        foreach (var c in ready) c.Publish();
        await _uow.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.CheckpointUpdated, "checkpoint", "publish-ready",
            $"Công khai {ready.Count} điểm, bỏ qua {drafts.Count - ready.Count}", ct: ct);
        return Ok(new { published = ready.Count, skipped = drafts.Count - ready.Count });
    }

    /// <summary>
    /// POST /api/v1/admin/checkpoints/import — V3-11: nhập file JSON trong <c>content/destinations/</c>.
    /// Idempotent theo <c>slug</c> (đã có ⇒ bỏ qua, không ghi đè chỉnh sửa của Manager); điểm mới luôn
    /// <b>chưa công khai</b>; ảnh Commons được tải về R2 (lỗi ảnh không chặn điểm, trả trong <c>errors</c>).
    /// </summary>
    [HttpPost("checkpoints/import")]
    [RequestSizeLimit(10 * 1024 * 1024)] // V3-22: file JSON nhiều tỉnh
    public async Task<IActionResult> ImportDestinations([FromBody] List<DestinationImportItem> items, CancellationToken ct)
    {
        if (items is null || items.Count == 0 || items.Count > 100)
            throw new AppException("VALIDATION_ERROR", 400, "Body must be a list of 1-100 destinations.");

        var regions = await EnsureProvinceRegionsAsync(ct);
        var created = new List<string>();
        var skipped = new List<string>();
        var errors = new List<DestinationImportError>();

        foreach (var item in items)
        {
            var slug = item.Slug?.Trim().ToLowerInvariant() ?? "";
            if (!System.Text.RegularExpressions.Regex.IsMatch(slug, "^[a-z0-9]+(-[a-z0-9]+)*$"))
            {
                errors.Add(new(item.Slug ?? "", "slug không hợp lệ (chữ thường, số, gạch nối)."));
                continue;
            }
            if (await _uow.Checkpoints.Query().AnyAsync(c => c.Slug == slug, ct)) { skipped.Add(slug); continue; }
            if (!regions.TryGetValue(item.ProvinceCode ?? "", out var region))
            {
                errors.Add(new(slug, $"Mã tỉnh {item.ProvinceCode} không thuộc 34 tỉnh."));
                continue;
            }

            Checkpoint checkpoint;
            try
            {
                var placeType = ParsePlaceType(item.PlaceType) ?? PlaceType.Spot;
                var nextOrder = await _uow.Checkpoints.Query().Where(c => c.RegionId == region.Id)
                    .Select(c => (int?)c.SortOrder).MaxAsync(ct) ?? -1;
                checkpoint = Checkpoint.Create(
                    item.NameEn, item.Latitude, item.Longitude, item.RadiusMeters ?? placeType.DefaultRadiusMeters(),
                    region.Name, regionId: region.Id, nameVi: item.NameVi, placeType: placeType,
                    summaryEn: item.SummaryEn, summaryVi: item.SummaryVi, storyEn: item.StoryEn, storyVi: item.StoryVi,
                    sources: item.Sources is null ? null : string.Join("\n", item.Sources), sortOrder: nextOrder + 1);
                checkpoint.SetSlug(slug);
                _uow.Checkpoints.Add(checkpoint);
                await _uow.SaveChangesAsync(ct);
            }
            catch (AppException ex)
            {
                errors.Add(new(slug, ex.Message));
                continue;
            }
            created.Add(slug);

            foreach (var (img, index) in (item.Images ?? []).Select((img, i) => (img, i)))
            {
                try { await ImportCommonsImageAsync(checkpoint, img, index, ct); }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, "Import image failed for {Slug}: {Url}", slug, img.SourceUrl);
                    errors.Add(new(slug, $"Ảnh {index + 1}: {ex.Message}"));
                }
            }
            await _uow.SaveChangesAsync(ct);
        }

        await _audit.LogAsync(StaffAuditActions.CheckpointCreated, "checkpoint", "import",
            $"created {created.Count}, skipped {skipped.Count}, errors {errors.Count}", ct: ct);
        return Ok(new DestinationImportResult(created, skipped, errors));
    }

    private async Task ImportCommonsImageAsync(Checkpoint checkpoint, DestinationImportImage img, int index, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(img.Credit) || string.IsNullOrWhiteSpace(img.License))
            throw new AppException("VALIDATION_ERROR", 400, "Thiếu tác giả hoặc giấy phép.");
        var title = WebApi.Services.CommonsImageClient.FileTitle(img.SourceUrl)
            ?? throw new AppException("VALIDATION_ERROR", 400, "Chỉ tự tải được ảnh Wikimedia Commons — ảnh khác hãy tải lên trong trang sửa.");

        var full = await _commons.FetchAsync(title, 1600, ct);
        var thumb = await _commons.FetchAsync(title, 480, ct);
        foreach (var data in new[] { full.Data, thumb.Data })
        {
            if (!LooksLikeImage(data)) throw new AppException(AppErrors.ImageInvalid, 400, "File tải về không phải ảnh.");
            if (data.LongLength > MaxImageBytes) throw new AppException(AppErrors.ImageTooLarge, 400, "Ảnh quá lớn.");
        }

        var stamp = $"{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}-{index}";
        var key = $"destinations/{checkpoint.Id}/{stamp}.jpg";
        var thumbKey = $"destinations/{checkpoint.Id}/{stamp}-thumb.jpg";
        await _storage.UploadAsync(full.Data, key, full.ContentType, ct);
        await _storage.UploadAsync(thumb.Data, thumbKey, thumb.ContentType, ct);
        checkpoint.Images.Add(CheckpointImage.Create(checkpoint.Id, key, full.Width, full.Height, img.Credit, img.License,
            thumbKey, img.AltEn, img.AltVi, img.SourceUrl, sortOrder: index));
    }

    /// <summary>
    /// POST /api/v1/admin/regions/sync-provinces — V3-18: bảo đảm có đúng 1 khu vực cho mỗi tỉnh trong 34 tỉnh
    /// (gắn mã tỉnh vào khu vực cũ cùng tên nếu có, thiếu thì tạo) và đặt thứ tự Bắc → Nam. Gọi lại nhiều lần an toàn.
    /// </summary>
    [HttpPost("regions/sync-provinces")]
    public async Task<IActionResult> SyncProvinceRegions(CancellationToken ct)
    {
        var before = await _uow.Regions.Query().CountAsync(ct);
        var regions = await EnsureProvinceRegionsAsync(ct);
        var created = await _uow.Regions.Query().CountAsync(ct) - before;
        await _audit.LogAsync(StaffAuditActions.RegionUpdated, "region", "sync-provinces", $"created {created}", ct: ct);
        return Ok(new { provinces = regions.Count, created });
    }

    private async Task<Dictionary<string, Domain.Entities.Region>> EnsureProvinceRegionsAsync(CancellationToken ct)
    {
        var all = await _uow.Regions.Query().ToListAsync(ct);
        var result = new Dictionary<string, Domain.Entities.Region>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < Provinces.All.Count; i++)
        {
            var p = Provinces.All[i];
            var slug = GenerateSlug(p.NameVi);
            var region = all.FirstOrDefault(r => string.Equals(r.ProvinceCode, p.Code, StringComparison.OrdinalIgnoreCase))
                ?? all.FirstOrDefault(r => r.ProvinceCode == null && GenerateSlug(StripCityPrefix(r.Name)) == slug);
            if (region == null)
            {
                if (all.Any(r => r.Slug == slug)) slug = $"{slug}-{p.Code.ToLowerInvariant()}";
                region = Domain.Entities.Region.Create(p.NameVi, slug, null, i);
                _uow.Regions.Add(region);
                all.Add(region);
            }
            region.Update(null, null, null, i, null, p.Code);
            result[p.Code] = region;
        }
        await _uow.SaveChangesAsync(ct);
        return result;
    }

    private static string StripCityPrefix(string name) =>
        System.Text.RegularExpressions.Regex.Replace(name.Trim(), @"^(TP\.?|Thành phố|Tỉnh)\s+", "",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    /// <summary>
    /// POST /api/v1/admin/regions/sync-from-legacy
    /// One-time utility: auto-creates Region entities from the free-text region strings
    /// already stored on checkpoints, characters, and products, then links region_id FKs.
    /// Safe to call multiple times (idempotent — skips existing names).
    /// </summary>
    [HttpPost("regions/sync-from-legacy")]
    public async Task<IActionResult> SyncRegionsFromLegacy(CancellationToken ct)
    {
        // Collect all distinct non-empty region strings across the three tables
        var checkpointRegions = await _uow.Checkpoints.Query()
            .AsNoTracking()
            .Where(c => c.Region != null && c.Region.Trim() != string.Empty)
            .Select(c => c.Region.Trim())
            .Distinct()
            .ToListAsync(ct);

        var characterRegions = await _uow.Characters.Query()
            .AsNoTracking()
            .Where(c => !c.IsDeleted && c.Region != null && c.Region.Trim() != string.Empty)
            .Select(c => c.Region.Trim())
            .Distinct()
            .ToListAsync(ct);

        var productRegions = await _uow.Products.Query()
            .AsNoTracking()
            .Where(p => !p.IsDeleted && p.Region != null && p.Region.Trim() != string.Empty)
            .Select(p => p.Region.Trim())
            .Distinct()
            .ToListAsync(ct);

        var allDistinct = checkpointRegions
            .Concat(characterRegions)
            .Concat(productRegions)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(r => r)
            .ToList();

        // Fetch existing region names to avoid duplicates
        var existing = await _uow.Regions.Query()
            .AsNoTracking()
            .Select(r => r.Name.ToLower())
            .ToListAsync(ct);

        int created = 0;
        int sortOrder = existing.Count;
        var createdRegions = new List<Domain.Entities.Region>();

        foreach (var name in allDistinct)
        {
            if (existing.Contains(name.ToLower())) continue;

            // Generate a simple URL-safe slug using ASCII replacement
            var slug = GenerateSlug(name) + "-" + Guid.NewGuid().ToString("N")[..6];
            var region = Domain.Entities.Region.Create(name, slug, description: null, sortOrder: sortOrder++);
            _uow.Regions.Add(region);
            createdRegions.Add(region);
            created++;
        }

        if (created > 0)
            await _uow.SaveChangesAsync(ct);

        // Now link region_id on all entities that still have null region_id
        var allRegions = await _uow.Regions.Query().AsNoTracking().ToListAsync(ct);
        int linked = 0;

        // Link checkpoints
        var unlinkedCheckpoints = await _uow.Checkpoints.Query()
            .Where(c => c.RegionId == null && c.Region != null && c.Region.Trim() != string.Empty)
            .ToListAsync(ct);

        foreach (var cp in unlinkedCheckpoints)
        {
            var match = allRegions.FirstOrDefault(r =>
                string.Equals(r.Name.Trim(), cp.Region.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match != null) { cp.Update(cp.Name, cp.Region, cp.StoryAssetUrl, cp.IsActive, match.Id); linked++; }
        }

        // Link characters
        var unlinkedChars = await _uow.Characters.Query()
            .Where(c => !c.IsDeleted && c.RegionId == null && c.Region != null && c.Region.Trim() != string.Empty)
            .ToListAsync(ct);

        foreach (var ch in unlinkedChars)
        {
            var match = allRegions.FirstOrDefault(r =>
                string.Equals(r.Name.Trim(), ch.Region.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match != null) { ch.Update(ch.Name, ch.Region, ch.ModelUrl, ch.Description, match.Id); linked++; }
        }

        // Link products
        var unlinkedProducts = await _uow.Products.Query()
            .Where(p => !p.IsDeleted && p.RegionId == null && p.Region != null && p.Region.Trim() != string.Empty)
            .ToListAsync(ct);

        foreach (var prod in unlinkedProducts)
        {
            var match = allRegions.FirstOrDefault(r =>
                string.Equals(r.Name.Trim(), prod.Region.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match != null) { prod.LinkRegion(match.Id); linked++; }
        }

        if (linked > 0)
            await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Region sync: created={Created}, linked={Linked}", created, linked);
        await _audit.LogAsync(StaffAuditActions.RegionCreated, "region", null, $"sync: created={created}, linked={linked}", ct: ct);
        return Ok(new
        {
            message = "Sync completed.",
            regionsCreated = created,
            entitiesLinked = linked,
            totalRegions = allRegions.Count + created
        });
    }

    /// <summary>Converts a display name to a URL-safe ASCII slug.</summary>
    private static string GenerateSlug(string name)
    {
        // Basic Vietnamese character map
        var map = new Dictionary<char, string>
        {
            ['à'] = "a", ['á'] = "a", ['ả'] = "a", ['ã'] = "a", ['ạ'] = "a",
            ['ă'] = "a", ['ắ'] = "a", ['ặ'] = "a", ['ầ'] = "a", ['ẩ'] = "a",
            ['ẫ'] = "a", ['ậ'] = "a", ['â'] = "a", ['ấ'] = "a",
            ['è'] = "e", ['é'] = "e", ['ẻ'] = "e", ['ẽ'] = "e", ['ẹ'] = "e",
            ['ề'] = "e", ['ế'] = "e", ['ệ'] = "e", ['ể'] = "e", ['ễ'] = "e", ['ê'] = "e",
            ['ì'] = "i", ['í'] = "i", ['ỉ'] = "i", ['ĩ'] = "i", ['ị'] = "i",
            ['ò'] = "o", ['ó'] = "o", ['ỏ'] = "o", ['õ'] = "o", ['ọ'] = "o",
            ['ô'] = "o", ['ồ'] = "o", ['ố'] = "o", ['ổ'] = "o", ['ỗ'] = "o", ['ộ'] = "o",
            ['ơ'] = "o", ['ờ'] = "o", ['ớ'] = "o", ['ở'] = "o", ['ỡ'] = "o", ['ợ'] = "o",
            ['ù'] = "u", ['ú'] = "u", ['ủ'] = "u", ['ũ'] = "u", ['ụ'] = "u",
            ['ư'] = "u", ['ừ'] = "u", ['ứ'] = "u", ['ử'] = "u", ['ữ'] = "u", ['ự'] = "u",
            ['ỳ'] = "y", ['ý'] = "y", ['ỷ'] = "y", ['ỹ'] = "y", ['ỵ'] = "y",
            ['đ'] = "d",
            ['À'] = "a", ['Á'] = "a", ['Â'] = "a", ['Ã'] = "a",
            ['È'] = "e", ['É'] = "e", ['Ê'] = "e",
            ['Ì'] = "i", ['Í'] = "i",
            ['Ò'] = "o", ['Ó'] = "o", ['Ô'] = "o", ['Õ'] = "o",
            ['Ù'] = "u", ['Ú'] = "u",
            ['Ý'] = "y",
            ['Đ'] = "d",
        };

        var sb = new System.Text.StringBuilder();
        foreach (var ch in name.ToLower())
        {
            if (map.TryGetValue(ch, out var rep)) sb.Append(rep);
            else if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            else if (ch == ' ' || ch == '-') sb.Append('-');
        }

        // Collapse multiple dashes
        var slug = System.Text.RegularExpressions.Regex.Replace(sb.ToString(), "-+", "-").Trim('-');
        return slug;
    }

    /// <summary>GET /api/v1/admin/regions — list all regions.</summary>
    [HttpGet("regions")]
    public async Task<IActionResult> GetRegions(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        CancellationToken ct = default)
    {
        var query = _uow.Regions.Query().AsNoTracking();

        if (!string.IsNullOrEmpty(search))
        {
            var s = search.ToLower();
            query = query.Where(r => r.Name.ToLower().Contains(s) || r.Slug.ToLower().Contains(s));
        }
        if (isActive.HasValue)
            query = query.Where(r => r.IsActive == isActive.Value);

        var regions = await query.OrderBy(r => r.SortOrder).ThenBy(r => r.Name)
            .Select(r => new
            {
                r.Id, r.Name, r.Slug, r.Description, r.SortOrder, r.IsActive, r.CreatedAt, r.ProvinceCode,
                CheckpointCount = _uow.Checkpoints.Query().Count(c => c.RegionId == r.Id),
                CharacterCount  = _uow.Characters.Query().Count(c => c.RegionId == r.Id && !c.IsDeleted),
                ProductCount    = _uow.Products.Query().Count(p => p.RegionId == r.Id && !p.IsDeleted)
            })
            .ToListAsync(ct);

        return Ok(new { regions, total = regions.Count });
    }

    /// <summary>GET /api/v1/admin/regions/options — lightweight dropdown list.</summary>
    [HttpGet("regions/options")]
    public async Task<IActionResult> GetRegionOptions(CancellationToken ct)
    {
        var options = await _uow.Regions.Query()
            .AsNoTracking()
            .Where(r => r.IsActive)
            .OrderBy(r => r.SortOrder).ThenBy(r => r.Name)
            .Select(r => new { r.Id, r.Name, r.Slug, r.ProvinceCode })
            .ToListAsync(ct);

        return Ok(new { regions = options });
    }

    /// <summary>POST /api/v1/admin/regions — create a new region.</summary>
    [HttpPost("regions")]
    public async Task<IActionResult> CreateRegion([FromBody] CreateRegionRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { message = "Name is required." });
        if (string.IsNullOrWhiteSpace(req.Slug))
            return BadRequest(new { message = "Slug is required." });

        var slugLower = req.Slug.Trim().ToLowerInvariant();
        var duplicate = await _uow.Regions.Query()
            .AnyAsync(r => r.Slug == slugLower || r.Name == req.Name.Trim(), ct);
        if (duplicate)
            return Conflict(new { message = "A region with the same name or slug already exists." });

        var region = Domain.Entities.Region.Create(req.Name, slugLower, req.Description, req.SortOrder);
        _uow.Regions.Add(region);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Admin created region {Id} ({Name})", region.Id, region.Name);
        await _audit.LogAsync(StaffAuditActions.RegionCreated, "region", region.Id.ToString(), region.Name, ct: ct);
        return Ok(new { region.Id, region.Name, region.Slug, region.Description, region.SortOrder, region.IsActive, region.CreatedAt });
    }

    /// <summary>PUT /api/v1/admin/regions/{id} — update a region.</summary>
    [HttpPut("regions/{id}")]
    public async Task<IActionResult> UpdateRegion(Guid id, [FromBody] UpdateRegionRequest req, CancellationToken ct)
    {
        var region = await _uow.Regions.Query().FirstOrDefaultAsync(r => r.Id == id, ct);
        if (region == null) return NotFound();

        // Uniqueness check (exclude self)
        if (req.Name != null || req.Slug != null)
        {
            var slugLower = req.Slug?.Trim().ToLowerInvariant() ?? region.Slug;
            var nameTrimmed = req.Name?.Trim() ?? region.Name;
            var duplicate = await _uow.Regions.Query()
                .AnyAsync(r => r.Id != id && (r.Slug == slugLower || r.Name == nameTrimmed), ct);
            if (duplicate)
                return Conflict(new { message = "A region with the same name or slug already exists." });
        }

        region.Update(req.Name, req.Slug, req.Description, req.SortOrder, req.IsActive);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Admin updated region {Id} ({Name})", region.Id, region.Name);
        await _audit.LogAsync(StaffAuditActions.RegionUpdated, "region", region.Id.ToString(), region.Name, ct: ct);
        return Ok(new { region.Id, region.Name, region.Slug, region.Description, region.SortOrder, region.IsActive });
    }

    /// <summary>
    /// DELETE /api/v1/admin/regions/{id} — delete a region.
    /// Blocked if the region has linked checkpoints (use deactivate instead).
    /// </summary>
    [HttpDelete("regions/{id}")]
    public async Task<IActionResult> DeleteRegion(Guid id, CancellationToken ct)
    {
        var region = await _uow.Regions.Query().FirstOrDefaultAsync(r => r.Id == id, ct);
        if (region == null) return NotFound();

        var hasCheckpoints = await _uow.Checkpoints.Query().AnyAsync(c => c.RegionId == id, ct);
        if (hasCheckpoints)
            return Conflict(new { message = "Cannot delete region while it has linked checkpoints. Deactivate it instead." });

        _uow.Regions.Remove(region);
        await _uow.SaveChangesAsync(ct);

        _logger.LogWarning("Admin deleted region {Id} ({Name})", id, region.Name);
        await _audit.LogAsync(StaffAuditActions.RegionDeleted, "region", id.ToString(), region.Name, ct: ct);
        return NoContent();
    }
}
