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
/// V4-06: traveler ẩn danh rỗng &gt; 30 ngày (<see cref="DeleteEmptyAnonymousTravelersSql"/>).
/// </summary>
public sealed class MaintenanceCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<MaintenanceCleanupService> _logger;

    /// <summary>
    /// V4-06: traveler ẩn danh, chưa liên kết tài khoản, tạo &gt; 30 ngày, KHÔNG có dữ liệu ở bảng nào tham chiếu nó.
    /// Danh sách bảng viết cố định (kiểm kê 15/10, Bước 0 V4-06) — thêm bảng mới chứa id traveler thì PHẢI thêm 1 dòng ở đây.
    /// Không tính (chủ dự án duyệt 15/10): analytics_events (thống kê, tự xoá sau 90 ngày) và
    /// app_error_logs.actor (chữ "traveler:&lt;id&gt;" trong nhật ký, tự xoá sau 30 ngày).
    /// </summary>
    internal const string DeleteEmptyAnonymousTravelersSql = """
        DELETE FROM travelers t
        WHERE t."IsAnonymous" AND t.linked_account_id IS NULL
          AND t.created_at < now() - interval '30 days'
          -- Có FK, ON DELETE CASCADE (xoá traveler là mất luôn dữ liệu)
          AND NOT EXISTS (SELECT 1 FROM chat_sessions x WHERE x.traveler_id = t.id)
          AND NOT EXISTS (SELECT 1 FROM refresh_tokens x WHERE x.traveler_id = t.id)
          AND NOT EXISTS (SELECT 1 FROM checkin_records x WHERE x.traveler_id = t.id)
          AND NOT EXISTS (SELECT 1 FROM chat_quota_usage x WHERE x.traveler_id = t.id)
          AND NOT EXISTS (SELECT 1 FROM premium_subscriptions x WHERE x.traveler_id = t.id)
          AND NOT EXISTS (SELECT 1 FROM chat_ip_accounts x WHERE x.traveler_id = t.id)
          -- Không có FK (id traveler lưu trần — xoá traveler sẽ để lại dữ liệu mồ côi)
          AND NOT EXISTS (SELECT 1 FROM customer_requests x WHERE x.traveler_id = t.id)
          AND NOT EXISTS (SELECT 1 FROM stamps x WHERE x.traveler_id = t.id)
          AND NOT EXISTS (SELECT 1 FROM chat_daily_usage x WHERE x.traveler_id = t.id)
          AND NOT EXISTS (SELECT 1 FROM traveler_vouchers x WHERE x.traveler_id = t.id)
          AND NOT EXISTS (SELECT 1 FROM doll_tokens x WHERE x.user_id = t.id)
          AND NOT EXISTS (SELECT 1 FROM doll_token_events x WHERE x.actor_traveler_id = t.id)
          AND NOT EXISTS (SELECT 1 FROM xp_transactions x WHERE x.user_id = t.id)
          AND NOT EXISTS (SELECT 1 FROM user_gamification_profiles x WHERE x.user_id = t.id)
          AND NOT EXISTS (SELECT 1 FROM user_stamps x WHERE x.user_id = t.id)
          AND NOT EXISTS (SELECT 1 FROM user_badges x WHERE x.user_id = t.id)
        """;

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
        var travelers = await db.Database.ExecuteSqlRawAsync(DeleteEmptyAnonymousTravelersSql, ct);

        _logger.LogInformation(
            "Maintenance cleanup: {Logs} error logs, {Tokens} refresh tokens, {Sessions} staff sessions, {ClaimFails} claim failures, {Events} analytics events, {Travelers} empty anonymous travelers removed",
            logs, tokens, sessions, claimFails, events, travelers);
    }
}