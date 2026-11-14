using Application.DTOs.Admin;
using Domain.Entities;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Services;

/// <summary>
/// Traffic dashboard: lưu lượng (page_view), chat (chat_ask / chat_limit), tài khoản mới, token — theo giờ/ngày VN.
/// Bộ lọc device / country / path chỉ áp cho số liệu từ page_view.
/// </summary>
// ponytail: gom trực tiếp trên analytics_events (index name+created_at); bảng tổng hợp theo giờ khi > vài triệu dòng/khoảng
public sealed class TrafficReportService(ApplicationDbContext db, IConfiguration config)
{
    private const int MaxRangeDays = 366;
    private const string Other = "other";
    private static readonly string[] DeviceKeys = ["mobile", "desktop", "tablet"];
    private static readonly string[] TierKeys = ["guest", "member", "premium", "unknown"];
    private static readonly string[] LimitKeys = ["guest", "member", "premium", "ip", "budget"];

    /// <summary>Một ô (chiều, bucket, khoá) do SQL gom. Bucket = đầu giờ/ngày VN (timestamp không múi giờ).</summary>
    public sealed record Row(string Dim, DateTime Bucket, string Key, int Count);

    private sealed record Filters(string Device, string Country, string Path);

    private static AppException Invalid(string field) => new("VALIDATION_ERROR", 400, "Invalid range.", new { field });

    /// <summary>Khoảng [from, to) giờ VN (Kind Unspecified) + bucket giờ hay ngày.</summary>
    private static (DateTime From, DateTime To, bool Hourly) ResolveRange(TrafficQuery q)
    {
        var vnNow = DateTime.UtcNow.AddHours(7);
        var today = DateOnly.FromDateTime(vnNow);
        if (q.From is not null || q.To is not null)
        {
            var f = q.From ?? today.AddDays(-29);
            var t = q.To ?? today;
            if (t < f || t.DayNumber - f.DayNumber > MaxRangeDays) throw Invalid("from/to");
            return (f.ToDateTime(TimeOnly.MinValue), t.AddDays(1).ToDateTime(TimeOnly.MinValue), f == t);
        }
        switch (q.Range?.Trim().ToLowerInvariant() ?? "24h")
        {
            case "24h":
                var hour = new DateTime(vnNow.Year, vnNow.Month, vnNow.Day, vnNow.Hour, 0, 0, DateTimeKind.Unspecified);
                return (hour.AddHours(-23), hour.AddHours(1), true);
            case "7d":
                return (today.AddDays(-6).ToDateTime(TimeOnly.MinValue), today.AddDays(1).ToDateTime(TimeOnly.MinValue), false);
            case "30d":
                return (today.AddDays(-29).ToDateTime(TimeOnly.MinValue), today.AddDays(1).ToDateTime(TimeOnly.MinValue), false);
            default:
                throw Invalid("range");
        }
    }

    private static DateTime Utc(DateTime vn) => DateTime.SpecifyKind(vn.AddHours(-7), DateTimeKind.Utc);

    private static string Clean(string? v) => v?.Trim() ?? string.Empty;

