using System.Text.Json;
using System.Text.RegularExpressions;
using Application.DTOs.Admin;
using Application.Interfaces.Services;
using Application.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services;

/// <summary>
/// V3-01: nhập mã QR đã in (vd Lô 01 — Nàng Tấm). Không sinh mã, không đổi định dạng/thuật toán ký (D17):
/// chỉ kiểm chữ ký bằng <see cref="ITokenService.HasValidSignature"/> rồi ghi mã vào một lô.
/// </summary>
public partial class QrImportService : IQrImportService
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromDays(365 * 5);

    [GeneratedRegex("^VID-(?:[0-9A-HJKMNP-TV-Z]{5}-){5}[0-9A-HJKMNP-TV-Z]{6}$")]
    private static partial Regex TokenFormat();

    private readonly ApplicationDbContext _db;
    private readonly ITokenService _tokens;

    public QrImportService(ApplicationDbContext db, ITokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    private sealed record Payload(List<string> New, List<string> Attach);

    public async Task<QrImportPreviewDto> PreviewAsync(byte[] file, Guid productId, Guid staffId, CancellationToken ct)
    {
        var product = await _db.Products.AsNoTracking().Include(p => p.Model)
            .FirstOrDefaultAsync(p => p.Id == productId && !p.IsDeleted && p.ProductType == ProductType.Doll, ct)
            ?? throw new AppException("NOT_FOUND", 404, "Doll not found.");

        var rows = QrImportCsvParser.Parse(file);

        // Phân loại phần không cần DB trước (định dạng, trùng trong file, chữ ký).
        var results = new string[rows.Count];
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var candidates = new List<int>();
        for (var i = 0; i < rows.Count; i++)
        {
            var t = rows[i].Token;
            if (!TokenFormat().IsMatch(t)) results[i] = QrImportResults.InvalidFormat;
            else if (!seen.Add(t)) results[i] = QrImportResults.DuplicateInFile;
            else if (!_tokens.HasValidSignature(t)) results[i] = QrImportResults.InvalidSignature;
            else candidates.Add(i);
        }

        var candidateTokens = candidates.Select(i => rows[i].Token).ToList();
        var existing = await _db.DollTokens.AsNoTracking()
            .Where(t => candidateTokens.Contains(t.Token))
            .Select(t => new { t.Token, t.DollId, t.BatchId })
            .ToDictionaryAsync(t => t.Token, ct);

        var payload = new Payload(new(), new());
        foreach (var i in candidates)
        {
            var t = rows[i].Token;
            if (!existing.TryGetValue(t, out var e)) { results[i] = QrImportResults.New; payload.New.Add(t); }
            else if (e.DollId != productId) results[i] = QrImportResults.Conflict;
            else if (e.BatchId == null) { results[i] = QrImportResults.Attach; payload.Attach.Add(t); }
            else results[i] = QrImportResults.ExistsSameBatch;
        }

        var now = DateTime.UtcNow;
        await _db.QrImportPreviews.Where(p => p.ExpiresAt < now).ExecuteDeleteAsync(ct);
        var preview = QrImportPreview.Create(staffId, productId, JsonSerializer.Serialize(payload), now);
        _db.QrImportPreviews.Add(preview);
        await _db.SaveChangesAsync(ct);

        int Count(string r) => results.Count(x => x == r);
        var counts = new QrImportCounts(
            Count(QrImportResults.New), Count(QrImportResults.Attach), Count(QrImportResults.ExistsSameBatch),
            Count(QrImportResults.Conflict), Count(QrImportResults.InvalidFormat),
            Count(QrImportResults.InvalidSignature), Count(QrImportResults.DuplicateInFile));

        var warnings = new List<string>();
        if (!product.CanMintTokens)
            warnings.Add("Búp bê chưa có model 3D đã tải lên R2 — mã vẫn được nhập, nhưng nên tải model trước khi bán.");

        return new QrImportPreviewDto(
            preview.Id, preview.ExpiresAt, product.Id, product.Name, counts,
            rows.Select((r, i) => new QrImportRowDto(r.Line, Last6(r.Token), results[i])).ToList(),
            warnings);
    }

    public async Task<QrImportCommitResultDto> CommitAsync(
        Guid previewId, string? batchLabel, string? note, Guid staffId, CancellationToken ct)
    {
        var label = batchLabel?.Trim() ?? "";
        if (label.Length is 0 or > 64)
            throw new AppException("VALIDATION_ERROR", 400, "batchLabel is required (max 64 characters).",
                new { batchLabel = new[] { "Required, max 64 characters." } });

        var now = DateTime.UtcNow;
        var preview = await _db.QrImportPreviews.FirstOrDefaultAsync(p => p.Id == previewId, ct);
        if (preview == null || !preview.IsUsableBy(staffId, now))
            throw new AppException("IMPORT_PREVIEW_EXPIRED", 410, "Preview expired or already committed.");

        var productId = preview.ProductId;
        if (await _db.DollTokenBatches.AnyAsync(b => b.DollId == productId && b.Label == label, ct))
            throw new AppException("CONFLICT", 409, "A batch with this label already exists for this doll.");

        var payload = JsonSerializer.Deserialize<Payload>(preview.Payload)!;
        var all = payload.New.Concat(payload.Attach).ToList();
        // Kiểm lại lúc commit: dữ liệu có thể đổi trong 15 phút xem trước.
        var existing = await _db.DollTokens.Where(t => all.Contains(t.Token)).ToDictionaryAsync(t => t.Token, ct);

        var batch = DollTokenBatch.Create(productId, label, staffId, note);
        _db.DollTokenBatches.Add(batch);

        int created = 0, attached = 0;
        foreach (var token in payload.New)
        {
            if (existing.ContainsKey(token)) continue;
            var t = new DollToken(productId, token, now.Add(TokenLifetime));
            t.SetOrigin(batch.Label, staffId);
            t.AssignBatch(batch.Id, batch.Label);
            _db.DollTokens.Add(t);
            _db.DollTokenEvents.Add(DollTokenEvent.Create(t.Id, "created", staffId, null, "nhập từ file"));
            created++;
        }
        foreach (var token in payload.Attach)
        {
            if (!existing.TryGetValue(token, out var t) || t.DollId != productId || t.BatchId != null) continue;
            t.AssignBatch(batch.Id, batch.Label);
            _db.DollTokenEvents.Add(DollTokenEvent.Create(t.Id, "noted", staffId, null, "gắn vào lô khi nhập"));
            attached++;
        }

        batch.IncrementTotal(created + attached);
        preview.MarkCommitted(now);
        await _db.SaveChangesAsync(ct); // một lần = một transaction

        return new QrImportCommitResultDto(batch.Id, created, attached, all.Count - created - attached);
    }

    private static string Last6(string token) => token.Length <= 6 ? token : token[^6..];
}
