using Application.DTOs.Admin;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>V27: CRUD + thao tác hàng loạt mã QR theo lô.</summary>
public class QrTokenAdminService : IQrTokenAdminService
{
    private readonly IDollTokenRepository _tokens;
    private readonly IProductRepository _products;
    private readonly IUnitOfWork _uow;
    private readonly ApplicationDbContext _db;
    private readonly ILogger<QrTokenAdminService> _log;
    private readonly ITokenService _tokenService;
    private readonly string _qrBase;

    public QrTokenAdminService(
        IDollTokenRepository tokens, IProductRepository products,
        IUnitOfWork uow, ApplicationDbContext db,
        ILogger<QrTokenAdminService> log, ITokenService tokenService, IConfiguration config)
    {
        _tokens = tokens;
        _products = products;
        _uow = uow;
        _db = db;
        _log = log;
        _tokenService = tokenService;
        _qrBase = (config["FrontendUrl"] ?? "http://localhost:3000").TrimEnd('/');
    }

    public async Task<QrBatchSummaryDto> CreateBatchAsync(Guid productId, int count, string? label, string? note, Guid staffId, CancellationToken ct)
    {
        if (count < 1 || count > 1000)
            throw new AppException("VALIDATION_ERROR", 400, "count must be between 1 and 1000.",
                new { count = new[] { "Must be between 1 and 1000." } });
        var product = await _db.Products.AsNoTracking().Include(p => p.Model)
            .FirstOrDefaultAsync(p => p.Id == productId && p.ProductType == ProductType.Doll, ct)
            ?? throw new AppException("NOT_FOUND", 404, "Doll not found.");
        if (!product.CanMintTokens)
            throw new AppException("DOLL_HAS_NO_MODEL", 409, "Link a 3D model with an uploaded file before generating QR codes.");

        var effectiveLabel = label?.Trim();
        if (string.IsNullOrWhiteSpace(effectiveLabel)) effectiveLabel = $"Lô {DateTime.UtcNow:yyyyMMdd-HHmm}";
        if (await _db.DollTokenBatches.AnyAsync(b => b.DollId == productId && b.Label == effectiveLabel, ct))
            throw new AppException("CONFLICT", 409, "A batch with this label already exists for this doll.");

        // V3-02 (FINDINGS V3-014): trước đây vòng lặp sinh mã là placeholder rỗng ⇒ lô 0 mã.
        var batch = DollTokenBatch.Create(productId, effectiveLabel, staffId, note);
        _db.DollTokenBatches.Add(batch);
        await _db.SaveChangesAsync(ct);
        var tokens = await _tokenService.GenerateTokensAsync(productId, count, batch.Label, staffId, ct);
        foreach (var t in tokens)
        {
            t.AssignBatch(batch.Id, batch.Label);
            _db.DollTokenEvents.Add(DollTokenEvent.Create(t.Id, "created", staffId));
        }
        batch.IncrementTotal(tokens.Count);
        await _db.SaveChangesAsync(ct);
        return new QrBatchSummaryDto(batch.Id, batch.Label, productId, product.Name, tokens.Count, tokens.Count, 0, 0,
            batch.CreatedAt, null, batch.Note, null, null);
    }

    public Task<QrBatchSummaryDto> UpdateBatchAsync(Guid batchId, string? label, string? note, CancellationToken ct) =>
        throw new NotImplementedException("V27 §4 — backend wire to DollTokenBatch repo in follow-up.");

    public async Task<QrBatchListDto> ListBatchesAsync(Guid? productId, int page, int pageSize, CancellationToken ct)
    {
        var q = _db.DollTokenBatches.AsNoTracking();
        if (productId.HasValue) q = q.Where(b => b.DollId == productId);
        var ordered = q.OrderByDescending(b => b.CreatedAt);
        var total = await ordered.CountAsync(ct);
        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        // V3-02: đếm thật theo trạng thái — MỘT truy vấn GroupBy, không N+1.
        var batchIds = items.Select(b => b.Id).ToList();
        var now = DateTime.UtcNow;
        var counts = await _db.DollTokens.AsNoTracking()
            .Where(t => t.BatchId != null && batchIds.Contains(t.BatchId.Value))
            .GroupBy(t => t.BatchId!.Value)
            .Select(g => new
            {
                BatchId = g.Key,
                Total = g.Count(),
                Revoked = g.Count(t => t.RevokedAt != null),
                Claimed = g.Count(t => t.RevokedAt == null && t.UserId != null),
                Available = g.Count(t => t.RevokedAt == null && t.UserId == null && (t.ExpiresAt == null || t.ExpiresAt > now)),
            })
            .ToDictionaryAsync(x => x.BatchId, ct);
        var names = await DollNamesAsync(items.Select(b => b.DollId), ct);

        var dtos = items.Select(b =>
        {
            counts.TryGetValue(b.Id, out var c);
            return new QrBatchSummaryDto(b.Id, b.Label, b.DollId, names.GetValueOrDefault(b.DollId, "?"),
                c?.Total ?? 0, c?.Available ?? 0, c?.Claimed ?? 0, c?.Revoked ?? 0,
                b.CreatedAt, null, b.Note, null, null);
        }).ToList();
        return new QrBatchListDto(dtos, total, page, pageSize);
    }