    public async Task<TrafficResponse> GetAsync(TrafficQuery q, CancellationToken ct)
    {
        var (from, to, hourly) = ResolveRange(q);
        var country = Clean(q.Country);
        var filters = new Filters(Clean(q.Device).ToLowerInvariant(),
            country.Equals("unknown", StringComparison.OrdinalIgnoreCase) ? "unknown" : country.ToUpperInvariant(), Clean(q.Path));
        var step = hourly ? TimeSpan.FromHours(1) : TimeSpan.FromDays(1);
        var buckets = new List<DateTime>();
        for (var b = from; b < to; b += step) buckets.Add(b);

        var rows = await SeriesRowsAsync(Utc(from), Utc(to), hourly ? "hour" : "day", filters, ct);
        var byDim = rows.ToLookup(r => r.Dim);

        TrafficSeries Build(string dim, IReadOnlyList<string> keys, Func<string, string>? map = null)
        {
            var cells = byDim[dim].GroupBy(r => (r.Bucket, Key: map?.Invoke(r.Key) ?? r.Key))
                .ToDictionary(g => g.Key, g => g.Sum(r => r.Count));
            var points = buckets.Select(b => new TrafficPoint(b,
                keys.ToDictionary(k => k, k => cells.GetValueOrDefault((b, k))))).ToList();
            return new TrafficSeries(keys, points);
        }

        List<TrafficKeyCount> Rank(string dim) => byDim[dim].GroupBy(r => r.Key)
            .Select(g => new TrafficKeyCount(g.Key, g.Sum(r => r.Count)))
            .OrderByDescending(k => k.Count).ThenBy(k => k.Key, StringComparer.Ordinal).ToList();

        // 4 khoá nhiều nhất trên cả khoảng (thứ tự cố định theo tổng giảm dần) + "other" gộp phần còn lại.
        TrafficSeries Top(string dim)
        {
            var ranked = Rank(dim);
            var keys = ranked.Where(k => k.Key != Other).Take(4).Select(k => k.Key).ToList();
            if (ranked.Count > keys.Count) keys.Add(Other);
            var top = keys.Where(k => k != Other).ToHashSet();
            return Build(dim, keys, k => top.Contains(k) ? k : Other);
        }

        var firstDay = DateOnly.FromDateTime(from);
        var lastDay = DateOnly.FromDateTime(to.AddTicks(-1));
        var global = ChatDailyUsage.GlobalTravelerId;
        var tokens = await db.ChatDailyUsages.Where(u => u.TravelerId == global && u.Day >= firstDay && u.Day <= lastDay)
            .ToDictionaryAsync(u => u.Day, u => (long)u.Tokens, ct);
        var tokensByDay = new List<TrafficTokenDay>();
        for (var d = firstDay; d <= lastDay; d = d.AddDays(1)) tokensByDay.Add(new TrafficTokenDay(d, tokens.GetValueOrDefault(d)));

        var length = to - from;
        var totals = await TotalsAsync(Utc(from), Utc(to), filters, ct);
        var previous = await TotalsAsync(Utc(from - length), Utc(from), filters, ct);

        string[] rankDims = ["pages", "countries", "screens", "browsers", "os"];
        var rankings = rankDims.ToDictionary(d => d, d => (IReadOnlyList<TrafficKeyCount>)Rank(d).Take(10).ToList());

        return new TrafficResponse(from, to, hourly ? "hour" : "day", totals, previous,
            Build("visitors", ["visitors"]), Build("views", ["views"]), Top("pages"), Build("newVsReturning", ["new", "returning"]),
            Build("devices", DeviceKeys), Top("os"), Top("browsers"), Top("countries"),
            Build("chatByTier", TierKeys), Build("chatters", ["chatters"]), Build("limitHits", LimitKeys), Build("newAccounts", ["accounts"]),
            tokensByDay, config.GetValue<long?>("CHAT_GLOBAL_DAILY_TOKENS") ?? 4000000, rankings);
    }

