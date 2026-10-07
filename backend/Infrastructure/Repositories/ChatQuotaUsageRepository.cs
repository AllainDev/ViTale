using Application.Interfaces.Repositories;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ChatQuotaUsageRepository : IChatQuotaUsageRepository
{
    private readonly ApplicationDbContext _db;

    public ChatQuotaUsageRepository(ApplicationDbContext db) => _db = db;

    public Task<ChatQuotaUsage?> GetAsync(Guid travelerId, CancellationToken ct) =>
        _db.ChatQuotaUsages.AsNoTracking().FirstOrDefaultAsync(u => u.TravelerId == travelerId, ct);

    public async Task<DateTime?> TryReserveAsync(Guid travelerId, int reserveTokens, int limitTokens,
        DateTime utcNow, TimeSpan window, CancellationToken ct)
    {
        var expiredBefore = utcNow - window;
        // ponytail: kiểm "tokens_used < limit" trước khi cộng ⇒ câu cuối có thể vượt hạn mức tối đa 1 lượt
        // (≤ max_tokens + 500 ký tự đầu vào). Đổi sang "tokens_used + reserve <= limit" nếu cần chặn cứng.
        var rows = await _db.Database.SqlQuery<DateTime>($"""
            INSERT INTO chat_quota_usage (traveler_id, daily_count, tokens_used, window_started_at, updated_at)
            VALUES ({travelerId}, 1, {reserveTokens}, {utcNow}, {utcNow})
            ON CONFLICT (traveler_id) DO UPDATE SET
              daily_count = CASE WHEN chat_quota_usage.window_started_at IS NULL OR chat_quota_usage.window_started_at <= {expiredBefore}
                                 THEN 1 ELSE chat_quota_usage.daily_count + 1 END,
              tokens_used = CASE WHEN chat_quota_usage.window_started_at IS NULL OR chat_quota_usage.window_started_at <= {expiredBefore}
                                 THEN {reserveTokens} ELSE chat_quota_usage.tokens_used + {reserveTokens} END,
              window_started_at = CASE WHEN chat_quota_usage.window_started_at IS NULL OR chat_quota_usage.window_started_at <= {expiredBefore}
                                 THEN {utcNow} ELSE chat_quota_usage.window_started_at END,
              updated_at = {utcNow}
            WHERE chat_quota_usage.window_started_at IS NULL
               OR chat_quota_usage.window_started_at <= {expiredBefore}
               OR chat_quota_usage.tokens_used < {limitTokens}
            RETURNING window_started_at AS "Value"
            """).ToListAsync(ct);
        return rows.Count == 0 ? null : DateTime.SpecifyKind(rows[0], DateTimeKind.Utc);
    }

    public Task AdjustAsync(Guid travelerId, int tokenDelta, int questionDelta, CancellationToken ct) =>
        _db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE chat_quota_usage
            SET tokens_used = GREATEST(0, tokens_used + {tokenDelta}),
                daily_count = GREATEST(0, daily_count + {questionDelta}),
                updated_at = now()
            WHERE traveler_id = {travelerId}
            """, ct);

    public async Task<bool> TryTouchIpAsync(string ipHash, Guid travelerId, int maxAccounts,
        DateTime utcNow, TimeSpan window, CancellationToken ct)
    {
        var since = utcNow - window;
        // ponytail: đếm rồi upsert là 2 câu lệnh — 2 tài khoản mới cùng IP đúng cùng lúc có thể lọt thêm 1.
        // Chấp nhận được (mục tiêu là chặn farm tài khoản, không phải chính xác tuyệt đối).
        var others = await _db.ChatIpAccounts.AsNoTracking()
            .CountAsync(x => x.IpHash == ipHash && x.TravelerId != travelerId && x.LastSeenAt > since, ct);
        var known = await _db.ChatIpAccounts.AsNoTracking()
            .AnyAsync(x => x.IpHash == ipHash && x.TravelerId == travelerId && x.LastSeenAt > since, ct);
        if (!known && others >= maxAccounts) return false;

        await _db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO chat_ip_accounts (ip_hash, traveler_id, last_seen_at) VALUES ({ipHash}, {travelerId}, {utcNow})
            ON CONFLICT (ip_hash, traveler_id) DO UPDATE SET last_seen_at = EXCLUDED.last_seen_at;
            DELETE FROM chat_ip_accounts WHERE last_seen_at < {since};
            """, ct);
        return true;
    }
}
