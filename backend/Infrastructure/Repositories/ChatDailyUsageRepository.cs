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
}
