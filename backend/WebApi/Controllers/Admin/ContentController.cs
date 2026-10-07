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

namespace WebApi.Controllers.Admin;

[Route("api/v1/admin")]
[Authorize(Policy = StaffPolicies.Manager)]
public class ContentController : StaffControllerBase
{
    private readonly ILogger<ContentController> _logger;
    private readonly IUnitOfWork _uow;
    private readonly IStaffAudit _audit;

    public ContentController(
        ILogger<ContentController> logger,
        IUnitOfWork uow,
        IStaffAudit audit)
    {
        _logger = logger;
        _uow = uow;
        _audit = audit;
    }

    // \u2500\u2500 Checkpoint management \u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500

    /// <summary>GET /api/v1/admin/checkpoints — list checkpoints with optional filters.</summary>
    [HttpGet("checkpoints")]
    public async Task<IActionResult> GetCheckpoints(
        [FromQuery] string? search,
        [FromQuery] Guid? regionId,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = _uow.Checkpoints.Query().AsNoTracking();

        if (!string.IsNullOrEmpty(search))
        {
            var s = search.ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(s) || c.Region.ToLower().Contains(s));
        }
        if (regionId.HasValue)
            query = query.Where(c => c.RegionId == regionId.Value);
        if (isActive.HasValue)
            query = query.Where(c => c.IsActive == isActive.Value);

        var total = await query.CountAsync(ct);
        var checkpoints = await query
            .OrderBy(c => c.Region).ThenBy(c => c.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new
            {
                c.Id, c.Name, c.Region, c.RegionId, c.Latitude, c.Longitude,
                c.Radius, c.IsActive, c.StoryAssetUrl, c.CreatedAt,
                RegionName = c.RegionEntity != null ? c.RegionEntity.Name : c.Region
            })
            .ToListAsync(ct);

        return Ok(new { checkpoints, total, page, pageSize });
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

        var checkpoint = Checkpoint.Create(
            req.Name, req.Latitude, req.Longitude,
            req.Radius, regionName,
            storyAssetUrl: req.StoryAssetUrl,
            regionId: req.RegionId);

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
        var checkpoint = await _uow.Checkpoints.Query().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (checkpoint == null) return NotFound();

        // When RegionId changes, auto-sync the display name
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

        checkpoint.Update(req.Name, regionName, req.StoryAssetUrl, req.IsActive, req.RegionId);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Admin patched checkpoint {Id}", id);
        await _audit.LogAsync(StaffAuditActions.CheckpointUpdated, "checkpoint", id.ToString(), checkpoint.Name, ct: ct);
        return Ok(new
        {
            checkpoint.Id, checkpoint.Name, checkpoint.Region, checkpoint.RegionId,
            checkpoint.Latitude, checkpoint.Longitude, checkpoint.Radius,
            checkpoint.StoryAssetUrl, checkpoint.IsActive
        });
    }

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
                r.Id, r.Name, r.Slug, r.Description, r.SortOrder, r.IsActive, r.CreatedAt,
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
            .Select(r => new { r.Id, r.Name, r.Slug })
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
