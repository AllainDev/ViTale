using System.Globalization;
using Infrastructure.Persistence;
using Application.DTOs.Admin;
using Application.Interfaces.Persistence;
using Domain.Entities;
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

    /// <summary>Insights chỉ đọc sự kiện phễu; page_view / chat_ask / chat_limit không tính.</summary>
    private static readonly string[] FunnelNames =
        ["guide_open", "demo_question", "login", "unlock", "chat_message", "destination_open", "checkin_attempt"];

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

        // V4-20: doanh thu tháng này (giờ VN) — chỉ đơn `paid` (đơn đã hoàn / bị rút lại không tính).
        var vnNow = DateTime.UtcNow.AddHours(7);
        var monthStartUtc = DateTime.SpecifyKind(new DateTime(vnNow.Year, vnNow.Month, 1).AddHours(-7), DateTimeKind.Utc);
        var paidMonth = _db.PaymentOrders.Where(o => o.Status == PaymentOrder.Statuses.Paid && o.PaidAt >= monthStartUtc);
        var usdCents = await paidMonth.Where(o => o.Currency == "USD").SumAsync(o => (long)(o.PaidAmountMinor ?? 0), ct);
        var vnd = await paidMonth.Where(o => o.Currency == "VND").SumAsync(o => (long)(o.PaidAmountMinor ?? 0), ct);

        return Ok(new OverviewResponse(f, t, new OverviewTokens(generated, claimed, claimRate),
            new OverviewRequests(requestsByType, requestStatus, medianHours),
            new OverviewCheckins(checkinTimes.Count, checkinsByDay),
            new OverviewNewUsers(userTimes.Count, newUsersByDay),
            claimsByDay, claimsByDoll, requestStatus, topCheckpoints, newUsersByDay, usdCents, vnd));
    }

    private static double? Median(List<double> xs)
    {
        if (xs.Count == 0) return null;
        xs.Sort();
        var mid = xs.Count / 2;
        return Math.Round(xs.Count % 2 == 1 ? xs[mid] : (xs[mid - 1] + xs[mid]) / 2, 1);
    }

    /// <summary>
    /// V3-19: thống kê có tác dụng — mỗi khối trả lời 1 câu hỏi kinh doanh (lô QR, phễu, phiếu quá hạn,
    /// check-in bị từ chối, khách, chi phí chat). Range giờ VN như <see cref="Overview"/>.
    /// </summary>
    // ponytail: sự kiện / dòng chat của khoảng ngày kéo về RAM rồi gom — ổn tới vài trăm nghìn dòng; lớn hơn thì gom bằng SQL.
    [HttpGet("insights")]
    public async Task<IActionResult> Insights([FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromServices] IConfiguration config, CancellationToken ct)
    {
        var (fUtc, tUtc, f, t) = ResolveRange(from, to);
        var now = DateTime.UtcNow;

        // ── Bán hàng: kích hoạt theo ngày / búp bê; tỉ lệ kích hoạt theo lô (toàn thời gian) ──
        var claimed = await _db.DollTokens
            .Where(tk => tk.ClaimedAt != null && tk.ClaimedAt >= fUtc && tk.ClaimedAt < tUtc && tk.RevokedAt == null)
            .Select(tk => new { At = tk.ClaimedAt!.Value, tk.DollId }).ToListAsync(ct);
        var dollNames = await _db.Products.ToDictionaryAsync(p => p.Id, p => p.Name, ct);
        var claimsByDoll = claimed.GroupBy(x => x.DollId)
            .Select(g => new DollClaim(g.Key, dollNames.GetValueOrDefault(g.Key, "?"), g.Count()))
            .OrderByDescending(x => x.Count).Take(10).ToList();

        var batches = await _db.DollTokenBatches.Where(b => b.ArchivedAt == null)
            .Select(b => new { b.Id, b.Label, b.DollId, b.CreatedAt }).ToListAsync(ct);
        var batchTokens = await _db.DollTokens.Where(tk => tk.BatchId != null && tk.RevokedAt == null)
            .Select(tk => new { BatchId = tk.BatchId!.Value, tk.ClaimedAt }).ToListAsync(ct);
        var byBatch = batchTokens.ToLookup(x => x.BatchId);
        var batchRows = batches.Select(b =>
        {
            var rows = byBatch[b.Id].ToList();
            var claimedAt = rows.Where(r => r.ClaimedAt != null).Select(r => (r.ClaimedAt!.Value - b.CreatedAt).TotalDays).ToList();
            return new
            {
                b.Id, b.Label, Doll = dollNames.GetValueOrDefault(b.DollId, "?"), b.CreatedAt,
                Issued = rows.Count, Claimed = claimedAt.Count,
                Rate = rows.Count > 0 ? Math.Round((double)claimedAt.Count / rows.Count, 3) : 0d,
                MedianDaysToClaim = Median(claimedAt),
            };
        }).OrderBy(b => b.Rate).ThenBy(b => b.CreatedAt).ToList();

        // ── Sự kiện (phễu, khách, check-in bị từ chối) ──
        var events = await _db.AnalyticsEvents.Where(e => FunnelNames.Contains(e.Name) && e.CreatedAt >= fUtc && e.CreatedAt < tUtc)
            .Select(e => new { e.Name, e.SessionId, e.Lang, e.Country, e.Props }).ToListAsync(ct);
        var parsed = events.Select(e => new
        {
            e.Name, e.SessionId, e.Lang, e.Country,
            Props = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(e.Props) ?? new(),
        }).ToList();
        int Sessions(string name) => parsed.Where(e => e.Name == name).Select(e => e.SessionId).Distinct().Count();
        var funnel = new[]
        {
            new { Step = "guide_open", Sessions = Sessions("guide_open") },
            new { Step = "demo_question", Sessions = Sessions("demo_question") },
            new { Step = "login", Sessions = Sessions("login") },
            new { Step = "unlock", Sessions = Sessions("unlock") },
            new { Step = "chat_3", Sessions = parsed.Where(e => e.Name == "chat_message").GroupBy(e => e.SessionId).Count(g => g.Count() >= 3) },
        };

        var bySession = parsed.GroupBy(e => e.SessionId).Select(g => g.First()).ToList();
        List<object> Split(Func<dynamic, string?> key, int take) => bySession
            .GroupBy(e => (string?)key(e) ?? "?").Select(g => (object)new { Key = g.Key, Count = g.Count() })
            .OrderByDescending(x => ((dynamic)x).Count).Take(take).ToList();
        var audience = new
        {
            Sessions = bySession.Count,
            Lang = Split(e => e.Lang, 5),
            Country = Split(e => e.Country, 10),
            Device = Split(e => ((Dictionary<string, string>)e.Props).GetValueOrDefault("device"), 5),
        };

        var attempts = parsed.Where(e => e.Name == "checkin_attempt").ToList();
        var rejected = attempts.Where(e => e.Props.GetValueOrDefault("result") != "ok").ToList();
        var reasons = rejected.GroupBy(e => e.Props.GetValueOrDefault("reason") ?? "UNKNOWN")
            .Select(g => new { Reason = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count).ToList();

        // ── Du lịch: check-in thành công theo tỉnh / điểm ──
        var checkins = await _db.CheckinRecords.Where(c => c.CheckinAt >= fUtc && c.CheckinAt < tUtc)
            .Join(_db.Checkpoints, c => c.CheckpointId, cp => cp.Id, (c, cp) => new { cp.Id, cp.Name, cp.RegionId })
            .ToListAsync(ct);
        var regions = await _db.Regions.ToDictionaryAsync(r => r.Id, r => r.Name, ct);
        var byProvince = checkins.GroupBy(c => c.RegionId is Guid rid ? regions.GetValueOrDefault(rid, "?") : "?")
            .Select(g => new { Province = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count).Take(15).ToList();
        var topCheckpoints = checkins.GroupBy(c => (c.Id, c.Name))
            .Select(g => new CheckpointCount(g.Key.Id, g.Key.Name, g.Count())).OrderByDescending(x => x.Count).Take(10).ToList();

        // ── Phiếu: theo loại/trạng thái, phản hồi đầu, phiếu quá 24 h chưa ai nhận ──
        var reqs = await _db.CustomerRequests.Where(r => r.CreatedAt >= fUtc && r.CreatedAt < tUtc)
            .Select(r => new { r.Id, r.Type, r.Status, r.CreatedAt }).ToListAsync(ct);
        var reqIds = reqs.Select(r => r.Id).ToList();
        var firstStatus = await _db.CustomerRequestEvents.Where(e => e.Kind == "status" && reqIds.Contains(e.RequestId))
            .GroupBy(e => e.RequestId).Select(g => new { g.Key, First = g.Min(x => x.CreatedAt) })
            .ToDictionaryAsync(x => x.Key, x => x.First, ct);
        var waits = reqs.Select(r => ((firstStatus.TryGetValue(r.Id, out var fr) ? fr : now) - r.CreatedAt).TotalHours).ToList();
        var answered = reqs.Where(r => firstStatus.ContainsKey(r.Id)).Select(r => (firstStatus[r.Id] - r.CreatedAt).TotalHours).ToList();
        var dayAgo = now.AddHours(-24);
        var overdue = await _db.CustomerRequests
            .Where(r => r.Status == RequestStatus.New && r.CreatedAt < dayAgo
                && !_db.CustomerRequestEvents.Any(e => e.RequestId == r.Id && e.Kind == "status"))
            .OrderBy(r => r.CreatedAt).Take(20)
            .Select(r => new { r.Id, r.Code, Type = r.Type.ToString(), r.CreatedAt }).ToListAsync(ct);
        var requests = new
        {
            ByType = reqs.GroupBy(r => r.Type).Select(g => new TypeCount(g.Key.ToString(), g.Count())).ToList(),
            ByStatus = reqs.GroupBy(r => r.Status).Select(g => new StatusCount(g.Key.ToString(), g.Count())).ToList(),
            MedianFirstResponseHours = Median(answered),
            Over24hRate = waits.Count > 0 ? Math.Round((double)waits.Count(h => h > 24) / waits.Count, 3) : 0d,
            Overdue = overdue.Select(r => new { r.Id, r.Code, r.Type, r.CreatedAt, HoursWaiting = Math.Round((now - r.CreatedAt).TotalHours, 1) }),
        };

        // ── Chi phí chat: câu/ngày theo mode (sự kiện chat_message — chat_daily_usage chỉ còn dòng tổng), token tổng vs ngân sách ──
        var chatEvents = await _db.AnalyticsEvents.Where(e => e.Name == "chat_message" && e.CreatedAt >= fUtc && e.CreatedAt < tUtc)
            .Select(e => new { e.CreatedAt, e.Props }).ToListAsync(ct);
        var chatRows = chatEvents.Select(e => new { Day = VnDate(e.CreatedAt), Premium = e.Props.Contains("\"premium\"") }).ToList();
        var global = Domain.Entities.ChatDailyUsage.GlobalTravelerId;
        var tokensByDay = await _db.ChatDailyUsages.Where(u => u.TravelerId == global && u.Day >= f && u.Day <= t)
            .ToDictionaryAsync(u => u.Day, u => u.Tokens, ct);
        var budget = config.GetValue<int?>("CHAT_GLOBAL_DAILY_TOKENS") ?? 4000000;
        var chatByDay = new List<object>();
        for (var d = f; d <= t; d = d.AddDays(1))
        {
            var day = d;
            chatByDay.Add(new
            {
                Date = d,
                Member = chatRows.Count(r => r.Day == day && !r.Premium),
                Premium = chatRows.Count(r => r.Day == day && r.Premium),
                Tokens = tokensByDay.GetValueOrDefault(d),
            });
        }
        var injections = await _db.AppErrorLogs
            .CountAsync(l => l.ErrorCode == "PROMPT_INJECTION_SUSPECT" && l.CreatedAt >= fUtc && l.CreatedAt < tUtc, ct);

        return Ok(new
        {
            From = f, To = t,
            Sales = new { Claimed = claimed.Count, ClaimsByDay = ByDay(claimed.Select(x => x.At), f, t), ClaimsByDoll = claimsByDoll, Batches = batchRows },
            Funnel = funnel,
            Requests = requests,
            Checkins = new { Total = checkins.Count, ByProvince = byProvince, TopCheckpoints = topCheckpoints, Attempts = attempts.Count, Rejected = rejected.Count, Reasons = reasons },
            Audience = audience,
            Chat = new { ByDay = chatByDay, DailyTokenBudget = budget, InjectionFlags = injections },
        });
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
