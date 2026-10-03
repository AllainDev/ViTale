using System.Globalization;
using System.IO.Compression;
using System.Text;
using Application.Interfaces.Persistence;
using Application.Interfaces.Services;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>V27: ZIP manifest + print-sheet; SVG-only placeholder cho QR (chưa có QRCoder).
/// Production: render PNG/SVG qua QRCoder.SvgQRCode/PngByteQRCode.</summary>
public class QrExportService : IQrExportService
{
    private const int MaxCodes = 1000;

    private readonly IUnitOfWork _uow;
    private readonly IConfiguration _config;
    private readonly ILogger<QrExportService> _log;

    public QrExportService(IUnitOfWork uow, IConfiguration config, ILogger<QrExportService> log)
    {
        _uow = uow;
        _config = config;
        _log = log;
    }

    public async Task<(byte[] Zip, string FileName)> ExportAsync(
        IReadOnlyList<Guid>? tokenIds,
        Guid? batchId,
        bool includeRevoked,
        Guid staffId,
        CancellationToken ct)
    {
        var tokens = await ResolveTokensAsync(tokenIds, batchId, includeRevoked, ct);
        if (tokens.Count > MaxCodes)
            throw new InvalidOperationException($"EXPORT_TOO_LARGE: max {MaxCodes} codes per export.");

        var qrBase = (_config["FrontendUrl"] ?? "http://localhost:3000").TrimEnd('/');
        var dollNames = await LoadDollNamesAsync(tokens.Select(t => t.DollId).Distinct().ToList(), ct);

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            // manifest.csv
            var manifest = new StringBuilder();
            manifest.AppendLine("last6,token,qrUrl,doll,batch,status,generatedAt,expiresAt");
            foreach (var t in tokens)
            {
                var qrUrl = $"{qrBase}/scan#t={t.Token}";
                var dollName = dollNames.TryGetValue(t.DollId, out var n) ? n : "";
                manifest.Append(CultureInfo.InvariantCulture,
                    $"{t.Token[^6..]},{t.Token},{qrUrl},{Csv(dollName)},{Csv(t.BatchLabel ?? "")},{t.StatusAt(DateTime.UtcNow).ToString().ToLowerInvariant()}," +
                    $"{t.GeneratedAt:O},{t.ExpiresAt?.ToString("O") ?? ""}");
                manifest.AppendLine();
            }
            await WriteEntryAsync(zip, "manifest.csv", manifest.ToString(), ct);

            // print-sheet.html
            var sheet = BuildPrintSheet(tokens, dollNames, qrBase);
            await WriteEntryAsync(zip, "print-sheet.html", sheet, ct);
        }
        var fileName = $"vitale-qr-{DateTime.UtcNow:yyyyMMddHHmm}.zip";
        return (ms.ToArray(), fileName);
    }

    private async Task<List<DollToken>> ResolveTokensAsync(
        IReadOnlyList<Guid>? tokenIds, Guid? batchId, bool includeRevoked, CancellationToken ct)
    {
        var q = _uow.DollTokens.Query().AsNoTracking<DollToken>().OrderByDescending(t => t.GeneratedAt);
        IReadOnlyList<DollToken> list;
        if (tokenIds is { Count: > 0 })
            list = await q.Where(t => tokenIds.Contains(t.Id)).ToListAsync(ct);
        else if (batchId.HasValue)
            list = await q.Where(t => t.BatchId == batchId).ToListAsync(ct);
        else
            throw new InvalidOperationException("Provide tokenIds or batchId.");
        if (!includeRevoked) list = list.Where(t => t.RevokedAt == null).ToList();
        return list.ToList();
    }

    private async Task<Dictionary<Guid, string>> LoadDollNamesAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        var rows = await _uow.Products.Query().AsNoTracking()
            .Where(p => ids.Contains(p.Id)).Select(p => new { p.Id, p.Name }).ToListAsync(ct);
        return rows.ToDictionary(r => r.Id, r => r.Name);
    }

    private static async Task WriteEntryAsync(ZipArchive zip, string name, string content, CancellationToken ct)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        await using var es = entry.Open();
        await using var sw = new StreamWriter(es, new UTF8Encoding(true));
        await sw.WriteAsync(content.AsMemory(), ct);
    }

    private static string Csv(string v)
    {
        if (v.Contains(',') || v.Contains('"') || v.Contains('\n'))
            return $"\"{v.Replace("\"", "\"\"")}\"";
        return v;
    }

    private static string BuildPrintSheet(List<DollToken> tokens, IReadOnlyDictionary<Guid, string> dollNames, string qrBase)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!doctype html><html lang=\"vi\"><head><meta charset=\"utf-8\"/>");
        sb.AppendLine("<title>ViTale — Print sheet</title>");
        sb.AppendLine("<style>@page{size:A4;margin:10mm}body{font-family:Arial,sans-serif;margin:0}");
        sb.AppendLine(".grid{display:grid;grid-template-columns:repeat(3,60mm);gap:4mm;justify-content:center}");
        sb.AppendLine(".card{width:60mm;height:80mm;border:1px solid #ccc;border-radius:6px;display:flex;flex-direction:column;align-items:center;justify-content:space-between;padding:4mm;box-sizing:border-box}");
        sb.AppendLine(".qr{width:40mm;height:40mm;border:1px solid #999;display:grid;place-items:center;font-size:9px;color:#666}");
        sb.AppendLine(".name{font-size:11px;font-weight:bold;text-align:center}.tail{font-family:monospace;font-size:12px}</style>");
        sb.AppendLine("</head><body><div class=\"grid\">");
        foreach (var t in tokens)
        {
            var qrUrl = $"{qrBase}/scan#t={t.Token}";
            var name = dollNames.TryGetValue(t.DollId, out var n) ? n : "";
            sb.Append("<div class=\"card\">");
            sb.Append("<div class=\"name\">").Append(System.Net.WebUtility.HtmlEncode(name)).AppendLine("</div>");
            sb.Append("<div class=\"qr\">QR<br/>").Append(System.Net.WebUtility.HtmlEncode(t.Token[^6..])).AppendLine("</div>");
            sb.Append("<div class=\"tail\">").Append(System.Net.WebUtility.HtmlEncode(t.Token[^6..])).AppendLine("</div>");
            sb.Append("<div class=\"tail\" style=\"font-size:8px\">").Append(System.Net.WebUtility.HtmlEncode(qrUrl)).AppendLine("</div>");
            sb.AppendLine("</div>");
        }
        sb.AppendLine("</div></body></html>");
        return sb.ToString();
    }
}