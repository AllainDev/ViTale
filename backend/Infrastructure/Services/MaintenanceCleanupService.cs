using Application.Interfaces.Repositories;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// Dọn dẹp dữ liệu cũ mỗi 24h: app_error_logs &gt; 30 ngày, refresh_tokens
/// đã hết hạn &gt; 7 ngày. V03 sẽ bổ sung: staff_sessions hết hạn &gt; 30 ngày.
/// </summary>
public sealed class MaintenanceCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<MaintenanceCleanupService> _logger;

    public MaintenanceCleanupService(IServiceScopeFactory scopes, ILogger<MaintenanceCleanupService> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); // đợi app khởi động xong
        using var timer = new PeriodicTimer(TimeSpan.FromHours(24));
        do
        {
            try { await RunOnceAsync(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Maintenance cleanup failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task RunOnceAsync(CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var refresh = scope.ServiceProvider.GetRequiredService<IRefreshTokenRepository>();
        var now = DateTime.UtcNow;

        var logs = await db.AppErrorLogs
            .Where(x => x.CreatedAt < now.AddDays(-30))
            .ExecuteDeleteAsync(ct);
        var tokens = await refresh.DeleteExpiredBeforeAsync(now.AddDays(-7), ct);
        // V03: staff_sessions hết hạn > 30 ngày
        var sessions = await db.StaffSessions
            .Where(s => s.ExpiresAt < now.AddDays(-30))
            .ExecuteDeleteAsync(ct);
        // V27 §3.3: claim_failures cũ > 1 ngày (rate-limit đếm trong 1h, không cần giữ quá 1 ngày)
        var claimFails = await db.ClaimFailures
            .Where(c => c.CreatedAt < now.AddDays(-1))
            .ExecuteDeleteAsync(ct);
        // V3-19: sự kiện thống kê > 90 ngày
        var events = await db.AnalyticsEvents
            .Where(e => e.CreatedAt < now.AddDays(-90))
            .ExecuteDeleteAsync(ct);

        _logger.LogInformation(
            "Maintenance cleanup: {Logs} error logs, {Tokens} refresh tokens, {Sessions} staff sessions, {ClaimFails} claim failures, {Events} analytics events removed",
            logs, tokens, sessions, claimFails, events);
    }
}