    public async Task<QrTokenListDto> ListTokensAsync(QrTokenFilter filter, int page, int pageSize, CancellationToken ct)
    {
        var q = _uow.DollTokens.Query().AsNoTracking<DollToken>();
        if (filter.ProductId.HasValue) q = q.Where(t => t.DollId == filter.ProductId);
        if (filter.BatchId.HasValue) q = q.Where(t => t.BatchId == filter.BatchId);
        if (!string.IsNullOrEmpty(filter.Search))
        {
            var term = filter.Search.Trim().ToUpperInvariant();
            q = q.Where(t => t.Token.Contains(term));
        }
        if (filter.Printed.HasValue)
            q = filter.Printed.Value ? q.Where(t => t.PrintedAt != null) : q.Where(t => t.PrintedAt == null);
        if (!string.IsNullOrWhiteSpace(filter.OwnerEmail))
        {
            var email = filter.OwnerEmail.Trim().ToLowerInvariant();
            var owners = _db.Travelers.Where(tr => tr.LinkedAccountId != null)
                .Join(_db.PassportAccounts.Where(a => a.Email.Contains(email)),
                    tr => tr.LinkedAccountId, a => (Guid?)a.Id, (tr, a) => tr.Id);
            q = q.Where(t => t.UserId != null && owners.Contains(t.UserId.Value));
        }

        // Thẻ đếm nhanh: cùng bộ lọc nhưng bỏ qua lọc trạng thái.
        var now = DateTime.UtcNow;
        var c = await q.GroupBy(_ => 1).Select(g => new
        {
            Total = g.Count(),
            Revoked = g.Count(t => t.RevokedAt != null),
            Claimed = g.Count(t => t.RevokedAt == null && t.UserId != null),
            Expired = g.Count(t => t.RevokedAt == null && t.UserId == null && t.ExpiresAt <= now),
        }).FirstOrDefaultAsync(ct);
        var counts = c == null
            ? new QrStatusCounts(0, 0, 0, 0, 0)
            : new QrStatusCounts(c.Total, c.Total - c.Revoked - c.Claimed - c.Expired, c.Claimed, c.Revoked, c.Expired);

        if (!string.IsNullOrEmpty(filter.Status))
        {
            q = filter.Status.ToLowerInvariant() switch
            {
                "available" => q.Where(t => t.RevokedAt == null && t.UserId == null && (t.ExpiresAt == null || t.ExpiresAt > now)),
                "claimed" => q.Where(t => t.RevokedAt == null && t.UserId != null),
                "revoked" => q.Where(t => t.RevokedAt != null),
                "expired" => q.Where(t => t.RevokedAt == null && t.UserId == null && t.ExpiresAt <= now),
                _ => q
            };
        }

        var ordered = q.OrderByDescending(t => t.GeneratedAt).ThenBy(t => t.Id);
        var total = await ordered.CountAsync(ct);
        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var names = await DollNamesAsync(items.Select(t => t.DollId), ct);
        var emails = await OwnerEmailsAsync(items, ct);
        var dtos = items.Select(t => ToTokenSummary(t, names.GetValueOrDefault(t.DollId, ""), emails)).ToList();
        return new QrTokenListDto(dtos, total, page, pageSize, counts);
    }

    public async Task<QrTokenDetailDto?> GetTokenAsync(Guid tokenId, CancellationToken ct)
    {
        var t = await _db.DollTokens.AsNoTracking().FirstOrDefaultAsync(x => x.Id == tokenId, ct);
        if (t == null) return null;
        var dollName = await _db.Products.AsNoTracking().Where(p => p.Id == t.DollId).Select(p => p.Name).FirstOrDefaultAsync(ct) ?? "";
        var events = await _db.DollTokenEvents.AsNoTracking().Where(e => e.TokenId == tokenId).OrderByDescending(e => e.CreatedAt).ToListAsync(ct);
        var eventDtos = events.Select(e => new QrTokenEventDto(e.Id, e.Kind, null, e.Note, e.CreatedAt)).ToList();
        var emails = await OwnerEmailsAsync(new[] { t }, ct);
        return new QrTokenDetailDto(ToTokenSummary(t, dollName, emails), eventDtos);
    }

