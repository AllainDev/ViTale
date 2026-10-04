using System.Globalization;
using Infrastructure.Persistence;
using Application.DTOs.Admin;
using Application.Interfaces.Persistence;
using Domain.Enums;
using Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApi.Security;

namespace WebApi.Controllers.Admin;

/// <summary>V17: thống kê kinh doanh cho Manager (01-CONTRACTS C.3). Range: giờ VN.</summary>
[Route("api/v1/admin/reports")]
[Microsoft.AspNetCore.Authorization.Authorize(Policy = StaffPolicies.Manager)]
public class ReportsController : StaffControllerBase
{
    private const int MaxRangeDays = 366;

    private readonly ApplicationDbContext _db;
    public ReportsController(ApplicationDbContext db) { _db = db; }

    private static AppException InvalidRange() => new("VALIDATION_ERROR", 400, "Invalid range.", new { field = "from/to" });

    private static (DateTime fromUtc, DateTime toUtcExclusive, DateOnly from, DateOnly to) ResolveRange(DateOnly? from, DateOnly? to)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var f = from ?? today.AddDays(-29);
        var t = to ?? today;
        if (t < f || (t.ToDateTime(TimeOnly.MinValue) - f.ToDateTime(TimeOnly.MinValue)).TotalDays > MaxRangeDays) throw InvalidRange();
        var fromUtc = f.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified).AddHours(-7); // 00:00 VN → UTC
        var toUtcExclusive = t.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified).AddHours(-7);
        return (DateTime.SpecifyKind(fromUtc, DateTimeKind.Utc), DateTime.SpecifyKind(toUtcExclusive, DateTimeKind.Utc), f, t);
    }

    private static DateOnly VnDate(DateTime utc) => DateOnly.FromDateTime(utc.AddHours(7));

    /// <summary>Gom theo ngày VN trong bộ nhớ (EF không dịch hàm C# trong GroupBy), đủ mọi ngày trong khoảng.</summary>
    // ponytail: kéo timestamp về RAM — ổn tới vài trăm nghìn dòng/khoảng; lớn hơn thì chuyển sang SqlQuery group-by date.
    private static List<DayCount> ByDay(IEnumerable<DateTime> utcTimes, DateOnly f, DateOnly t)
    {
        var counts = utcTimes.GroupBy(VnDate).ToDictionary(g => g.Key, g => g.Count());
        var list = new List<DayCount>();
        for (var d = f; d <= t; d = d.AddDays(1)) list.Add(new DayCount(d, counts.GetValueOrDefault(d)));
        return list;
    }

    [HttpGet("overview")]
    public async Task<IActionResult> Overview([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        var (fUtc, tUtc, f, t) = ResolveRange(from, to);

        var generated = await _db.DollTokens.CountAsync(tk => tk.GeneratedAt >= fUtc && tk.GeneratedAt < tUtc, ct);
        var claimedQ = _db.DollTokens.Where(tk => tk.ClaimedAt != null && tk.ClaimedAt >= fUtc && tk.ClaimedAt < tUtc && tk.RevokedAt == null);
        var claimedTimes = await claimedQ.Select(tk => tk.ClaimedAt!.Value).ToListAsync(ct);
        var claimed = claimedTimes.Count;
        var claimRate = generated > 0 ? Math.Round((double)claimed / generated, 3) : 0d;
        var claimsByDay = ByDay(claimedTimes, f, t);

        var dollCounts = await claimedQ.GroupBy(tk => tk.DollId)
            .Select(g => new { ProductId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).Take(10).ToListAsync(ct);
        var dollIds = dollCounts.Select(x => x.ProductId).ToList();
        var dollNames = await _db.Products.Where(p => dollIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Name, ct);
        var claimsByDoll = dollCounts.Select(x => new DollClaim(x.ProductId, dollNames.GetValueOrDefault(x.ProductId, "?"), x.Count)).ToList();

        var reqQ = _db.CustomerRequests.Where(r => r.CreatedAt >= fUtc && r.CreatedAt < tUtc);
        var requestsByType = (await reqQ.GroupBy(r => r.Type).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct))
            .Select(x => new TypeCount(x.Key.ToString(), x.Count)).ToList();
        var requestStatus = (await reqQ.GroupBy(r => r.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct))
            .Select(x => new StatusCount(x.Key.ToString(), x.Count)).ToList();

        // Trung vị (giờ) từ lúc tạo tới event "status" ĐẦU TIÊN của mỗi phiếu tạo trong khoảng.
        var firstResponses = await _db.CustomerRequestEvents.Where(e => e.Kind == "status")
            .GroupBy(e => e.RequestId).Select(g => new { RequestId = g.Key, First = g.Min(x => x.CreatedAt) })
            .Join(reqQ, e => e.RequestId, r => r.Id, (e, r) => new { r.CreatedAt, e.First })
            .ToListAsync(ct);
        double? medianHours = null;
        if (firstResponses.Count > 0)
        {
            var h = firstResponses.Select(x => (x.First - x.CreatedAt).TotalHours).OrderBy(x => x).ToList();
            var mid = h.Count / 2;
            medianHours = Math.Round(h.Count % 2 == 1 ? h[mid] : (h[mid - 1] + h[mid]) / 2, 1);
        }

        var checkinQ = _db.CheckinRecords.Where(c => c.CheckinAt >= fUtc && c.CheckinAt < tUtc);
        var checkinTimes = await checkinQ.Select(c => c.CheckinAt).ToListAsync(ct);
        var checkinsByDay = ByDay(checkinTimes, f, t);
        var cpCounts = await checkinQ.GroupBy(c => c.CheckpointId)
            .Select(g => new { Id = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count).Take(10).ToListAsync(ct);
        var cpIds = cpCounts.Select(x => x.Id).ToList();
        var cpNames = await _db.Checkpoints.Where(c => cpIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        var topCheckpoints = cpCounts.Select(x => new CheckpointCount(x.Id, cpNames.GetValueOrDefault(x.Id, "?"), x.Count)).ToList();

        var userTimes = await _db.PassportAccounts.IgnoreQueryFilters()
            .Where(a => a.AnonymizedAt == null && a.CreatedAt >= fUtc && a.CreatedAt < tUtc)
            .Select(a => a.CreatedAt).ToListAsync(ct);
        var newUsersByDay = ByDay(userTimes, f, t);

        return Ok(new OverviewResponse(f, t, new OverviewTokens(generated, claimed, claimRate),
            new OverviewRequests(requestsByType, requestStatus, medianHours),
            new OverviewCheckins(checkinTimes.Count, checkinsByDay),
            new OverviewNewUsers(userTimes.Count, newUsersByDay),
            claimsByDay, claimsByDoll, requestStatus, topCheckpoints, newUsersByDay));
    }

    /// <summary>Ô CSV an toàn: bọc ngoặc kép khi cần + chặn công thức Excel (=, +, -, @).</summary>
    private static string Csv(string? v)
    {
        v ??= string.Empty;
        if (v.Length > 0 && "=+-@".Contains(v[0])) v = "'" + v;
        return v.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
    }

    [HttpGet("export.csv")]
    public async Task<IActionResult> ExportCsv([FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] string? dataset, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dataset)) throw new AppException("VALIDATION_ERROR", 400, "dataset required.", new { field = "dataset" });
        var (fUtc, tUtc, f, t) = ResolveRange(from, to);
        var sb = new System.Text.StringBuilder();
        sb.Append('﻿');
        switch (dataset.ToLowerInvariant())
        {
            case "claims":
            {
                sb.AppendLine("date,doll,token_last6");
                var rows = await _db.DollTokens
                    .Where(tk => tk.ClaimedAt != null && tk.ClaimedAt >= fUtc && tk.ClaimedAt < tUtc && tk.RevokedAt == null)
                    .Join(_db.Products, tk => tk.DollId, p => p.Id, (tk, p) => new { ClaimedAt = tk.ClaimedAt!.Value, tk.Token, p.Name })
                    .OrderBy(x => x.ClaimedAt).ToListAsync(ct);
                foreach (var r in rows)
                    sb.AppendLine($"{VnDate(r.ClaimedAt):yyyy-MM-dd},{Csv(r.Name)},{Csv(r.Token.Length >= 6 ? r.Token[^6..] : r.Token)}");
                break;
            }
            case "requests":
            {
                sb.AppendLine("code,type,status,createdAt,firstResponseAt");
                var rows = await _db.CustomerRequests.Where(r => r.CreatedAt >= fUtc && r.CreatedAt < tUtc)
                    .OrderBy(r => r.CreatedAt).Select(r => new { r.Id, r.Code, r.Type, r.Status, r.CreatedAt }).ToListAsync(ct);
                var ids = rows.Select(r => r.Id).ToList();
                var first = await _db.CustomerRequestEvents.Where(e => e.Kind == "status" && ids.Contains(e.RequestId))
                    .GroupBy(e => e.RequestId).Select(g => new { g.Key, First = g.Min(x => x.CreatedAt) })
                    .ToDictionaryAsync(x => x.Key, x => x.First, ct);
                foreach (var r in rows)
                    sb.AppendLine($"{Csv(r.Code)},{r.Type},{r.Status},{r.CreatedAt:o},{(first.TryGetValue(r.Id, out var fr) ? fr.ToString("o") : "")}");
                break;
            }
            case "checkins":
            {
                sb.AppendLine("date,checkpoint,count");
                var rows = await _db.CheckinRecords.Where(c => c.CheckinAt >= fUtc && c.CheckinAt < tUtc)
                    .Select(c => new { c.CheckinAt, c.CheckpointId }).ToListAsync(ct);
                var cpLookup = await _db.Checkpoints.ToDictionaryAsync(c => c.Id, c => c.Name, ct);
                foreach (var g in rows.GroupBy(r => (Day: VnDate(r.CheckinAt), r.CheckpointId)).OrderBy(g => g.Key.Day))
                    sb.AppendLine($"{g.Key.Day:yyyy-MM-dd},{Csv(cpLookup.GetValueOrDefault(g.Key.CheckpointId))},{g.Count()}");
                break;
            }
            default:
                throw new AppException("VALIDATION_ERROR", 400, "Unknown dataset.", new { field = "dataset" });
        }
        return File(System.Text.Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"report-{dataset.ToLowerInvariant()}-{f:yyyyMMdd}-{t:yyyyMMdd}.csv");
    }
}
