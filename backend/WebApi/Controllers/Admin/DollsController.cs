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
public class DollsController : StaffControllerBase
{
    private readonly IStorageService _storage;
    private readonly ISecureRandomService _random;
    private readonly ILogger<DollsController> _logger;
    private readonly IUnitOfWork _uow;
    private readonly ITokenService _tokenService;
    private readonly IProductRepository _products;
    private readonly IStaffAudit _audit;

    public DollsController(
        IStorageService storage,
        ISecureRandomService random,
        ILogger<DollsController> logger,
        IUnitOfWork uow,
        ITokenService tokenService,
        IProductRepository products,
        IStaffAudit audit)
    {
        _storage = storage;
        _random = random;
        _logger = logger;
        _uow = uow;
        _tokenService = tokenService;
        _products = products;
        _audit = audit;
    }

    /// <summary>POST /api/v1/admin/upload-character-model</summary>
    [HttpPost("upload-character-model")]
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

    // ── Character CRUD ───────────────────────────────────────────
    [HttpGet("characters")]
    public async Task<IActionResult> GetCharacters(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        var query = _uow.Characters.Query().Where(x => !x.IsDeleted);

        if (!string.IsNullOrEmpty(search))
        {
            var s = search.ToLower();
            query = query.Where(x => x.Name.ToLower().Contains(s) || x.Region.ToLower().Contains(s));
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.Id)
                               .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        return Ok(new { data = items, total, page, pageSize });
    }

