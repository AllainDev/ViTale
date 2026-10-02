using System.Text;
using Application.DTOs;
using Application.Interfaces.Services;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApi.Security;

namespace WebApi.Controllers.Admin;

/// <summary>
/// V07 — búp bê (Product loại Doll) ↔ model 3D ↔ mã QR (01-CONTRACTS C.3 "Búp bê").
/// Búp bê mới tạo ở trang Sản phẩm (POST /admin/products với productType "Doll").
/// </summary>
[Route("api/v1/admin/dolls")]
[Authorize(Policy = StaffPolicies.Manager)]
public class DollsController : StaffControllerBase
{
    private const int MaxTokensPerBatch = 500;
    private const int MaxPageSize = 100;

    private readonly ApplicationDbContext _db;
    private readonly ITokenService _tokenService;
    private readonly IStaffAudit _audit;
    private readonly IConfiguration _config;

    public DollsController(ApplicationDbContext db, ITokenService tokenService, IStaffAudit audit, IConfiguration config)
    {
        _db = db;
        _tokenService = tokenService;
        _audit = audit;
        _config = config;
    }

    // ── Búp bê ──────────────────────────────────────────────────────────────

    /// <summary>GET /api/v1/admin/dolls — mọi búp bê (kể cả đã xoá, chưa có model) + đếm mã theo trạng thái.</summary>
    [HttpGet("")]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var dolls = await _db.Products.AsNoTracking()
            .Where(p => p.ProductType == ProductType.Doll)
            .Include(p => p.Model)
            .Include(p => p.Images)
            .ToListAsync(ct);

        var counts = await CountTokensAsync(dolls.Select(d => d.Id).ToList(), ct);

