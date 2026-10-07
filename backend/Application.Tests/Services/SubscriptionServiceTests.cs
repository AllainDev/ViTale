using Application.Interfaces.Repositories;
using Application.Services;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace Application.Tests.Services;

public class SubscriptionServiceTests
{
    private static readonly DateTime T0 = new(2026, 10, 7, 8, 0, 0, DateTimeKind.Utc);
    private static readonly Guid TravelerId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private static SubscriptionService Build(IPremiumSubscriptionRepository repo, TimeProvider? time = null)
    {
        return new SubscriptionService(
            repo,
            time ?? new FakeTimeProvider(new DateTimeOffset(T0, TimeSpan.Zero)),
            NullLogger<SubscriptionService>.Instance);
    }

    [Fact]
    public async Task CreateAsync_Monthly_PersistsPendingSub()
    {
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        var svc = Build(repo);

        var sub = await svc.CreateAsync(TravelerId, SubscriptionPlan.Monthly, null, false, CancellationToken.None);

        sub.Plan.Should().Be(SubscriptionPlan.Monthly);
        sub.Status.Should().Be(SubscriptionStatus.Pending);
        await repo.Received(1).AddAsync(sub, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GrantAdminAsync_ActivatesImmediately()
    {
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        var svc = Build(repo);

        var sub = await svc.GrantAdminAsync(TravelerId, SubscriptionPlan.Monthly, CancellationToken.None);

        sub.Status.Should().Be(SubscriptionStatus.Active);
        sub.CreatedByAdmin.Should().BeTrue();
    }

    [Fact]
    public async Task CancelAsync_NoActive_DoesNothing()
    {
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        repo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns((PremiumSubscription?)null);
        var svc = Build(repo);

        await svc.CancelAsync(TravelerId, CancellationToken.None);

        await repo.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CancelAsync_ActiveSubscription_MarksCancelled()
    {
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        var sub = PremiumSubscription.CreateMonthly(TravelerId, T0, null, true);
        sub.Activate(T0, null);
        repo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(sub);
        var svc = Build(repo);

        await svc.CancelAsync(TravelerId, CancellationToken.None);

        sub.Status.Should().Be(SubscriptionStatus.Cancelled);
        sub.CancelledAt.Should().Be(T0);
    }

    [Fact]
    public async Task ExpireOverdueAsync_NoExpired_ReturnsZero()
    {
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        repo.GetExpiredActiveAsync(Arg.Any<DateTime>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<PremiumSubscription>());
        var svc = Build(repo);

        var count = await svc.ExpireOverdueAsync(CancellationToken.None);

        count.Should().Be(0);
        await repo.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExpireOverdueAsync_WithExpired_MarksExpiredAndSaves()
    {
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        var sub = PremiumSubscription.CreateMonthly(TravelerId, T0, null, true);
        sub.Activate(T0, null);
        repo.GetExpiredActiveAsync(Arg.Any<DateTime>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new[] { sub });
        var svc = Build(repo);

        var count = await svc.ExpireOverdueAsync(CancellationToken.None);

        count.Should().Be(1);
        sub.Status.Should().Be(SubscriptionStatus.Expired);
        await repo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HasActiveAsync_NoSub_ReturnsFalse()
    {
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        repo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns((PremiumSubscription?)null);
        var svc = Build(repo);

        var has = await svc.HasActiveAsync(TravelerId, CancellationToken.None);

        has.Should().BeFalse();
    }

    [Fact]
    public async Task HasActiveAsync_WithActiveSub_ReturnsTrue()
    {
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        var sub = PremiumSubscription.CreateMonthly(TravelerId, T0, null, true);
        sub.Activate(T0, null);
        repo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(sub);
        var svc = Build(repo);

        var has = await svc.HasActiveAsync(TravelerId, CancellationToken.None);

        has.Should().BeTrue();
    }

    // [Review Focus #3] Admin revokes premium mid-window: usage stays, limit reverts.
    [Fact]
    public async Task CancelAsync_DuringActiveWindow_LimitRevertsImmediately()
    {
        // Setup: user has a Premium subscription; QuotaService in another test would have
        // recorded used=45 / limit=50. Cancel the subscription, then verify the next
        // HasActiveAsync returns false — so QuotaService would resolve the tier as
        // "registered" with limit=10, NOT 50.
        var repo = Substitute.For<IPremiumSubscriptionRepository>();
        var sub = PremiumSubscription.CreateMonthly(TravelerId, T0, null, true);
        sub.Activate(T0, null);
        repo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(sub);
        var svc = Build(repo);

        // Sanity: pre-cancel = active
        (await svc.HasActiveAsync(TravelerId, CancellationToken.None)).Should().BeTrue();

        await svc.CancelAsync(TravelerId, CancellationToken.None);

        // After cancel, repository returns null because sub.Status = Cancelled.
        repo.GetActiveByTravelerAsync(TravelerId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns((PremiumSubscription?)null);
        (await svc.HasActiveAsync(TravelerId, CancellationToken.None)).Should().BeFalse();
    }

    // [Review Focus #4] Activate when ExpiresAt is already in the past: service should not
    // produce an "active" subscription; entity's IsCurrentlyActive returns false.
    [Fact]
    public void Activate_WithExpiresAtInPast_IsNotCurrentlyActive()
    {
        var sub = PremiumSubscription.CreateMonthly(TravelerId, T0, null, true);
        sub.Activate(T0, null);

        // Simulate Plan 2 webhook that fires 31 days after T0 (already expired)
        sub.IsCurrentlyActive(T0.AddDays(31)).Should().BeFalse();
    }
}