    public async Task<QrTokenDetailDto> UpdateTokenAsync(Guid tokenId, string? note, DateTime? expiresAt, CancellationToken ct)
    {
        var t = await _db.DollTokens.FirstOrDefaultAsync(x => x.Id == tokenId, ct)
            ?? throw new InvalidOperationException("NOT_FOUND");
        if (note != null) t.SetNote(string.IsNullOrEmpty(note) ? null : note.Trim());
        if (expiresAt.HasValue) t.ExtendExpiry(expiresAt.Value);
        await _db.SaveChangesAsync(ct);
        return (await GetTokenAsync(tokenId, ct))!;
    }

    public async Task<QrTokenDetailDto> RevokeAsync(Guid tokenId, string reason, Guid staffId, CancellationToken ct)
    {
        var t = await _db.DollTokens.FirstOrDefaultAsync(x => x.Id == tokenId, ct)
            ?? throw new InvalidOperationException("NOT_FOUND");
        t.Revoke(reason, DateTime.UtcNow);
        _db.DollTokenEvents.Add(DollTokenEvent.Create(tokenId, "revoked", staffId, null, reason));
        await _db.SaveChangesAsync(ct);
        return (await GetTokenAsync(tokenId, ct))!;
    }

    public async Task<QrTokenDetailDto> RestoreAsync(Guid tokenId, Guid staffId, CancellationToken ct)
    {
        var t = await _db.DollTokens.FirstOrDefaultAsync(x => x.Id == tokenId, ct)
            ?? throw new InvalidOperationException("NOT_FOUND");
        try { t.Restore(); }
        catch (InvalidOperationException) { throw new InvalidOperationException("TOKEN_NOT_RESTORABLE"); }
        _db.DollTokenEvents.Add(DollTokenEvent.Create(tokenId, "restored", staffId));
        await _db.SaveChangesAsync(ct);
        return (await GetTokenAsync(tokenId, ct))!;
    }

    public async Task DeleteAsync(Guid tokenId, Guid staffId, CancellationToken ct)
    {
        var t = await _db.DollTokens.FirstOrDefaultAsync(x => x.Id == tokenId, ct)
            ?? throw new InvalidOperationException("NOT_FOUND");
        if (!t.CanHardDelete) throw new InvalidOperationException("TOKEN_NOT_DELETABLE");
        var events = _db.DollTokenEvents.Where(e => e.TokenId == tokenId);
        _db.DollTokenEvents.RemoveRange(events);
        _db.DollTokens.Remove(t);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<QrBulkResultDto> BulkRevokeAsync(IReadOnlyList<Guid> tokenIds, string reason, Guid staffId, CancellationToken ct)
    {
        if (tokenIds.Count > 1000) throw new InvalidOperationException("EXPORT_TOO_LARGE");
        var tokens = await _db.DollTokens.Where(t => tokenIds.Contains(t.Id)).ToListAsync(ct);
        var skipped = new List<QrBulkSkipDto>();
        int succeeded = 0;
        foreach (var t in tokens)
        {
            if (t.RevokedAt.HasValue) { skipped.Add(new QrBulkSkipDto(t.Id, "already-revoked")); continue; }
            t.Revoke(reason, DateTime.UtcNow);
            _db.DollTokenEvents.Add(DollTokenEvent.Create(t.Id, "revoked", staffId, null, reason));
            succeeded++;
        }
        await _db.SaveChangesAsync(ct);
        return new QrBulkResultDto(tokenIds.Count, succeeded, skipped.Count, skipped);
    }

    public async Task<QrBulkResultDto> BulkMarkPrintedAsync(IReadOnlyList<Guid> tokenIds, Guid staffId, CancellationToken ct)
    {
        if (tokenIds.Count > 1000) throw new InvalidOperationException("EXPORT_TOO_LARGE");
        var tokens = await _db.DollTokens.Where(t => tokenIds.Contains(t.Id)).ToListAsync(ct);
        var skipped = new List<QrBulkSkipDto>();
        int succeeded = 0;
        foreach (var t in tokens)
        {
            if (t.RevokedAt.HasValue) { skipped.Add(new QrBulkSkipDto(t.Id, "already-revoked")); continue; }
            if (t.ExportedAt.HasValue) { skipped.Add(new QrBulkSkipDto(t.Id, "exported-or-printed")); continue; }
            t.MarkPrinted(DateTime.UtcNow);
            _db.DollTokenEvents.Add(DollTokenEvent.Create(t.Id, "printed", staffId));
            succeeded++;
        }
        await _db.SaveChangesAsync(ct);
        return new QrBulkResultDto(tokenIds.Count, succeeded, skipped.Count, skipped);
    }

    public async Task<QrTokenDetailDto> TransferAsync(Guid tokenId, string email, string reason, Guid staffId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(email)) throw new InvalidOperationException("EMAIL_REQUIRED");
        var normalized = email.Trim().ToLowerInvariant();
        var t = await _db.DollTokens.FirstOrDefaultAsync(x => x.Id == tokenId, ct)
            ?? throw new InvalidOperationException("NOT_FOUND");
        if (!t.UserId.HasValue) throw new InvalidOperationException("TOKEN_NOT_CLAIMED");
        if (t.RevokedAt.HasValue) throw new InvalidOperationException("TOKEN_REVOKED");

        // Tìm tài khoản đăng ký chưa xoá.
        var account = await _db.PassportAccounts
            .Where(a => a.Email == normalized && a.DeletedAt == null)
            .Select(a => new { a.Id })
            .FirstOrDefaultAsync(ct)
            ?? throw new InvalidOperationException("TRANSFER_TARGET_NOT_FOUND");
        var targetTraveler = await _db.Travelers.FirstOrDefaultAsync(x => x.LinkedAccountId == account.Id, ct)
            ?? throw new InvalidOperationException("TRANSFER_TARGET_NOT_FOUND");

        var oldOwner = t.UserId.Value;
        try { t.TransferTo(targetTraveler.Id); }
        catch (InvalidOperationException ex) { throw new InvalidOperationException(ex.Message); }

        // Cập nhật ActiveDollId: chủ mới chưa có thì đặt; chủ cũ nếu đang chọn búp bê này và không còn mã khác của búp bê thì đặt null.
        var newOwner = await _db.Travelers.FirstAsync(x => x.Id == targetTraveler.Id, ct);
        if (!newOwner.ActiveDollId.HasValue) newOwner.SetActiveDoll(t.DollId);

        var oldOwnerEntity = await _db.Travelers.FirstOrDefaultAsync(x => x.Id == oldOwner, ct);
        if (oldOwnerEntity?.ActiveDollId == t.DollId)
        {
            var hasOtherToken = await _db.DollTokens.AnyAsync(x =>
                x.UserId == oldOwner && x.DollId == t.DollId && x.Id != t.Id && x.RevokedAt == null, ct);
            if (!hasOtherToken) oldOwnerEntity.SetActiveDoll(null);
        }

        _db.DollTokenEvents.Add(DollTokenEvent.Create(
            tokenId, "transferred", staffId, null,
            $"from {oldOwner.ToString()[..8]}→{targetTraveler.Id.ToString()[..8]}: {reason}"));
        await _db.SaveChangesAsync(ct);
        return (await GetTokenAsync(tokenId, ct))!;
    }