        var result = dolls
            .OrderBy(d => d.IsDeleted).ThenBy(d => d.Name)
            .Select(d => ToSummary(d, counts.GetValueOrDefault(d.Id, EmptyCounts)))
            .ToList();
        return Ok(result);
    }

    /// <summary>GET /api/v1/admin/dolls/{productId} — summary + model đầy đủ.</summary>
    [HttpGet("{productId:guid}")]
    public async Task<IActionResult> Get(Guid productId, CancellationToken ct)
    {
        var doll = await LoadDollAsync(productId, tracking: false, ct);
        var counts = await CountTokensAsync(new List<Guid> { doll.Id }, ct);
        var c = counts.GetValueOrDefault(doll.Id, EmptyCounts);

        return Ok(new DollAdminDetail(
            doll.Id, doll.Name, doll.NameVi, doll.Slug, CoverImage(doll), doll.IsDeleted,
            doll.Model == null ? null : ModelsController.ToDto(doll.Model, new LinkedDollRef(doll.Id, doll.Name)),
            c));
    }

    /// <summary>PUT /api/v1/admin/dolls/{productId}/model — gắn / đổi / gỡ model 3D.</summary>
    [HttpPut("{productId:guid}/model")]
    public async Task<IActionResult> LinkModel(Guid productId, [FromBody] LinkModelRequest req, CancellationToken ct)
    {
        var doll = await LoadDollAsync(productId, tracking: true, ct);

        if (req.ModelId == null)
        {
            var hasOwners = await _db.DollTokens.AnyAsync(
                t => t.DollId == productId && t.RevokedAt == null && t.UserId != null, ct);
            if (hasOwners)
                throw new AppException("MODEL_IN_USE", 409,
                    "Doll has owners; replace the model instead of removing it.", new { reason = "claimed-tokens" });
        }
        else
        {
            var modelExists = await _db.Characters.AnyAsync(c => c.Id == req.ModelId && !c.IsDeleted, ct);
            if (!modelExists)
                throw new AppException("NOT_FOUND", 404, "Model not found.");

            var usedByOther = await _db.Products.AnyAsync(p => p.ModelId == req.ModelId && p.Id != productId, ct);
            if (usedByOther)
                throw new AppException("MODEL_IN_USE", 409, "Model is already linked to another doll.");
        }

        doll.SetModel(req.ModelId);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.DollModelLinked, "product", productId.ToString(),
            req.ModelId?.ToString() ?? "unlinked", ct: ct);

        var reloaded = await LoadDollAsync(productId, tracking: false, ct);
        var counts = await CountTokensAsync(new List<Guid> { productId }, ct);
        return Ok(ToSummary(reloaded, counts.GetValueOrDefault(productId, EmptyCounts)));
    }

    // ── Mã QR ───────────────────────────────────────────────────────────────

    /// <summary>GET /api/v1/admin/dolls/{productId}/tokens — lọc theo trạng thái / lô / chuỗi mã, phân trang.</summary>
    [HttpGet("{productId:guid}/tokens")]
    public async Task<IActionResult> ListTokens(
        Guid productId,
        [FromQuery] string? status,
        [FromQuery] string? batch,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        await LoadDollAsync(productId, tracking: false, ct);
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var now = DateTime.UtcNow;

        var query = FilterByStatus(_db.DollTokens.AsNoTracking().Where(t => t.DollId == productId), status, now);
        if (!string.IsNullOrWhiteSpace(batch))
            query = query.Where(t => t.BatchLabel == batch);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToUpper();
            query = query.Where(t => t.Token.ToUpper().Contains(s));
        }

        var total = await query.CountAsync(ct);
        var tokens = await query
            .OrderByDescending(t => t.GeneratedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);

        var emails = await OwnerEmailsAsync(tokens, ct);
        var batches = await _db.DollTokens.AsNoTracking()
            .Where(t => t.DollId == productId && t.BatchLabel != null)
            .Select(t => t.BatchLabel!)
            .Distinct()
            .OrderByDescending(b => b)
            .ToListAsync(ct);

        return Ok(new
        {
            items = tokens.Select(t => ToTokenDto(t, now, emails)).ToList(),
            total,
            page,
            pageSize,
            batches
        });
    }

    /// <summary>POST /api/v1/admin/dolls/{productId}/tokens — sinh 1 lô mã (chỉ khi búp bê có model đã có file).</summary>
    [HttpPost("{productId:guid}/tokens")]
    public async Task<IActionResult> GenerateTokens(Guid productId, [FromBody] GenerateTokensRequest req, CancellationToken ct)
    {
        if (req.Count < 1 || req.Count > MaxTokensPerBatch)
            throw new AppException("VALIDATION_ERROR", 400, $"count must be between 1 and {MaxTokensPerBatch}.",
                new { count = new[] { $"Must be between 1 and {MaxTokensPerBatch}." } });

        var doll = await LoadDollAsync(productId, tracking: false, ct);
        if (!doll.CanMintTokens)
            throw new AppException("DOLL_HAS_NO_MODEL", 409,
                "Link a 3D model with an uploaded file before generating QR codes.");

        var batchLabel = string.IsNullOrWhiteSpace(req.BatchLabel) ? DefaultBatchLabel(DateTime.UtcNow) : req.BatchLabel.Trim();
        var tokens = await _tokenService.GenerateTokensAsync(productId, req.Count, batchLabel, CurrentStaffId, ct);
        var label = tokens.FirstOrDefault()?.BatchLabel ?? batchLabel;

        await _audit.LogAsync(StaffAuditActions.TokensGenerated, "product", productId.ToString(),
            $"{tokens.Count} in {label}", ct: ct);

        var now = DateTime.UtcNow;
        var empty = new Dictionary<Guid, string>();
        return Ok(new
        {
            batchLabel = label,
            tokens = tokens.Select(t => ToTokenDto(t, now, empty)).ToList()
        });
    }

    /// <summary>POST /api/v1/admin/dolls/{productId}/tokens/{tokenId}/revoke — thu hồi mã (không đảo ngược).</summary>
    [HttpPost("{productId:guid}/tokens/{tokenId:guid}/revoke")]
    public async Task<IActionResult> RevokeToken(Guid productId, Guid tokenId, [FromBody] RevokeTokenRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Reason) || req.Reason.Trim().Length > 300)
            throw new AppException("VALIDATION_ERROR", 400, "reason is required (max 300 characters).",
                new { reason = new[] { "Required, max 300 characters." } });

        var token = await _db.DollTokens.FirstOrDefaultAsync(t => t.Id == tokenId && t.DollId == productId, ct)
            ?? throw new AppException("NOT_FOUND", 404, "Token not found.");
        if (token.RevokedAt != null)
            throw new AppException("CONFLICT", 409, "Token is already revoked.");

        var now = DateTime.UtcNow;
        token.Revoke(req.Reason, now);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(StaffAuditActions.TokenRevoked, "token", tokenId.ToString(), token.RevokeReason, ct: ct);

        var emails = await OwnerEmailsAsync(new List<DollToken> { token }, ct);
        return Ok(ToTokenDto(token, now, emails));
    }

    /// <summary>GET /api/v1/admin/dolls/{productId}/tokens/export.csv?batch= — CSV UTF-8 có BOM để in QR.</summary>
    [HttpGet("{productId:guid}/tokens/export.csv")]
    public async Task<IActionResult> ExportCsv(Guid productId, [FromQuery] string? batch, CancellationToken ct)
    {
        var doll = await LoadDollAsync(productId, tracking: false, ct);
        var query = _db.DollTokens.AsNoTracking().Where(t => t.DollId == productId);
        if (!string.IsNullOrWhiteSpace(batch))
            query = query.Where(t => t.BatchLabel == batch);
        var tokens = await query.OrderBy(t => t.GeneratedAt).ToListAsync(ct);

        var now = DateTime.UtcNow;
        var sb = new StringBuilder();
        sb.Append("token,qrUrl,status,batchLabel,generatedAt\n");
        foreach (var t in tokens)
        {
            sb.Append(Csv(t.Token)).Append(',')
              .Append(Csv(QrUrls.For(_config, t.Token))).Append(',')
              .Append(Csv(t.StatusAt(now).ToString())).Append(',')
              .Append(Csv(t.BatchLabel ?? string.Empty)).Append(',')
              .Append(Csv(t.GeneratedAt.ToString("O"))).Append('\n');
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        var fileName = $"qr-{doll.Slug ?? productId.ToString()}-{(string.IsNullOrWhiteSpace(batch) ? "all" : batch)}.csv";
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    private static readonly DollTokenCounts EmptyCounts = new(0, 0, 0, 0);

    private async Task<Product> LoadDollAsync(Guid productId, bool tracking, CancellationToken ct)
    {
        var query = _db.Products.Include(p => p.Model).Include(p => p.Images).AsQueryable();
        if (!tracking) query = query.AsNoTracking();
        var doll = await query.FirstOrDefaultAsync(p => p.Id == productId, ct);
        if (doll == null || doll.ProductType != ProductType.Doll)
            throw new AppException("NOT_FOUND", 404, "Doll not found.");
        return doll;
    }

    /// <summary>Đếm mã theo trạng thái bằng MỘT truy vấn GroupBy (không N+1).</summary>
    private async Task<Dictionary<Guid, DollTokenCounts>> CountTokensAsync(List<Guid> productIds, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var rows = await _db.DollTokens.AsNoTracking()
            .Where(t => productIds.Contains(t.DollId))
            .GroupBy(t => t.DollId)
            .Select(g => new
            {
                DollId = g.Key,
                Revoked = g.Count(t => t.RevokedAt != null),
                Claimed = g.Count(t => t.RevokedAt == null && t.UserId != null),
                Expired = g.Count(t => t.RevokedAt == null && t.UserId == null && t.ExpiresAt <= now),
                Total = g.Count()
            })
            .ToListAsync(ct);

        return rows.ToDictionary(
            r => r.DollId,
            r => new DollTokenCounts(r.Total - r.Revoked - r.Claimed - r.Expired, r.Claimed, r.Revoked, r.Expired));
    }

    private static IQueryable<DollToken> FilterByStatus(IQueryable<DollToken> q, string? status, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(status)) return q;
        return status.Trim().ToLowerInvariant() switch
        {
            "revoked" => q.Where(t => t.RevokedAt != null),
            "claimed" => q.Where(t => t.RevokedAt == null && t.UserId != null),
            "expired" => q.Where(t => t.RevokedAt == null && t.UserId == null && t.ExpiresAt <= now),
            "available" => q.Where(t => t.RevokedAt == null && t.UserId == null && (t.ExpiresAt == null || t.ExpiresAt > now)),
            _ => throw new AppException("VALIDATION_ERROR", 400, "Unknown status filter.",
                new { status = new[] { "available | claimed | revoked | expired" } })
        };
    }

    /// <summary>tokenId → email đã che (traveler → passport account).</summary>
    private async Task<Dictionary<Guid, string>> OwnerEmailsAsync(IReadOnlyCollection<DollToken> tokens, CancellationToken ct)
    {
        var userIds = tokens.Where(t => t.UserId != null).Select(t => t.UserId!.Value).Distinct().ToList();
        if (userIds.Count == 0) return new Dictionary<Guid, string>();

        var owners = await _db.Travelers.AsNoTracking()
            .Where(tr => userIds.Contains(tr.Id) && tr.LinkedAccountId != null)
            .Join(_db.PassportAccounts.AsNoTracking(), tr => tr.LinkedAccountId, a => (Guid?)a.Id,
                (tr, a) => new { TravelerId = tr.Id, a.Email })
            .ToListAsync(ct);
        var byTraveler = owners.ToDictionary(o => o.TravelerId, o => o.Email);

        return tokens
            .Where(t => t.UserId != null && byTraveler.ContainsKey(t.UserId.Value))
            .ToDictionary(t => t.Id, t => Mask(byTraveler[t.UserId!.Value]));
    }

    private TokenDto ToTokenDto(DollToken t, DateTime now, IReadOnlyDictionary<Guid, string> emails) => new(
        t.Id, t.Token, QrUrls.For(_config, t.Token), t.StatusAt(now).ToString(), t.BatchLabel,
        t.GeneratedAt, t.ExpiresAt, t.ClaimedAt, emails.GetValueOrDefault(t.Id), t.RevokedAt, t.RevokeReason);

    private static DollAdminSummary ToSummary(Product d, DollTokenCounts counts) => new(
        d.Id, d.Name, d.NameVi, d.Slug, CoverImage(d), d.IsDeleted,
        d.Model == null ? null : new DollModelRef(d.Model.Id, d.Model.Name, d.Model.HasFile),
        counts);

    private static string? CoverImage(Product d) =>
        d.Images.OrderBy(i => i.SortOrder).Select(i => i.Url).FirstOrDefault() ?? d.ImageUrl;

    internal static string Mask(string email)
    {
        var at = email.IndexOf('@');
        return at <= 1 ? "***" + email[Math.Max(at, 0)..] : email[0] + "***" + email[at..];
    }

    private static string DefaultBatchLabel(DateTime utcNow)
    {
        TimeZoneInfo tz;
        try { tz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"); }
        catch (TimeZoneNotFoundException)
        {
            try { tz = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time"); }
            catch (TimeZoneNotFoundException) { tz = TimeZoneInfo.CreateCustomTimeZone("ICT", TimeSpan.FromHours(7), "ICT", "ICT"); }
        }
        return TimeZoneInfo.ConvertTimeFromUtc(utcNow, tz).ToString("yyyyMMdd-HHmm");
    }

    private static string Csv(string value) =>
        value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
}
