using Application.Interfaces.Repositories;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class GuestChatUsageRepository : IGuestChatUsageRepository
{
    private readonly ApplicationDbContext _db;
    public GuestChatUsageRepository(ApplicationDbContext db) { _db = db; }

    public async Task<DateTime?> TryIncrementAsync(string ipHash, int limit, DateTime utcNow, TimeSpan window, CancellationToken ct = default)
    {
        var expiredBefore = utcNow - window;
        // Một câu lệnh upsert (unique ip_hash) ⇒ nhiều request song song không vượt được limit.
        var rows = await _db.Database.SqlQuery<DateTime>($"""
            INSERT INTO guest_chat_usages (id, ip_hash, count, first_at, last_at)
            VALUES ({Guid.CreateVersion7()}, {ipHash}, 1, {utcNow}, {utcNow})
            ON CONFLICT (ip_hash) DO UPDATE SET
              count    = CASE WHEN guest_chat_usages.first_at <= {expiredBefore} THEN 1 ELSE guest_chat_usages.count + 1 END,
              first_at = CASE WHEN guest_chat_usages.first_at <= {expiredBefore} THEN {utcNow} ELSE guest_chat_usages.first_at END,
              last_at  = {utcNow}
            WHERE guest_chat_usages.first_at <= {expiredBefore} OR guest_chat_usages.count < {limit}
            RETURNING first_at AS "Value"
            """).ToListAsync(ct);
        return rows.Count == 0 ? null : DateTime.SpecifyKind(rows[0], DateTimeKind.Utc);
    }

    public async Task<(int Count, DateTime FirstAt)?> GetAsync(string ipHash, DateTime utcNow, TimeSpan window, CancellationToken ct = default)
    {
        var row = await _db.GuestChatUsages.AsNoTracking().FirstOrDefaultAsync(r => r.IpHash == ipHash, ct);
        if (row is null || row.FirstAt <= utcNow - window) return null;
        return (row.Count, DateTime.SpecifyKind(row.FirstAt, DateTimeKind.Utc));
    }

    public Task RefundAsync(string ipHash, CancellationToken ct = default) =>
        _db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE guest_chat_usages SET count = count - 1, last_at = now() WHERE ip_hash = {ipHash} AND count > 0", ct);
}
