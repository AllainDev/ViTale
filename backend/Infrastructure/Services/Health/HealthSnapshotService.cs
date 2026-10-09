using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.Health;

/// <summary>
/// V3-21: 1 lần đo — chạy các probe, lưu <c>health_snapshots</c> (giữ 7 ngày), ghi <c>job_runs</c>, gửi mail khi mục chuyển đỏ
/// (tối đa 1 mail / 30 phút / mục). Cloud Run tắt về 0 instance ⇒ job dọn dẹp 24 h cũng được kích từ đây.
/// </summary>
public sealed class HealthSnapshotService(
    ApplicationDbContext db, IEnumerable<IHealthProbe> probes, IEmailService email,
    IServiceScopeFactory scopes, ILoggerFactory loggers)
{
    public const string SnapshotJob = "health_snapshot";
    public const string CleanupJob = "maintenance_cleanup";
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly ILogger _log = loggers.CreateLogger<HealthSnapshotService>();

    public static List<HealthItem> ReadItems(string json) => JsonSerializer.Deserialize<List<HealthItem>>(json, Json) ?? [];

    public async Task<HealthSnapshot> RunAsync(CancellationToken ct)
    {
        var started = DateTime.UtcNow;
        await RunCleanupIfDueAsync(started, ct);

        var previous = await db.HealthSnapshots.AsNoTracking().OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync(ct);
        var prevItems = previous is null ? [] : ReadItems(previous.Items).ToDictionary(i => i.Key);

        // ponytail: chạy tuần tự (probe DB dùng chung DbContext); ~10 truy vấn ngoài ⇒ vài giây. Chậm thì tách probe ngoài chạy song song.
        var items = new List<HealthItem>();
        foreach (var p in probes)
        {
            if (previous is not null && p.Interval > TimeSpan.Zero && started - previous.CreatedAt < p.Interval
                && prevItems.TryGetValue(p.Key, out var cached) && cached.Status != HealthStatus.Skip)
            {
                items.Add(cached);
                continue;
            }
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(20));
            try { items.Add(await p.ProbeAsync(cts.Token)); }
            catch (Exception ex)
            {
                _log.LogWarning(ex, "Health probe {Key} failed", p.Key);
                items.Add(new HealthItem(p.Key, p.Key, HealthStatus.Warn, $"Không đo được: {ex.GetType().Name}: {Trim(ex.Message)}",
                    new Dictionary<string, double>()));
            }
        }

        var overall = HealthStatus.Overall(items);
        var snap = HealthSnapshot.Create(overall, JsonSerializer.Serialize(items, Json), DateTime.UtcNow);
        db.HealthSnapshots.Add(snap);
        db.JobRuns.Add(JobRun.Create(SnapshotJob, started, DateTime.UtcNow, true, $"overall={overall}"));
        await db.SaveChangesAsync(ct);
        await db.HealthSnapshots.Where(x => x.CreatedAt < started.AddDays(-7)).ExecuteDeleteAsync(ct);
        await db.JobRuns.Where(x => x.StartedAt < started.AddDays(-30)).ExecuteDeleteAsync(ct);

        await AlertAsync(items, started, ct);
        return snap;
    }

    private async Task RunCleanupIfDueAsync(DateTime now, CancellationToken ct)
    {
        var last = await db.JobRuns.Where(r => r.Job == CleanupJob).MaxAsync(r => (DateTime?)r.StartedAt, ct);
        if (last is { } l && now - l < TimeSpan.FromHours(23)) return;
        var started = DateTime.UtcNow;
        try
        {
            await new MaintenanceCleanupService(scopes, loggers.CreateLogger<MaintenanceCleanupService>()).RunOnceAsync(ct);
            db.JobRuns.Add(JobRun.Create(CleanupJob, started, DateTime.UtcNow, true, null));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogError(ex, "Maintenance cleanup failed");
            db.JobRuns.Add(JobRun.Create(CleanupJob, started, DateTime.UtcNow, false, Trim(ex.Message)));
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Mục đỏ mà 30 phút trước đó chưa đỏ ở lần đo nào ⇒ gửi 1 mail gộp.</summary>
    private async Task AlertAsync(List<HealthItem> items, DateTime now, CancellationToken ct)
    {
        var crit = items.Where(i => i.Status == HealthStatus.Crit).ToList();
        if (crit.Count == 0) return;
        var recent = await db.HealthSnapshots.AsNoTracking()
            .Where(x => x.CreatedAt >= now.AddMinutes(-30) && x.CreatedAt < now && x.Overall == HealthStatus.Crit)
            .Select(x => x.Items).ToListAsync(ct);
        var alreadyRed = recent.SelectMany(ReadItems).Where(i => i.Status == HealthStatus.Crit).Select(i => i.Key).ToHashSet();
        var fresh = crit.Where(i => !alreadyRed.Contains(i.Key)).ToList();
        if (fresh.Count == 0) return;
        try { await email.SendHealthAlertAsync(fresh.Select(i => $"{i.Title}: {i.Summary}").ToList(), ct); }
        catch (Exception ex) { _log.LogWarning(ex, "Health alert email failed"); }
    }

    private static string Trim(string s) => s.Length > 200 ? s[..200] : s;
}
