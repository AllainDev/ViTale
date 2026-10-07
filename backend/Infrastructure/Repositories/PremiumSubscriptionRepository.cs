using Application.Interfaces.Repositories;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class PremiumSubscriptionRepository : IPremiumSubscriptionRepository
{
    private readonly ApplicationDbContext _db;

    public PremiumSubscriptionRepository(ApplicationDbContext db) => _db = db;

    public Task<PremiumSubscription?> GetActiveByTravelerAsync(
        Guid travelerId, DateTime utcNow, CancellationToken ct)
    {
        return _db.PremiumSubscriptions
            .Where(s => s.TravelerId == travelerId
                     && s.Status == SubscriptionStatus.Active
                     && s.ExpiresAt > utcNow)
            .OrderByDescending(s => s.ExpiresAt)
            .FirstOrDefaultAsync(ct);
    }

    public Task<PremiumSubscription?> GetLatestByTravelerAsync(
        Guid travelerId, CancellationToken ct)
    {
        return _db.PremiumSubscriptions
            .Where(s => s.TravelerId == travelerId)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(ct);
    }

    public async Task AddAsync(PremiumSubscription subscription, CancellationToken ct)
    {
        await _db.PremiumSubscriptions.AddAsync(subscription, ct);
    }

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);

    public async Task<IReadOnlyList<PremiumSubscription>> GetExpiredActiveAsync(
        DateTime utcNow, int batchSize, CancellationToken ct)
    {
        return await _db.PremiumSubscriptions
            .Where(s => s.Status == SubscriptionStatus.Active && s.ExpiresAt <= utcNow)
            .Take(batchSize)
            .ToListAsync(ct);
    }
}