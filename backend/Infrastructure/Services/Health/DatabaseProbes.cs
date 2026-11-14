using System.Diagnostics;
using Domain.Constants;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Services.Health;

/// <summary>Neon: độ trễ SELECT 1, kết nối đang mở, dung lượng DB so với free, 5 bảng lớn nhất.</summary>
public sealed class NeonProbe(ApplicationDbContext db) : IHealthProbe
{
    public string Key => "neon";

    public async Task<HealthItem> ProbeAsync(CancellationToken ct)
    {
        const string title = "Cơ sở dữ liệu (Neon)";
        try
        {
            var sw = Stopwatch.StartNew();
            await db.Database.ExecuteSqlRawAsync("SELECT 1", ct);
            var latency = sw.ElapsedMilliseconds;
            var size = await db.Database.SqlQueryRaw<long>("SELECT pg_database_size(current_database()) AS \"Value\"").SingleAsync(ct);
            var conns = await db.Database.SqlQueryRaw<long>("SELECT count(*)::bigint AS \"Value\" FROM pg_stat_activity WHERE datname = current_database()").SingleAsync(ct);
            var top = await db.Database.SqlQueryRaw<TableSize>(
                "SELECT relname AS \"Name\", pg_total_relation_size(relid) AS \"Bytes\" FROM pg_stat_user_tables ORDER BY 2 DESC LIMIT 5").ToListAsync(ct);

            var limit = HealthLimits.Env("HEALTH_NEON_LIMIT_BYTES", HealthLimits.NeonFreeBytes);
            var pct = HealthLimits.Pct(size, limit);
            var status = HealthStatus.Worst(HealthStatus.Classify(pct, 70, 90), HealthStatus.Classify(latency, 300, 1500));
            return new HealthItem(Key, title, status, $"{Mb(size)} / {Mb(limit)} ({pct}%), SELECT 1 = {latency} ms, {conns} kết nối",
                new Dictionary<string, double> { ["sizeBytes"] = size, ["sizePct"] = pct, ["latencyMs"] = latency, ["connections"] = conns },
                Primary: pct, Lines: top.Select(t => $"{t.Name}: {Mb(t.Bytes)}").ToList());
        }
        catch (Exception ex)
        {
            return new HealthItem(Key, title, HealthStatus.Crit, $"Không kết nối được: {ex.GetType().Name}", new Dictionary<string, double>());
        }
    }

    public sealed record TableSize(string Name, long Bytes);
    internal static string Mb(double bytes) => $"{Math.Round(bytes / 1024 / 1024, 1)} MB";
}

/// <summary>MiniMax: token hôm nay so với ngân sách ngày + lỗi gọi model 24 h.</summary>
public sealed class MiniMaxProbe(ApplicationDbContext db, IConfiguration config) : IHealthProbe
{
    public string Key => "minimax";

    public async Task<HealthItem> ProbeAsync(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var tokens = await db.ChatDailyUsages.Where(u => u.TravelerId == ChatDailyUsage.GlobalTravelerId && u.Day == today)
            .Select(u => (int?)u.Tokens).FirstOrDefaultAsync(ct) ?? 0;
        var budget = config.GetValue<int?>("CHAT_GLOBAL_DAILY_TOKENS") ?? 4000000;
        var since = DateTime.UtcNow.AddHours(-24);
        var errors = await db.AppErrorLogs.CountAsync(l => l.CreatedAt >= since
            && (l.ErrorCode == "CHAT_PROVIDER_ERROR" || l.ErrorCode == "AI_SERVICE_UNAVAILABLE"), ct);
        var pct = HealthLimits.Pct(tokens, budget);
        var status = HealthStatus.Worst(HealthStatus.Classify(pct, 70, 90), HealthStatus.Classify(errors, 20, 100));
        return new HealthItem(Key, "Mô hình chat (MiniMax)", status,
            $"{tokens:N0} / {budget:N0} token hôm nay ({pct}%), {errors} lỗi gọi model 24 h",
            new Dictionary<string, double> { ["tokens"] = tokens, ["budget"] = budget, ["tokensPct"] = pct, ["errors24h"] = errors }, Primary: pct);
    }
}

/// <summary>Email: số thư gửi hôm nay (UTC) so với hạn mức Gmail, thư lỗi.</summary>
public sealed class EmailProbe(ApplicationDbContext db) : IHealthProbe
{
    public string Key => "email";

    public async Task<HealthItem> ProbeAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SMTP_HOST")))
            return HealthItem.Skip(Key, "Email (SMTP)", "Chưa cấu hình SMTP — thư chỉ được giả lập.");
        var day = DateOnly.FromDateTime(DateTime.UtcNow);
        var counts = await db.HealthCounters.Where(c => c.Day == day && (c.Key == "email_sent" || c.Key == "email_failed"))
            .ToDictionaryAsync(c => c.Key, c => c.Count, ct);
        var sent = counts.GetValueOrDefault("email_sent");
        var failed = counts.GetValueOrDefault("email_failed");
        var limit = HealthLimits.Env("HEALTH_EMAIL_DAILY_LIMIT", HealthLimits.GmailDailyLimit);
        // Ngưỡng bảng V3-21: > 300 vàng, > 450 đỏ (theo hạn 500) ⇒ 60% / 90% hạn mức; ≥ 3 thư lỗi trong ngày ⇒ đỏ.
        var status = HealthStatus.Worst(HealthStatus.Classify(sent, limit * 0.6, limit * 0.9), HealthStatus.Classify(failed, 1, 3));
        return new HealthItem(Key, "Email (SMTP)", status, $"{sent} / {limit:N0} thư hôm nay, {failed} thư lỗi",
            new Dictionary<string, double> { ["sent"] = sent, ["failed"] = failed, ["limit"] = limit }, Primary: sent);
    }
}

