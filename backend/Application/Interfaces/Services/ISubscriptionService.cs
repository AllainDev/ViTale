using Application.DTOs.Subscription;
using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces.Services;

public interface ISubscriptionService
{
    Task<SubscriptionStatusDto?> GetLatestAsync(Guid travelerId, CancellationToken ct);

    Task<bool> HasActiveAsync(Guid travelerId, CancellationToken ct);

    /// <summary>Create a Pending subscription (payment flow in Plan 2, or admin toggle for SP-B).</summary>
    Task<PremiumSubscription> CreateAsync(
        Guid travelerId, SubscriptionPlan plan, string? paymentTxnId, bool createdByAdmin,
        CancellationToken ct);

    /// <summary>Admin-only: create and immediately activate a subscription (bypass payment).</summary>
    Task<PremiumSubscription> GrantAdminAsync(
        Guid travelerId, SubscriptionPlan plan, CancellationToken ct);

    Task CancelAsync(Guid travelerId, CancellationToken ct);

    Task<int> ExpireOverdueAsync(CancellationToken ct);
}