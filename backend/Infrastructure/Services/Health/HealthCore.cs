using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Services.Health;

/// <summary>V3-21: kết quả đo 1 nguồn. <see cref="Primary"/> là số chính để vẽ sparkline 24 h.</summary>
public sealed record HealthItem(
    string Key, string Title, string Status, string Summary,
    IReadOnlyDictionary<string, double> Metrics, double? Primary = null, string? Note = null,
    IReadOnlyList<string>? Lines = null)
{
    public static HealthItem Skip(string key, string title, string why) =>
        new(key, title, HealthStatus.Skip, why, new Dictionary<string, double>());
}

public static class HealthStatus
{
    public const string Ok = "ok", Warn = "warn", Crit = "crit", Skip = "skip";

    private static int Rank(string s) => s switch { Crit => 3, Warn => 2, Ok => 1, _ => 0 };

    /// <summary>Phân loại theo ngưỡng (giá trị ≥ ngưỡng ⇒ mức đó). null ⇒ ok.</summary>
    public static string Classify(double? value, double warn, double crit) =>
        value is not { } v ? Ok : v >= crit ? Crit : v >= warn ? Warn : Ok;

    public static string Worst(params string[] statuses) => statuses.Length == 0 ? Ok : statuses.MaxBy(Rank)!;

    public static string Overall(IEnumerable<HealthItem> items) =>
        Worst(items.Select(i => i.Status == Skip ? Ok : i.Status).ToArray());

    public static int SortRank(string s) => -Rank(s);
}

/// <summary>Một nguồn đo. Mỗi nguồn 1 class nhỏ; <see cref="Interval"/> &gt; 10 phút ⇒ job dùng lại kết quả lần trước.</summary>
public interface IHealthProbe
{
    string Key { get; }
    TimeSpan Interval => TimeSpan.Zero;
    Task<HealthItem> ProbeAsync(CancellationToken ct);
}

/// <summary>
/// Giới hạn free / ngưỡng — tra trang chính thức ngày 2026-10-09. Đổi gói ⇒ sửa ở đây hoặc đặt biến môi trường cùng tên.
/// </summary>
public static class HealthLimits
{
    // https://cloud.google.com/run/pricing — CPU chỉ cấp khi có request, Tier 1: 2 triệu request, 180.000 vCPU-s, 360.000 GiB-s / tháng.
    public const double CloudRunFreeRequests = 2_000_000;
    public const double CloudRunFreeVcpuSeconds = 180_000;
    public const double CloudRunFreeGibSeconds = 360_000;
    // https://neon.com/docs/introduction/plans — Free: 1 GB / project (tăng từ 0,5 GB, 2026).
    public const double NeonFreeBytes = 1024d * 1024 * 1024;
    // https://developers.cloudflare.com/r2/pricing/ — Free: 10 GB-tháng lưu trữ.
    public const double R2FreeBytes = 10d * 1024 * 1024 * 1024;
    // https://developers.cloudflare.com/pages/functions/pricing/ — Pages Functions tính chung hạn mức Workers Free 100.000 request/ngày (reset 00:00 UTC).
    public const double CloudflareFreeRequestsPerDay = 100_000;
    // https://support.google.com/a/answer/166852 — Gmail thường ~500 thư/ngày.
    public const double GmailDailyLimit = 500;

    public static double Env(string name, double fallback) =>
        double.TryParse(Environment.GetEnvironmentVariable(name), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var v) && v > 0 ? v : fallback;

    public static double Pct(double used, double limit) => limit <= 0 ? 0 : Math.Round(used / limit * 100, 1);
}

/// <summary>V3-21: tăng bộ đếm theo ngày bằng upsert nguyên tử. Không bao giờ ném (đếm hỏng không được làm hỏng request).</summary>
public interface IHealthCounter
{
    Task IncrementAsync(string key, CancellationToken ct = default);
}

public sealed class HealthCounterService(IServiceScopeFactory scopes) : IHealthCounter
{
    public async Task IncrementAsync(string key, CancellationToken ct = default)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var day = DateOnly.FromDateTime(DateTime.UtcNow);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO health_counters (day, key, count) VALUES ({day}, {key}, 1) ON CONFLICT (day, key) DO UPDATE SET count = health_counters.count + 1", ct);
        }
        catch { /* bỏ qua */ }
    }
}
