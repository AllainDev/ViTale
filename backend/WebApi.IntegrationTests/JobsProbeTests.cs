using Domain.Entities;
using FluentAssertions;
using Infrastructure.Services;
using Infrastructure.Services.Health;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace WebApi.IntegrationTests;

/// <summary>V4-10: ô "Job nền" theo lịch đo 12 giờ (trễ khi &gt; 24 giờ); dọn dữ liệu chỉ chạy qua snapshot.</summary>
[Collection("api")]
public class JobsProbeTests
{
    private readonly ViTaleApiFactory _factory;
    public JobsProbeTests(ViTaleApiFactory factory) => _factory = factory;

    private static JobRun Run(string job, double hoursAgo, bool ok = true)
    {
        var at = DateTime.UtcNow.AddHours(-hoursAgo);
        return JobRun.Create(job, at, at.AddSeconds(1), ok, ok ? null : "boom");
    }

    /// <summary>Xoá job_runs của 2 job rồi chèn <paramref name="runs"/> ⇒ chạy probe.</summary>
    private Task<HealthItem> ProbeWithAsync(params JobRun[] runs) => _factory.WithDbAsync(async db =>
    {
        await db.JobRuns.Where(r => r.Job == HealthSnapshotService.SnapshotJob || r.Job == HealthSnapshotService.CleanupJob)
            .ExecuteDeleteAsync();
        db.JobRuns.AddRange(runs);
        await db.SaveChangesAsync();
        return await new JobsProbe(db).ProbeAsync(default);
    });

    [Fact]
    public async Task SnapshotEleven_HoursAgo_CleanupTwenty_IsOk_WithHourLabel()
    {
        var item = await ProbeWithAsync(Run(HealthSnapshotService.SnapshotJob, 11), Run(HealthSnapshotService.CleanupJob, 20));

        item.Status.Should().Be(HealthStatus.Ok);
        item.Lines.Should().Contain("Đo sức khoẻ (12 giờ): OK cách đây 11 giờ");
    }

    [Fact]
    public async Task SnapshotTwentyFive_HoursAgo_IsWarn()
    {
        var item = await ProbeWithAsync(Run(HealthSnapshotService.SnapshotJob, 25), Run(HealthSnapshotService.CleanupJob, 20));

        item.Status.Should().Be(HealthStatus.Warn);
    }

    [Fact]
    public async Task TwoFailedSnapshots_IsCrit()
    {
        var item = await ProbeWithAsync(
            Run(HealthSnapshotService.SnapshotJob, 1, ok: false), Run(HealthSnapshotService.SnapshotJob, 2, ok: false),
            Run(HealthSnapshotService.CleanupJob, 20));

        item.Status.Should().Be(HealthStatus.Crit);
    }

    [Fact]
    public void Cleanup_IsNotAHostedService()
    {
        _ = _factory.CreateClient();
        _factory.Services.GetServices<IHostedService>().Select(s => s.GetType()).Should().NotContain(typeof(MaintenanceCleanupService));
        typeof(MaintenanceCleanupService).IsAssignableTo(typeof(BackgroundService)).Should().BeFalse();
    }
}
