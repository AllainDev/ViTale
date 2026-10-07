using Application.DTOs.Quota;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace Application.Tests.Services;

public class QuotaServiceTests
{
    private static readonly DateTime T0 = new(2026, 10, 7, 8, 0, 0, DateTimeKind.Utc);
    private static readonly Guid TravelerId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private static QuotaServiceOptions DefaultOptions() => new()
    {
        Enabled = true,
        AnonymousDaily = 3,
        RegisteredDaily = 10,
        PremiumDaily = 50,
        WindowHours = 24,
    };

    private static QuotaService BuildService(
        ChatQuotaUsage? existingUsage = null,
        PremiumSubscription? activeSub = null,
        Traveler? traveler = null,
        TimeProvider? time = null,
        QuotaServiceOptions? options = null)
    {
        var quotaRepo = Substitute.For<IChatQuotaUsageRepository>();
        var subRepo = Substitute.For<IPremiumSubscriptionRepository>();
        var travelerRepo = Substitute.For<ITravelerRepository>();

        existingUsage ??= ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        quotaRepo.GetOrCreateAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
                 .Returns(existingUsage);
        travelerRepo.GetByIdAsync(TravelerId, Arg.Any<CancellationToken>())
                    .Returns(traveler ?? Traveler.CreateAnonymous("anon-test"));

        if (activeSub is null)
        {
            subRepo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
                   .Returns((PremiumSubscription?)null);
        }
        else
        {
            subRepo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
                   .Returns(activeSub);
        }

        return new QuotaService(
            quotaRepo,
            subRepo,
            travelerRepo,
            time ?? new FakeTimeProvider(new DateTimeOffset(T0, TimeSpan.Zero)),
            Options.Create(options ?? DefaultOptions()));
    }

    [Fact]
    public async Task CheckAsync_Anonymous_BelowLimit_DoesNotThrow()
    {
        var svc = BuildService();
        var act = async () => await svc.CheckAsync(TravelerId, CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task CheckAsync_Anonymous_AtLimit_Throws()
    {
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        for (var i = 0; i < 3; i++) usage.Consume(T0);
        var svc = BuildService(existingUsage: usage);

        var act = async () => await svc.CheckAsync(TravelerId, CancellationToken.None);

        await act.Should().ThrowAsync<QuotaExceededException>()
            .Where(e => e.Used == 3 && e.Limit == 3 && e.IsPremiumEligible == false);
    }

    [Fact]
    public async Task CheckAsync_Registered_AtRegisteredLimit_Throws()
    {
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        for (var i = 0; i < 10; i++) usage.Consume(T0);
        var traveler = Traveler.CreateAnonymous("x");
        traveler.LinkAccount(Guid.NewGuid());
        var svc = BuildService(existingUsage: usage, traveler: traveler);

        var act = async () => await svc.CheckAsync(TravelerId, CancellationToken.None);

        await act.Should().ThrowAsync<QuotaExceededException>()
            .Where(e => e.Limit == 10 && e.IsPremiumEligible == true);
    }

    [Fact]
    public async Task CheckAsync_Premium_AtFifty_Throws()
    {
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        for (var i = 0; i < 50; i++) usage.Consume(T0);
        var sub = PremiumSubscription.CreateMonthly(TravelerId, T0, null, true);
        sub.Activate(T0, null);
        var svc = BuildService(existingUsage: usage, activeSub: sub);

        var act = async () => await svc.CheckAsync(TravelerId, CancellationToken.None);

        await act.Should().ThrowAsync<QuotaExceededException>()
            .Where(e => e.Limit == 50 && e.IsPremiumEligible == false); // already premium
    }

    [Fact]
    public async Task CheckAsync_PendingSubscription_TreatsAsRegistered()
    {
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        for (var i = 0; i < 10; i++) usage.Consume(T0);
        var traveler = Traveler.CreateAnonymous("x");
        traveler.LinkAccount(Guid.NewGuid());
        // pending sub (never Activate) — IsCurrentlyActive returns false; subRepo returns null
        var svc = BuildService(existingUsage: usage, traveler: traveler, activeSub: null);

        var act = async () => await svc.CheckAsync(TravelerId, CancellationToken.None);

        // Without premium fallback, ResolveTier falls through to Registered (because IsAnonymous=false).
        // Pending subscription should NOT bump to Premium tier (50). Should still be 10.
        await act.Should().ThrowAsync<QuotaExceededException>()
            .Where(e => e.Limit == 10);
    }

    [Fact]
    public async Task CheckAsync_WindowElapsed_ResetsCount_AllowsConsume()
    {
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        for (var i = 0; i < 3; i++) usage.Consume(T0); // window = T0, count = 3
        var time = new FakeTimeProvider(new DateTimeOffset(T0.AddHours(25), TimeSpan.Zero));
        var svc = BuildService(existingUsage: usage, time: time);

        await svc.CheckAsync(TravelerId, CancellationToken.None);
        // No throw means check passed (EnsureWindow reset count to 0)
    }

    [Fact]
    public async Task CheckAsync_Disabled_BypassesCheck()
    {
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        for (var i = 0; i < 100; i++) usage.Consume(T0);
        var opts = DefaultOptions();
        opts.Enabled = false;
        var svc = BuildService(existingUsage: usage, options: opts);

        var act = async () => await svc.CheckAsync(TravelerId, CancellationToken.None);
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ConsumeAsync_IncrementsCount()
    {
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        var quotaRepo = Substitute.For<IChatQuotaUsageRepository>();
        quotaRepo.GetOrCreateAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
                 .Returns(usage);
        var subRepo = Substitute.For<IPremiumSubscriptionRepository>();
        var travelerRepo = Substitute.For<ITravelerRepository>();
        travelerRepo.GetByIdAsync(TravelerId, Arg.Any<CancellationToken>())
                    .Returns(Traveler.CreateAnonymous("x"));
        var svc = new QuotaService(quotaRepo, subRepo, travelerRepo,
            new FakeTimeProvider(new DateTimeOffset(T0, TimeSpan.Zero)),
            Options.Create(DefaultOptions()));

        await svc.ConsumeAsync(TravelerId, CancellationToken.None);

        usage.DailyCount.Should().Be(1);
        usage.WindowStartedAt.Should().Be(T0);
    }

    [Fact]
    public async Task GetStatusAsync_ReturnsExpectedFields()
    {
        var usage = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        usage.Consume(T0); usage.Consume(T0);
        var svc = BuildService(existingUsage: usage);

        var status = await svc.GetStatusAsync(TravelerId, CancellationToken.None);

        status.Used.Should().Be(2);
        status.Limit.Should().Be(3);
        status.Remaining.Should().Be(1);
        status.WindowStartedAt.Should().Be(T0);
        status.WindowResetsAt.Should().Be(T0.AddHours(24));
        status.IsPremium.Should().BeFalse();
        status.IsRegistered.Should().BeFalse();
        status.IsAnonymous.Should().BeTrue();
    }
}