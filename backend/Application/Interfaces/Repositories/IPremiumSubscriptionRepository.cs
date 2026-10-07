using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces.Repositories;

public interface IPremiumSubscriptionRepository
{
    /// <summary>Returns the latest active subscription whose ExpiresAt > now, or null.</summary>
    Task<PremiumSubscription?> GetActiveByTravelerAsync(
        Guid travelerId, DateTime utcNow, CancellationToken ct);

    /// <summary>Returns the latest subscription of any status (for status display).</summary>
    Task<PremiumSubscription?> GetLatestByTravelerAsync(
        Guid travelerId, CancellationToken ct);

    Task AddAsync(PremiumSubscription subscription, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);

    /// <summary>Bulk-fetch active subscriptions whose ExpiresAt has passed, for the background expiration job.
    /// Returns subscriptions in Active status ready to be transitioned to Expired.</summary>
    Task<IReadOnlyList<PremiumSubscription>> GetExpiredActiveAsync(
        DateTime utcNow, int batchSize, CancellationToken ct);
}