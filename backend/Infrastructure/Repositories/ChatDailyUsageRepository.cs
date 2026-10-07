using Application.Interfaces.Repositories;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ChatDailyUsageRepository : IChatDailyUsageRepository
{
    private readonly ApplicationDbContext _db;
    public ChatDailyUsageRepository(ApplicationDbContext db) { _db = db; }

    public async Task<(int Questions, int Tokens)> GetAsync(Guid travelerId, DateOnly day, CancellationToken ct = default)
    {
        var row = await _db.ChatDailyUsages.AsNoTracking()
            .Where(r => r.TravelerId == travelerId && r.Day == day)
            .Select(r => new { r.Questions, r.Tokens })
            .FirstOrDefaultAsync(ct);
        return row is null ? (0, 0) : (row.Questions, row.Tokens);
    }

    public async Task<int?> TryConsumeQuestionAsync(Guid travelerId, DateOnly day, int limit, CancellationToken ct = default)
    {
        if (limit <= 0) return null;
        // Một câu lệnh: tạo hàng (1 câu) hoặc +1 khi còn dưới hạn mức; hết ⇒ không trả hàng nào.
        var rows = await _db.Database.SqlQuery<int>($"""
            INSERT INTO chat_daily_usage (traveler_id, day, questions, tokens)
            VALUES ({travelerId}, {day}, 1, 0)
            ON CONFLICT (traveler_id, day) DO UPDATE SET questions = chat_daily_usage.questions + 1
            WHERE chat_daily_usage.questions < {limit}
            RETURNING questions AS "Value"
            """).ToListAsync(ct);
        return rows.Count == 0 ? null : rows[0];
    }

    public Task RefundQuestionAsync(Guid travelerId, DateOnly day, CancellationToken ct = default) =>
        _db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE chat_daily_usage SET questions = questions - 1 WHERE traveler_id = {travelerId} AND day = {day} AND questions > 0",
            ct);

    public async Task AddTokensAsync(Guid travelerId, DateOnly day, int tokens, CancellationToken ct = default)
    {
        if (tokens <= 0) return;
        var global = ChatDailyUsage.GlobalTravelerId;
        await _db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO chat_daily_usage (traveler_id, day, questions, tokens)
            VALUES ({travelerId}, {day}, 0, {tokens}), ({global}, {day}, 0, {tokens})
            ON CONFLICT (traveler_id, day) DO UPDATE SET tokens = chat_daily_usage.tokens + EXCLUDED.tokens
            """, ct);
    }
}
