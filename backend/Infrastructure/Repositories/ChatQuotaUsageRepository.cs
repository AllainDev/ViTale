using Application.Interfaces.Repositories;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ChatQuotaUsageRepository : IChatQuotaUsageRepository
{
    private readonly ApplicationDbContext _db;

    public ChatQuotaUsageRepository(ApplicationDbContext db) => _db = db;

    public async Task<ChatQuotaUsage> GetOrCreateAsync(Guid travelerId, DateTime utcNow, CancellationToken ct)
    {
        var existing = await _db.ChatQuotaUsages
            .FirstOrDefaultAsync(u => u.TravelerId == travelerId, ct);
        if (existing is not null) return existing;

        var fresh = ChatQuotaUsage.CreateEmpty(travelerId, utcNow);
        await _db.ChatQuotaUsages.AddAsync(fresh, ct);
        await _db.SaveChangesAsync(ct);
        return fresh;
    }

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}