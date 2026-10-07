using Application.DTOs.Subscription;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Application.Services;

public class SubscriptionService : ISubscriptionService
{
    private readonly IPremiumSubscriptionRepository _repo;
    private readonly TimeProvider _time;
    private readonly ILogger<SubscriptionService> _logger;

    public SubscriptionService(
        IPremiumSubscriptionRepository repo,
        TimeProvider time,
        ILogger<SubscriptionService> logger)
    {
        _repo = repo;
        _time = time;
        _logger = logger;
    }

    public async Task<SubscriptionStatusDto?> GetLatestAsync(Guid travelerId, CancellationToken ct)
    {
        var sub = await _repo.GetLatestByTravelerAsync(travelerId, ct);
        if (sub is null) return null;

        return new SubscriptionStatusDto(
            IsActive: sub.IsCurrentlyActive(_time.GetUtcNow().UtcDateTime),
            Plan: sub.Plan,
            Status: sub.Status,
            StartedAt: sub.StartedAt,
            ExpiresAt: sub.ExpiresAt,
            CancelledAt: sub.CancelledAt,
            CreatedByAdmin: sub.CreatedByAdmin);
    }

    public async Task<bool> HasActiveAsync(Guid travelerId, CancellationToken ct)
    {
        var sub = await _repo.GetActiveByTravelerAsync(travelerId, _time.GetUtcNow().UtcDateTime, ct);
        return sub is not null;
    }

    public async Task<PremiumSubscription> CreateAsync(
        Guid travelerId, SubscriptionPlan plan, string? paymentTxnId, bool createdByAdmin,
        CancellationToken ct)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var sub = plan switch
        {
            SubscriptionPlan.Monthly => PremiumSubscription.CreateMonthly(travelerId, now, paymentTxnId, createdByAdmin),
            SubscriptionPlan.Yearly => PremiumSubscription.CreateYearly(travelerId, now, paymentTxnId, createdByAdmin),
            _ => throw new ArgumentException($"Unsupported plan: {plan}", nameof(plan)),
        };
        await _repo.AddAsync(sub, ct);
        await _repo.SaveChangesAsync(ct);
        return sub;
    }

    public async Task<PremiumSubscription> GrantAdminAsync(
        Guid travelerId, SubscriptionPlan plan, CancellationToken ct)
    {
        var sub = await CreateAsync(travelerId, plan, paymentTxnId: null, createdByAdmin: true, ct);
        sub.Activate(_time.GetUtcNow().UtcDateTime, paymentTxnId: null);
        await _repo.SaveChangesAsync(ct);
        return sub;
    }

    public async Task CancelAsync(Guid travelerId, CancellationToken ct)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var active = await _repo.GetActiveByTravelerAsync(travelerId, now, ct);
        if (active is null) return;
        active.Cancel(now);
        await _repo.SaveChangesAsync(ct);
    }

    public async Task<int> ExpireOverdueAsync(CancellationToken ct)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var expired = await _repo.GetExpiredActiveAsync(now, batchSize: 100, ct);
        foreach (var sub in expired)
        {
            sub.Expire(now);
            _logger.LogInformation(
                "Expired premium subscription {SubId} for traveler {TravelerId}",
                sub.Id, sub.TravelerId);
        }
        if (expired.Count > 0)
        {
            await _repo.SaveChangesAsync(ct);
        }
        return expired.Count;
    }
}