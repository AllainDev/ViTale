using Application.Interfaces.Repositories;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ChatDailyUsageRepository : IChatDailyUsageRepository
{
    private readonly ApplicationDbContext _db;
    public ChatDailyUsageRepository(ApplicationDbContext db) { _db = db; }

    public async Task<int> GetGlobalTokensAsync(DateOnly day, CancellationToken ct = default) =>
        await _db.ChatDailyUsages.AsNoTracking()
            .Where(r => r.TravelerId == ChatDailyUsage.GlobalTravelerId && r.Day == day)
            .Select(r => r.Tokens)
            .FirstOrDefaultAsync(ct);

    public async Task AddGlobalTokensAsync(DateOnly day, int tokens, CancellationToken ct = default)
    {
        if (tokens <= 0) return;
        var global = ChatDailyUsage.GlobalTravelerId;
        await _db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO chat_daily_usage (traveler_id, day, questions, tokens)
            VALUES ({global}, {day}, 0, {tokens})
            ON CONFLICT (traveler_id, day) DO UPDATE SET tokens = chat_daily_usage.tokens + EXCLUDED.tokens
            """, ct);
    }

    public async Task<bool> TryAddTtsCharsAsync(Guid travelerId, DateOnly day, int chars, int cap, CancellationToken ct = default)
    {
        if (chars > cap) return false; // hàng mới chèn thẳng, không qua WHERE của DO UPDATE
        var rows = await _db.Database.SqlQuery<int>($"""
            INSERT INTO chat_daily_usage (traveler_id, day, questions, tokens, tts_chars)
            VALUES ({travelerId}, {day}, 0, 0, {chars})
            ON CONFLICT (traveler_id, day) DO UPDATE SET tts_chars = chat_daily_usage.tts_chars + EXCLUDED.tts_chars
            WHERE chat_daily_usage.tts_chars + EXCLUDED.tts_chars <= {cap}
            RETURNING tts_chars AS "Value"
            """).ToListAsync(ct);
        return rows.Count > 0;
    }

    public async Task SubtractTtsCharsAsync(Guid travelerId, DateOnly day, int chars, CancellationToken ct = default) =>
        await _db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE chat_daily_usage SET tts_chars = GREATEST(0, tts_chars - {chars})
            WHERE traveler_id = {travelerId} AND day = {day}
            """, ct);
}