    /// <summary>
    /// Mọi chuỗi theo bucket trong 1 câu SQL. "new" = page_view đầu tiên mọi thời đại của visitor nằm trong bucket
    /// (không có page_view nào trước đầu bucket). Chạm hạn mức đếm số người khác nhau (traveler, không có thì từng dòng).
    /// </summary>
    private Task<List<Row>> SeriesRowsAsync(DateTime fromUtc, DateTime toUtc, string unit, Filters f, CancellationToken ct) =>
        db.Database.SqlQuery<Row>($"""
            WITH pv AS (
                SELECT date_trunc({unit}, created_at AT TIME ZONE 'Asia/Ho_Chi_Minh') AS b, visitor_id, country, props
                FROM analytics_events
                WHERE name = 'page_view' AND created_at >= {fromUtc} AND created_at < {toUtc}
                  AND ({f.Device} = '' OR props->>'device' = {f.Device})
                  AND ({f.Country} = '' OR COALESCE(country, 'unknown') = {f.Country})
                  AND ({f.Path} = '' OR props->>'path' = {f.Path})
            ), chat AS (
                SELECT date_trunc({unit}, created_at AT TIME ZONE 'Asia/Ho_Chi_Minh') AS b, id, name, traveler_id, props
                FROM analytics_events
                WHERE name IN ('chat_ask', 'chat_limit') AND created_at >= {fromUtc} AND created_at < {toUtc}
            ), nv AS (
                SELECT DISTINCT b, visitor_id FROM pv WHERE visitor_id IS NOT NULL
            )
            SELECT 'views' AS "Dim", b AS "Bucket", 'views' AS "Key", count(*)::int AS "Count" FROM pv GROUP BY b
            UNION ALL SELECT 'visitors', b, 'visitors', count(DISTINCT visitor_id)::int FROM pv GROUP BY b
            UNION ALL SELECT 'pages', b, COALESCE(props->>'path', 'unknown'), count(*)::int FROM pv GROUP BY 2, 3
            UNION ALL SELECT 'devices', b, COALESCE(props->>'device', 'unknown'), count(*)::int FROM pv GROUP BY 2, 3
            UNION ALL SELECT 'os', b, COALESCE(props->>'os', 'unknown'), count(*)::int FROM pv GROUP BY 2, 3
            UNION ALL SELECT 'browsers', b, COALESCE(props->>'browser', 'unknown'), count(*)::int FROM pv GROUP BY 2, 3
            UNION ALL SELECT 'screens', b, COALESCE(props->>'screen', 'unknown'), count(*)::int FROM pv GROUP BY 2, 3
            UNION ALL SELECT 'countries', b, COALESCE(country, 'unknown'), count(*)::int FROM pv GROUP BY 2, 3
            UNION ALL SELECT 'newVsReturning', b,
                CASE WHEN EXISTS (SELECT 1 FROM analytics_events e WHERE e.name = 'page_view' AND e.visitor_id = nv.visitor_id
                                  AND e.created_at < (nv.b AT TIME ZONE 'Asia/Ho_Chi_Minh')) THEN 'returning' ELSE 'new' END,
                count(*)::int FROM nv GROUP BY 2, 3
            UNION ALL SELECT 'chatByTier', b, COALESCE(props->>'tier', 'unknown'), count(*)::int FROM chat WHERE name = 'chat_ask' GROUP BY 2, 3
            UNION ALL SELECT 'chatters', b, 'chatters', count(DISTINCT traveler_id)::int FROM chat WHERE name = 'chat_ask' GROUP BY 2
            UNION ALL SELECT 'limitHits', b,
                CASE props->>'code' WHEN 'CHAT_IP_LIMIT_REACHED' THEN 'ip' WHEN 'CHAT_BUDGET_EXHAUSTED' THEN 'budget'
                     ELSE COALESCE(props->>'tier', 'unknown') END,
                count(DISTINCT COALESCE(traveler_id::text, id::text))::int FROM chat WHERE name = 'chat_limit' GROUP BY 2, 3
            UNION ALL SELECT 'newAccounts', date_trunc({unit}, created_at AT TIME ZONE 'Asia/Ho_Chi_Minh'), 'accounts', count(*)::int
                FROM passport_accounts WHERE anonymized_at IS NULL AND created_at >= {fromUtc} AND created_at < {toUtc} GROUP BY 2
            """).ToListAsync(ct);

    /// <summary>Tổng cả khoảng (visitor / chatter đếm distinct trên cả khoảng, không cộng các bucket).</summary>
    private async Task<TrafficTotals> TotalsAsync(DateTime fromUtc, DateTime toUtc, Filters f, CancellationToken ct) =>
        (await db.Database.SqlQuery<TrafficTotals>($"""
            WITH pv AS (
                SELECT visitor_id FROM analytics_events
                WHERE name = 'page_view' AND created_at >= {fromUtc} AND created_at < {toUtc}
                  AND ({f.Device} = '' OR props->>'device' = {f.Device})
                  AND ({f.Country} = '' OR COALESCE(country, 'unknown') = {f.Country})
                  AND ({f.Path} = '' OR props->>'path' = {f.Path})
            ), ask AS (
                SELECT traveler_id FROM analytics_events
                WHERE name = 'chat_ask' AND created_at >= {fromUtc} AND created_at < {toUtc}
            )
            SELECT (SELECT count(DISTINCT visitor_id) FROM pv)::int AS "Visitors",
                   (SELECT count(*) FROM pv)::int AS "PageViews",
                   (SELECT count(*) FROM ask)::int AS "ChatQuestions",
                   (SELECT count(DISTINCT traveler_id) FROM ask)::int AS "Chatters",
                   (SELECT count(*) FROM passport_accounts
                    WHERE anonymized_at IS NULL AND created_at >= {fromUtc} AND created_at < {toUtc})::int AS "NewAccounts"
            """).ToListAsync(ct)).Single();
}
