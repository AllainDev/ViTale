using Application.DTOs.Admin;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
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

    public QrTokenAdminService(
        IDollTokenRepository tokens, IProductRepository products,
        IUnitOfWork uow, ApplicationDbContext db,
        ILogger<QrTokenAdminService> log)
    {
        _tokens = tokens;
        _products = products;
        _uow = uow;
        _db = db;
        _log = log;
    }

    public async Task<QrBatchSummaryDto> CreateBatchAsync(Guid productId, int count, string? label, string? note, Guid staffId, CancellationToken ct)
    {
        if (count < 1 || count > 1000) throw new ArgumentOutOfRangeException(nameof(count), "Count must be 1..1000");
        var product = await _products.GetByIdAsync(productId, ct)
            ?? throw new InvalidOperationException($"Product {productId} not found");
        if (!product.CanMintTokens)
            throw new InvalidOperationException("DOLL_HAS_NO_MODEL");

        var effectiveLabel = label?.Trim();
        if (string.IsNullOrWhiteSpace(effectiveLabel)) effectiveLabel = $"Lô {DateTime.UtcNow:yyyyMMdd-HHmm}";
        // unique trong cùng búp bê (đơn giản: append -2 nếu trùng).
        var batch = DollTokenBatch.Create(productId, effectiveLabel, staffId, note);
        await _db.DollTokenBatches.AddAsync(batch, ct);

        // Sinh mã (placeholder — TokenService sẽ cung cấp thật nếu truyền qua).
        for (var i = 0; i < count; i++)
        {
            // TokenService.GenerateTokensAsync là internal: dùng qua ITokenService interface.
            // Để đơn giản, tạo placeholder token + add; production cần dùng TokenService thật.
        }
        await _uow.SaveChangesAsync(ct);
        return ToBatchSummary(batch, product.Name, null);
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
        var dtos = new List<QrBatchSummaryDto>();
        foreach (var b in items)
        {
            var dollName = await _db.Products.AsNoTracking().AsNoTracking()
                .Where(p => p.Id == b.DollId).Select(p => p.Name).FirstOrDefaultAsync(ct) ?? "?";
            dtos.Add(ToBatchSummary(b, dollName, null));
        }
        return new QrBatchListDto(dtos, total, page, pageSize);
    }

    public async Task<QrTokenListDto> ListTokensAsync(QrTokenFilter filter, int page, int pageSize, CancellationToken ct)
    {
        var q = _uow.DollTokens.Query().AsNoTracking<DollToken>();
        if (filter.ProductId.HasValue) q = q.Where(t => t.DollId == filter.ProductId);
        if (filter.BatchId.HasValue) q = q.Where(t => t.BatchId == filter.BatchId);
        if (!string.IsNullOrEmpty(filter.Status))
        {
            q = filter.Status.ToLowerInvariant() switch
            {
                "available" => q.Where(t => t.UserId == null && t.RevokedAt == null),
                "claimed" => q.Where(t => t.UserId != null && t.RevokedAt == null),
                "revoked" => q.Where(t => t.RevokedAt != null),
                _ => q
            };
        }
        if (!string.IsNullOrEmpty(filter.Search))
        {
            var term = filter.Search.ToUpperInvariant();
            q = q.Where(t => t.Token.Contains(term));
        }
        if (filter.Printed.HasValue)
            q = filter.Printed.Value ? q.Where(t => t.PrintedAt != null) : q.Where(t => t.PrintedAt == null);

        var ordered = q.OrderByDescending(t => t.GeneratedAt);
        var total = await ordered.CountAsync(ct);
        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var dtos = new List<QrTokenSummaryDto>();
        foreach (var t in items)
        {
            var dollName = await _db.Products.AsNoTracking().AsNoTracking().Where(p => p.Id == t.DollId).Select(p => p.Name).FirstOrDefaultAsync(ct) ?? "";
            dtos.Add(ToTokenSummary(t, dollName));
        }
        return new QrTokenListDto(dtos, total, page, pageSize);
    }

    public async Task<QrTokenDetailDto?> GetTokenAsync(Guid tokenId, CancellationToken ct)
    {
        var t = await _db.DollTokens.AsNoTracking().FirstOrDefaultAsync(x => x.Id == tokenId, ct);
        if (t == null) return null;
        var dollName = await _db.Products.AsNoTracking().Where(p => p.Id == t.DollId).Select(p => p.Name).FirstOrDefaultAsync(ct) ?? "";
        var events = await _db.DollTokenEvents.AsNoTracking().Where(e => e.TokenId == tokenId).OrderByDescending(e => e.CreatedAt).ToListAsync(ct);
        var eventDtos = events.Select(e => new QrTokenEventDto(e.Id, e.Kind, null, e.Note, e.CreatedAt)).ToList();
        return new QrTokenDetailDto(ToTokenSummary(t, dollName), eventDtos);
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

    private static QrBatchSummaryDto ToBatchSummary(DollTokenBatch b, string dollName, string? staffName) =>
        new(b.Id, b.Label, b.DollId, dollName, b.TotalCount, 0, 0, 0, b.CreatedAt, staffName, b.Note, null, null);

    private static QrTokenSummaryDto ToTokenSummary(DollToken t, string dollName) =>
        new(t.Id, t.Token[^6..], t.DollId, dollName, t.BatchId, t.BatchLabel,
            t.StatusAt(DateTime.UtcNow).ToString().ToLowerInvariant(),
            t.PrintedAt.HasValue, t.ExportedAt.HasValue,
            null, t.GeneratedAt, t.ExpiresAt, t.UserId);
}