    private async Task<Dictionary<Guid, string>> DollNamesAsync(IEnumerable<Guid> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        return await _db.Products.AsNoTracking().Where(p => list.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Name, ct);
    }

    /// <summary>tokenId → email đầy đủ của chủ (traveler → passport account). E8: Manager xem email đầy đủ.</summary>
    private async Task<Dictionary<Guid, string>> OwnerEmailsAsync(IReadOnlyCollection<DollToken> tokens, CancellationToken ct)
    {
        var userIds = tokens.Where(t => t.UserId != null).Select(t => t.UserId!.Value).Distinct().ToList();
        if (userIds.Count == 0) return new();
        var byTraveler = await _db.Travelers.AsNoTracking()
            .Where(tr => userIds.Contains(tr.Id) && tr.LinkedAccountId != null)
            .Join(_db.PassportAccounts.AsNoTracking(), tr => tr.LinkedAccountId, a => (Guid?)a.Id,
                (tr, a) => new { TravelerId = tr.Id, a.Email })
            .ToDictionaryAsync(o => o.TravelerId, o => o.Email, ct);
        return tokens.Where(t => t.UserId != null && byTraveler.ContainsKey(t.UserId.Value))
            .ToDictionary(t => t.Id, t => byTraveler[t.UserId!.Value]);
    }

    private static string Mask(string email)
    {
        var at = email.IndexOf('@');
        return at <= 1 ? "***" + email[Math.Max(at, 0)..] : email[0] + "***" + email[at..];
    }

    private QrTokenSummaryDto ToTokenSummary(DollToken t, string dollName, IReadOnlyDictionary<Guid, string> emails)
    {
        var email = emails.GetValueOrDefault(t.Id);
        return new(t.Id, t.Token[^6..], t.DollId, dollName, t.BatchId, t.BatchLabel,
            t.StatusAt(DateTime.UtcNow).ToString().ToLowerInvariant(),
            t.PrintedAt.HasValue, t.ExportedAt.HasValue,
            email == null ? null : Mask(email), t.GeneratedAt, t.ExpiresAt, t.UserId,
            t.Token, $"{_qrBase}/scan#t={Uri.EscapeDataString(t.Token)}", email, t.ClaimedAt);
    }
}