    [HttpPost("characters")]
    public async Task<IActionResult> CreateCharacter([FromBody] CreateCharacterRequest req, CancellationToken ct)
    {
        var character = Character.Create(req.Name, req.Region, req.ModelUrl, "{}", req.Description, req.ProductId);
        _uow.Characters.Add(character);
        await _uow.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.ModelCreated, "model", character.Id.ToString(), character.Name, ct: ct);
        return Ok(character);
    }

    [HttpPut("characters/{id}")]
    public async Task<IActionResult> UpdateCharacter(Guid id, [FromBody] UpdateCharacterRequest req, CancellationToken ct)
    {
        var character = await _uow.Characters.Query().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (character == null) return NotFound();

        character.Update(req.Name, req.Region, req.ModelUrl, req.Description);
        await _uow.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.ModelUpdated, "model", character.Id.ToString(), character.Name, ct: ct);
        return Ok(character);
    }

    [HttpDelete("characters/{id}")]
    public async Task<IActionResult> DeleteCharacter(Guid id, CancellationToken ct)
    {
        var character = await _uow.Characters.Query().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (character == null) return NotFound();
        
        character.SoftDelete();
        await _uow.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.ModelDeleted, "model", character.Id.ToString(), character.Name, ct: ct);
        return NoContent();
    }

    // ── Doll (Product) + Token management ─────────────────────────────────────────
    // The "QR" string the user actually scans is the DollToken.Token (see TokenService).
    // Admins use these endpoints to create a Doll MODEL and then mint any number of
    // single-use QR tokens for that model. Each physical unit sold carries one token.

    /// <summary>GET /api/v1/admin/dolls — list all Doll models with token stats.</summary>
    [HttpGet("dolls")]
    public async Task<IActionResult> GetDolls(CancellationToken ct)
    {
        var dolls = await _uow.Products.Query()
            .AsNoTracking()
            .Where(p => p.ProductType == ProductType.Doll && !p.IsDeleted && _uow.Characters.Query().Any(c => c.ProductId == p.Id && !c.IsDeleted))
            .OrderBy(p => p.Region).ThenBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Sku,
                p.Region,
                p.ImageUrl,
                p.CreatedAt,
                ModelUrl = _uow.Characters.Query()
                    .Where(c => c.ProductId == p.Id && !c.IsDeleted)
                    .Select(c => c.ModelUrl)
                    .FirstOrDefault(),
                Character = _uow.Characters.Query()
                    .Where(c => c.ProductId == p.Id && !c.IsDeleted)
                    .Select(c => new { c.Id, c.Name, c.ModelUrl })
                    .FirstOrDefault()
            })
            .ToListAsync(ct);

        // Count tokens per doll
        var dollIds = dolls.Select(d => d.Id).ToList();
        var tokenStats = await _uow.DollTokens.Query()
            .AsNoTracking()
            .Where(t => dollIds.Contains(t.DollId))
            .GroupBy(t => t.DollId)
            .Select(g => new
            {
                DollId = g.Key,
                Total = g.Count(),
                Unused = g.Count(t => !t.IsUsed),
                Used = g.Count(t => t.IsUsed)
            })
            .ToDictionaryAsync(x => x.DollId, ct);

        var result = dolls.Select(d => new
        {
            d.Id, d.Name, d.Sku, d.Region, d.ImageUrl, d.CreatedAt,
            modelUrl = d.ModelUrl,
            character = d.Character,
            tokens = tokenStats.GetValueOrDefault(d.Id)
        }).ToList();

        return Ok(new { dolls = result, total = result.Count });
    }

    /// <summary>
    /// POST /api/v1/admin/dolls — upsert a Doll model by <c>region</c>.
    /// <para>
    /// If a Doll with the same region (case-insensitive, trimmed) already exists, the
    /// existing one is returned with <c>reused=true</c> and no duplicate row is
    /// inserted. This matches the requirement: "khi tạo mới model trong admin thì sẽ
    /// lấy theo product có type=doll có sẵn".
    /// </para>
    /// </summary>
    [HttpPost("dolls")]
    public async Task<IActionResult> CreateDoll([FromBody] CreateDollRequest req, CancellationToken ct)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.Region))
            return BadRequest(new { success = false, message = "Region is required." });

        var region = req.Region.Trim();

        // Upsert: prefer the existing Doll for this region so we never duplicate.
        var existing = await _products.GetDollByRegionAsync(region, ct);
        if (existing != null)
        {
            // Optionally patch sku / image on the existing row when caller provided them.
            bool dirty = false;
            if (!string.IsNullOrWhiteSpace(req.Sku) && req.Sku != existing.Sku)
            {
                existing.Update(sku: req.Sku, region: null);
                dirty = true;
            }
            if (!string.IsNullOrWhiteSpace(req.ImageUrl) && req.ImageUrl != existing.ImageUrl)
            {
                // SOLID fix: use the domain's own UpdateImageUrl method instead of reflection.
                // Reflection bypasses all invariants, is brittle, slow, and unsafe.
                existing.UpdateImageUrl(req.ImageUrl);
                dirty = true;
            }
            if (dirty) await _products.UpdateAsync(existing, ct);

            _logger.LogInformation(
                "Admin reused Doll {Id} for region {Region} (sku={Sku})",
                existing.Id, existing.Region, existing.Sku);

            await _audit.LogAsync(StaffAuditActions.ProductCreated, "product", existing.Id.ToString(), "doll upsert", ct: ct);
            return Ok(new
            {
                success = true,
                reused = true,
                doll = new
                {
                    existing.Id, existing.Sku, existing.Region,
                    existing.ImageUrl, existing.CreatedAt
                }
            });
        }

        var doll = Product.Create(req.Sku ?? region, region, ProductType.Doll, sku: req.Sku, imageUrl: req.ImageUrl);
        _uow.Products.Add(doll);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Admin created Doll {Id} (region={Region}, sku={Sku})",
            doll.Id, doll.Region, doll.Sku);

        await _audit.LogAsync(StaffAuditActions.ProductCreated, "product", doll.Id.ToString(), "doll upsert", ct: ct);
        return Ok(new
        {
            success = true,
            reused = false,
            doll = new
            {
                doll.Id, doll.Sku, doll.Region, doll.ImageUrl, doll.CreatedAt
            }
        });
    }

    /// <summary>GET /api/v1/admin/dolls/{dollId}/tokens — list tokens for a doll.</summary>
    [HttpGet("dolls/{dollId}/tokens")]
    public async Task<IActionResult> GetDollTokens(Guid dollId, CancellationToken ct)
    {
        var doll = await _uow.Products.Query().FirstOrDefaultAsync(x => x.Id == dollId, ct); if (doll == null || doll.ProductType != Domain.Enums.ProductType.Doll)
            return NotFound(new { message = "Model 3D not found." });

        var tokens = await _uow.DollTokens.Query()
            .AsNoTracking()
            .Where(t => t.DollId == dollId)
            .OrderByDescending(t => t.GeneratedAt)
            .Select(t => new
            {
                t.Id,
                t.Token,
                t.GeneratedAt,
                t.ExpiresAt,
                t.IsUsed,
                t.UsedAt,
                t.UserId,
                t.ClaimedAt,
                status = t.IsUsed ? "used" : (t.ExpiresAt <= DateTime.UtcNow ? "expired" : "available")
            })
            .ToListAsync(ct);

        return Ok(new
        {
            doll = new { doll.Id, Sku = doll.Sku, doll.Region },
            tokens,
            total = tokens.Count
        });
    }

    /// <summary>
    /// POST /api/v1/admin/dolls/{dollId}/tokens — generate <c>count</c> new single-use tokens.
    /// Returns the raw token strings so the admin can print them as QRs.
    /// </summary>
    [HttpPost("dolls/{dollId}/tokens")]
    public async Task<IActionResult> GenerateDollTokens(
        Guid dollId,
        [FromBody] GenerateDollTokensRequest? req,
        CancellationToken ct)
    {
        req ??= new GenerateDollTokensRequest();
        var count = Math.Clamp(req.Count ?? 1, 1, 1000);

        var doll = await _uow.Products.Query().FirstOrDefaultAsync(x => x.Id == dollId, ct); if (doll == null || doll.ProductType != Domain.Enums.ProductType.Doll)
            return NotFound(new { message = "Model 3D not found." });

        var generated = new List<object>(count);
        for (int i = 0; i < count; i++)
        {
            var result = await _tokenService.GenerateTokenForDollAsync(dollId, ct);
            generated.Add(new
            {
                result.Token,
                dollId,
                dollRegion = doll.Region,
                dollSku = doll.Sku,
                result.GeneratedAt,
                result.ExpiresAt
            });
        }

        _logger.LogInformation("Admin generated {Count} tokens for doll {DollId}", count, dollId);
        await _audit.LogAsync(StaffAuditActions.TokensGenerated, "product", dollId.ToString(), $"{count} tokens", ct: ct);

        return Ok(new
        {
            success = true,
            dollId,
            dollRegion = doll.Region,
            count = generated.Count,
            tokens = generated
        });
    }

    /// <summary>
    /// DELETE /api/v1/admin/dolls/{dollId}/tokens/{tokenId} — revoke (mark-as-used)
    /// a single token. Use for misprinted QRs. This is irreversible.
    /// </summary>
    [HttpDelete("dolls/{dollId}/tokens/{tokenId}")]
    public async Task<IActionResult> RevokeDollToken(Guid dollId, Guid tokenId, CancellationToken ct)
    {
        var token = await _uow.DollTokens.Query().FirstOrDefaultAsync(
            t => t.Id == tokenId && t.DollId == dollId, ct);
        if (token == null) return NotFound(new { message = "Token not found." });
        if (token.IsUsed) return Conflict(new { message = "Token is already used." });

        token.MarkAsUsed();
        await _uow.SaveChangesAsync(ct);

        _logger.LogWarning("Admin revoked token {TokenId} for doll {DollId}", tokenId, dollId);
        await _audit.LogAsync(StaffAuditActions.TokenRevoked, "token", tokenId.ToString(), ct: ct);
        return Ok(new { success = true, message = "Token revoked." });
    }
}
