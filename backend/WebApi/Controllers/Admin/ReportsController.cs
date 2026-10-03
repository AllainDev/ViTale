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

    private static DateOnly UtcDate(DateTime utc) => DateOnly.FromDateTime(utc.AddHours(7));

    [HttpGet("overview")]
    public async Task<IActionResult> Overview([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        var (fUtc, tUtc, f, t) = ResolveRange(from, to);

        // Tokens
        var generated = await _db.DollTokens.CountAsync(tk => tk.GeneratedAt >= fUtc && tk.GeneratedAt < tUtc, ct);
        var claimed = await _db.DollTokens.CountAsync(tk => tk.ClaimedAt != null && tk.ClaimedAt >= fUtc && tk.ClaimedAt < tUtc && tk.RevokedAt == null, ct);
        var claimRate = generated > 0 ? Math.Round((double)claimed / generated, 3) : 0d;

        // claimsByDay đủ mọi ngày trong khoảng
        var claimsByDayRaw = await _db.DollTokens
            .Where(tk => tk.ClaimedAt != null && tk.ClaimedAt >= fUtc && tk.ClaimedAt < tUtc && tk.RevokedAt == null)
            .GroupBy(tk => UtcDate(tk.ClaimedAt.Value))
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var claimsByDay = BuildDayRange(f, t).Select(d => new DayCount(d, claimsByDayRaw.FirstOrDefault(x => x.Day == d)?.Count ?? 0)).ToList();

        var claimsByDoll = await _db.DollTokens
            .Where(tk => tk.ClaimedAt != null && tk.ClaimedAt >= fUtc && tk.ClaimedAt < tUtc && tk.RevokedAt == null && tk.DollId != Guid.Empty)
            .GroupBy(tk => tk.DollId)
            .Select(g => new { ProductId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).Take(10)
            .Join(_db.Products, x => x.ProductId, p => p.Id, (x, p) => new DollClaim(p.Id, p.Name, x.Count))
            .ToListAsync(ct);

        // Requests
        var requestsByType = await _db.CustomerRequests.Where(r => r.CreatedAt >= fUtc && r.CreatedAt < tUtc)
            .GroupBy(r => r.Type).Select(g => new TypeCount(g.Key.ToString(), g.Count())).ToListAsync(ct);
        var requestStatus = await _db.CustomerRequests.Where(r => r.CreatedAt >= fUtc && r.CreatedAt < tUtc)
            .GroupBy(r => r.Status).Select(g => new StatusCount(g.Key.ToString(), g.Count())).ToListAsync(ct);

        // Median first response (giờ) — dùng raw SQL percentile_cont cho PostgreSQL; fallback trong bộ nhớ.
        double? medianHours = null;
        var firstResponseRaw = await _db.CustomerRequestEvents
            .Where(e => e.Kind == "status" && e.CreatedAt >= fUtc && e.CreatedAt < tUtc)
            .Join(_db.CustomerRequests.Where(r => r.CreatedAt >= fUtc && r.CreatedAt < tUtc),
                e => e.RequestId, r => r.Id, (e, r) => new { RCreated = r.CreatedAt, ECreated = e.CreatedAt })
            .ToListAsync(ct);
        if (firstResponseRaw.Count > 0)
        {
            var deltas = firstResponseRaw.Select(x => (x.ECreated - x.RCreated).TotalHours).OrderBy(h => h).ToList();
            medianHours = Math.Round(deltas[deltas.Count / 2], 1);
        }

        // Checkins
        var checkinTotal = await _db.CheckinRecords.CountAsync(c => c.CheckinAt >= fUtc && c.CheckinAt < tUtc, ct);
        var checkinsByDayRaw = await _db.CheckinRecords.Where(c => c.CheckinAt >= fUtc && c.CheckinAt < tUtc)
            .GroupBy(c => UtcDate(c.CheckinAt)).Select(g => new { Day = g.Key, Count = g.Count() }).ToListAsync(ct);
        var checkinsByDay = BuildDayRange(f, t).Select(d => new DayCount(d, checkinsByDayRaw.FirstOrDefault(x => x.Day == d)?.Count ?? 0)).ToList();
        var topCheckpoints = await _db.CheckinRecords.Where(c => c.CheckinAt >= fUtc && c.CheckinAt < tUtc && c.CheckpointId != Guid.Empty)
            .GroupBy(c => c.CheckpointId).Select(g => new { CheckpointId = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count).Take(10)
            .Join(_db.Checkpoints, x => x.CheckpointId, c => c.Id, (x, c) => new CheckpointCount(c.Id, c.Name, x.Count)).ToListAsync(ct);

        // New users (không tính đã ẩn danh)
        var newUsersTotal = await _db.PassportAccounts.IgnoreQueryFilters()
            .CountAsync(a => a.AnonymizedAt == null && a.CreatedAt >= fUtc && a.CreatedAt < tUtc, ct);
        var newUsersByDayRaw = await _db.PassportAccounts.IgnoreQueryFilters()
            .Where(a => a.AnonymizedAt == null && a.CreatedAt >= fUtc && a.CreatedAt < tUtc)
            .GroupBy(a => UtcDate(a.CreatedAt)).Select(g => new { Day = g.Key, Count = g.Count() }).ToListAsync(ct);
        var newUsersByDay = BuildDayRange(f, t).Select(d => new DayCount(d, newUsersByDayRaw.FirstOrDefault(x => x.Day == d)?.Count ?? 0)).ToList();

        var resp = new OverviewResponse(f, t, new OverviewTokens(generated, claimed, claimRate),
            new OverviewRequests(requestsByType, requestStatus, medianHours),
            new OverviewCheckins(checkinTotal, checkinsByDay),
            new OverviewNewUsers(newUsersTotal, newUsersByDay),
            claimsByDay, claimsByDoll, requestStatus, topCheckpoints, newUsersByDay);
        return Ok(resp);
    }

    private static IEnumerable<DateOnly> BuildDayRange(DateOnly f, DateOnly t)
    {
        for (var d = f; d <= t; d = d.AddDays(1)) yield return d;
    }

    [HttpGet("export.csv")]
    public async Task<IActionResult> ExportCsv([FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] string? dataset, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dataset)) throw new AppException("VALIDATION_ERROR", 400, "dataset required.", new { field = "dataset" });
        var (fUtc, tUtc, f, t) = ResolveRange(from, to);
        var sb = new System.Text.StringBuilder();
        sb.Append('﻿');
        if (dataset.Equals("claims", StringComparison.OrdinalIgnoreCase))
        {
            sb.AppendLine("date,doll,token_last6");
            var rows = await _db.DollTokens
                .Where(tk => tk.ClaimedAt != null && tk.ClaimedAt >= fUtc && tk.ClaimedAt < tUtc && tk.RevokedAt == null)
                .Join(_db.Products, tk => tk.DollId, p => p.Id, (tk, p) => new { tk.ClaimedAt, tk.Token, p.Name })
                .ToListAsync(ct);
            foreach (var r in rows) sb.AppendLine($"{UtcDate(r.ClaimedAt!.Value):yyyy-MM-dd},{r.Name},{r.Token[^6..]}");
        }
        else if (dataset.Equals("requests", StringComparison.OrdinalIgnoreCase))
        {
            sb.AppendLine("code,type,status,createdAt,firstResponseAt");
            var rows = await _db.CustomerRequests.Where(r => r.CreatedAt >= fUtc && r.CreatedAt < tUtc).Select(r => new { r.Code, r.Type, r.Status, r.CreatedAt }).ToListAsync(ct);
            var firstResps = await _db.CustomerRequestEvents.Where(e => e.Kind == "status").GroupBy(e => e.RequestId)
                .Select(g => new { RequestId = g.Key, First = g.Min(x => x.CreatedAt) }).ToListAsync(ct);
            var firstLookup = firstResps.ToDictionary(x => x.RequestId, x => x.First);
            foreach (var r in rows)
                sb.AppendLine($"{r.Code},{r.Type},{r.Status},{r.CreatedAt:o},{firstLookup.GetValueOrDefault(r.Code == "" ? Guid.Empty : Guid.Empty):o}");
        }
        else if (dataset.Equals("checkins", StringComparison.OrdinalIgnoreCase))
        {
            sb.AppendLine("date,checkpoint,count");
            var rows = await _db.CheckinRecords.Where(c => c.CheckinAt >= fUtc && c.CheckinAt < tUtc)
                .GroupBy(c => new { c.CheckinAt, c.CheckpointId }).Select(g => new { g.Key.CheckinAt, g.Key.CheckpointId, Count = g.Count() }).ToListAsync(ct);
            var cpLookup = await _db.Checkpoints.ToDictionaryAsync(c => c.Id, c => c.Name, ct);
            foreach (var r in rows) sb.AppendLine($"{UtcDate(r.CheckinAt):yyyy-MM-dd},{cpLookup.GetValueOrDefault(r.CheckpointId)},{r.Count}");
        }
        else throw new AppException("VALIDATION_ERROR", 400, "Unknown dataset.", new { field = "dataset" });
        return File(System.Text.Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"report-{dataset}-{f:yyyyMMdd}-{t:yyyyMMdd}.csv");
    }
}