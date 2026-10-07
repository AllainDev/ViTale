using Application.DTOs.Quota;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Microsoft.Extensions.Options;

namespace Application.Services;

public class QuotaServiceOptions
{
    public bool Enabled { get; set; } = true;
    public int AnonymousDaily { get; set; } = 3;
    public int RegisteredDaily { get; set; } = 10;
    public int PremiumDaily { get; set; } = 50;
    public int WindowHours { get; set; } = 24;
}

public class QuotaService : IQuotaService
{
    private readonly IChatQuotaUsageRepository _quotaRepo;
    private readonly IPremiumSubscriptionRepository _subRepo;
    private readonly ITravelerRepository _travelerRepo;
    private readonly TimeProvider _time;
    private readonly QuotaServiceOptions _options;

    public QuotaService(
        IChatQuotaUsageRepository quotaRepo,
        IPremiumSubscriptionRepository subRepo,
        ITravelerRepository travelerRepo,
        TimeProvider time,
        IOptions<QuotaServiceOptions> options)
    {
        _quotaRepo = quotaRepo;
        _subRepo = subRepo;
        _travelerRepo = travelerRepo;
        _time = time;
        _options = options.Value;
    }

    public async Task<QuotaStatusDto> GetStatusAsync(Guid travelerId, CancellationToken ct)
    {
        var (tier, limit) = await ResolveTierAsync(travelerId, ct);
        var usage = await _quotaRepo.GetOrCreateAsync(travelerId, _time.GetUtcNow().UtcDateTime, ct);
        var windowEnd = usage.WindowStartedAt?.AddHours(_options.WindowHours);
        return new QuotaStatusDto(
            Used: usage.DailyCount,
            Limit: limit,
            Remaining: Math.Max(0, limit - usage.DailyCount),
            WindowStartedAt: usage.WindowStartedAt,
            WindowResetsAt: windowEnd,
            IsPremium: tier == SubscriptionPlan.Monthly || tier == SubscriptionPlan.Yearly,
            IsRegistered: await IsRegisteredAsync(travelerId, ct),
            IsAnonymous: await IsAnonymousAsync(travelerId, ct));
    }

    public async Task CheckAsync(Guid travelerId, CancellationToken ct)
    {
        if (!_options.Enabled) return;

        var now = _time.GetUtcNow().UtcDateTime;
        var (tier, limit) = await ResolveTierAsync(travelerId, ct);
        var usage = await _quotaRepo.GetOrCreateAsync(travelerId, now, ct);
        usage.EnsureWindow(now, TimeSpan.FromHours(_options.WindowHours));

        if (!usage.CanConsume(limit))
        {
            throw new QuotaExceededException(
                used: usage.DailyCount,
                limit: limit,
                windowResetsAt: usage.WindowStartedAt?.AddHours(_options.WindowHours),
                isPremiumEligible: await IsRegisteredAsync(travelerId, ct));
        }

        // Save if EnsureWindow triggered a reset
        if (usage.UpdatedAt == now) await _quotaRepo.SaveChangesAsync(ct);
    }

    public async Task ConsumeAsync(Guid travelerId, CancellationToken ct)
    {
        if (!_options.Enabled) return;

        var now = _time.GetUtcNow().UtcDateTime;
        var usage = await _quotaRepo.GetOrCreateAsync(travelerId, now, ct);
        usage.EnsureWindow(now, TimeSpan.FromHours(_options.WindowHours));
        usage.Consume(now);
        await _quotaRepo.SaveChangesAsync(ct);
    }

    public async Task RollbackAsync(Guid travelerId, CancellationToken ct)
    {
        if (!_options.Enabled) return;

        var now = _time.GetUtcNow().UtcDateTime;
        var usage = await _quotaRepo.GetOrCreateAsync(travelerId, now, ct);
        usage.Rollback(now);
        await _quotaRepo.SaveChangesAsync(ct);
    }

    private async Task<(SubscriptionPlan? plan, int limit)> ResolveTierAsync(Guid travelerId, CancellationToken ct)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var activeSub = await _subRepo.GetActiveByTravelerAsync(travelerId, now, ct);
        if (activeSub is not null)
        {
            return (activeSub.Plan, _options.PremiumDaily);
        }
        var isRegistered = await IsRegisteredAsync(travelerId, ct);
        return (null, isRegistered ? _options.RegisteredDaily : _options.AnonymousDaily);
    }

    private async Task<bool> IsRegisteredAsync(Guid travelerId, CancellationToken ct)
    {
        var t = await _travelerRepo.GetByIdAsync(travelerId, ct);
        return t is not null && !t.IsAnonymous;
    }

    private async Task<bool> IsAnonymousAsync(Guid travelerId, CancellationToken ct)
    {
        var t = await _travelerRepo.GetByIdAsync(travelerId, ct);
        return t is null || t.IsAnonymous;
    }
}