/// <summary>Bảo mật: giờ vừa qua so với trung bình mỗi giờ 7 ngày trước (×5 vàng, ×20 đỏ).</summary>
public sealed class SecurityProbe(ApplicationDbContext db) : IHealthProbe
{
    public string Key => "security";

    public async Task<HealthItem> ProbeAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var hourAgo = now.AddHours(-1);
        var weekAgo = now.AddDays(-7);

        async Task<(int Last, double Avg)> Audit(string action)
        {
            var last = await db.StaffAuditLogs.CountAsync(a => a.Action == action && a.CreatedAt >= hourAgo, ct);
            var week = await db.StaffAuditLogs.CountAsync(a => a.Action == action && a.CreatedAt >= weekAgo && a.CreatedAt < hourAgo, ct);
            return (last, week / (7 * 24.0));
        }
        var login = await Audit(StaffAuditActions.LoginFailed);
        var twoFa = await Audit(StaffAuditActions.LoginTwoFactorFailed);
        var injLast = await db.AppErrorLogs.CountAsync(l => l.ErrorCode == "PROMPT_INJECTION_SUSPECT" && l.CreatedAt >= hourAgo, ct);
        var injWeek = await db.AppErrorLogs.CountAsync(l => l.ErrorCode == "PROMPT_INJECTION_SUSPECT" && l.CreatedAt >= weekAgo && l.CreatedAt < hourAgo, ct);
        var today = DateOnly.FromDateTime(now);
        var limited = await db.HealthCounters.Where(c => c.Key == "rate_limited" && c.Day >= today.AddDays(-7)).ToListAsync(ct);
        var limitedToday = limited.Where(c => c.Day == today).Sum(c => c.Count);
        var limitedAvg = limited.Where(c => c.Day < today).Sum(c => c.Count) / 7.0;

        var rows = new[]
        {
            ("Đăng nhập admin sai / giờ", login.Last, login.Avg),
            ("2FA sai / giờ", twoFa.Last, twoFa.Avg),
            ("Nghi chèn lệnh chat / giờ", injLast, injWeek / (7 * 24.0)),
            ("Bị chặn 429 hôm nay", limitedToday, limitedAvg),
        };
        var status = HealthStatus.Worst(rows.Select(r => Spike(r.Item2, r.Item3)).ToArray());
        return new HealthItem(Key, "Bảo mật", status,
            $"{login.Last} đăng nhập sai, {twoFa.Last} 2FA sai, {injLast} nghi chèn lệnh trong 1 giờ; {limitedToday} lần 429 hôm nay",
            new Dictionary<string, double> { ["loginFailed1h"] = login.Last, ["twoFaFailed1h"] = twoFa.Last, ["injection1h"] = injLast, ["rateLimitedToday"] = limitedToday },
            Primary: login.Last + twoFa.Last,
            Lines: rows.Select(r => $"{r.Item1}: {r.Item2} (trung bình {Math.Round(r.Item3, 1)})").ToList());
    }

    /// <summary>Tăng vọt so với nền. ponytail: sàn 5 sự kiện để nền ≈ 0 không báo động giả; muốn chặt hơn thì hạ sàn.</summary>
    public static string Spike(double last, double avg)
    {
        if (last < 5) return HealthStatus.Ok;
        var baseLine = Math.Max(avg, 0.5);
        return HealthStatus.Classify(last / baseLine, 5, 20);
    }
}

/// <summary>Job nền: lần chạy gần nhất (trễ 2 chu kỳ ⇒ vàng; 2 lần lỗi liền ⇒ đỏ).</summary>
public sealed class JobsProbe(ApplicationDbContext db) : IHealthProbe
{
    public static readonly (string Job, TimeSpan Every, string Label)[] Jobs =
    [
        (HealthSnapshotService.SnapshotJob, TimeSpan.FromHours(12), "Đo sức khoẻ (12 giờ)"), // V4-10: workflow 12 giờ
        (HealthSnapshotService.CleanupJob, TimeSpan.FromHours(24), "Dọn dữ liệu cũ (24 giờ)"),
    ];

    public string Key => "jobs";

    public async Task<HealthItem> ProbeAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var statuses = new List<string>();
        var lines = new List<string>();
        foreach (var (job, every, label) in Jobs)
        {
            var last2 = await db.JobRuns.Where(r => r.Job == job).OrderByDescending(r => r.StartedAt).Take(2).ToListAsync(ct);
            if (last2.Count == 0) { statuses.Add(HealthStatus.Warn); lines.Add($"{label}: chưa chạy lần nào"); continue; }
            var age = now - last2[0].StartedAt;
            var s = last2.Count == 2 && !last2[0].Ok && !last2[1].Ok ? HealthStatus.Crit
                : !last2[0].Ok || age > every * 2 ? HealthStatus.Warn : HealthStatus.Ok;
            statuses.Add(s);
            lines.Add($"{label}: {(last2[0].Ok ? "OK" : "LỖI")} cách đây {Ago(age)}{(last2[0].Ok ? "" : " — " + last2[0].Detail)}");
        }
        var status = HealthStatus.Worst(statuses.ToArray());
        return new HealthItem(Key, "Job nền", status, status == HealthStatus.Ok ? "Các job chạy đúng lịch" : "Có job trễ hoặc lỗi",
            new Dictionary<string, double>(), Lines: lines);
    }

    private static string Ago(TimeSpan age) =>
        age.TotalMinutes >= 120 ? $"{Math.Round(age.TotalHours)} giờ" : $"{Math.Round(age.TotalMinutes)} phút";
}
