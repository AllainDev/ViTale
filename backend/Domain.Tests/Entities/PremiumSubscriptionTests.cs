using Domain.Entities;
using Domain.Enums;
using FluentAssertions;

namespace Domain.Tests.Entities;

public class PremiumSubscriptionTests
{
    private static readonly DateTime T0 = new(2026, 10, 7, 8, 0, 0, DateTimeKind.Utc);
    private static readonly Guid TravelerId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    [Fact]
    public void CreateMonthly_HasCorrectExpiry()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, paymentTxnId: null, createdByAdmin: false);
        s.Plan.Should().Be(SubscriptionPlan.Monthly);
        s.Status.Should().Be(SubscriptionStatus.Pending);
        s.ExpiresAt.Should().Be(T0.AddDays(30));
    }

    [Fact]
    public void CreateYearly_HasCorrectExpiry()
    {
        var s = PremiumSubscription.CreateYearly(TravelerId, T0, paymentTxnId: null, createdByAdmin: false);
        s.Plan.Should().Be(SubscriptionPlan.Yearly);
        s.ExpiresAt.Should().Be(T0.AddDays(365));
    }

    [Fact]
    public void Activate_FromPending_Succeeds()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        s.Activate(T0.AddMinutes(5), paymentTxnId: "txn-123");

        s.Status.Should().Be(SubscriptionStatus.Active);
        s.PaymentProviderTxnId.Should().Be("txn-123");
        s.StartedAt.Should().Be(T0.AddMinutes(5));
    }

    [Fact]
    public void Activate_FromActive_Throws()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        s.Activate(T0, null);
        var act = () => s.Activate(T0, null);

        act.Should().Throw<InvalidOperationException>().WithMessage("*status Active*");
    }

    [Fact]
    public void Cancel_FromActive_Succeeds()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, true); // admin toggle
        s.Activate(T0, null);
        s.Cancel(T0.AddHours(1));

        s.Status.Should().Be(SubscriptionStatus.Cancelled);
        s.CancelledAt.Should().Be(T0.AddHours(1));
    }

    [Fact]
    public void Cancel_FromPending_Throws()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        var act = () => s.Cancel(T0);

        act.Should().Throw<InvalidOperationException>().WithMessage("*status Pending*");
    }

    [Fact]
    public void Expire_FromActive_Succeeds()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        s.Activate(T0, null);
        s.Expire(T0.AddDays(31));

        s.Status.Should().Be(SubscriptionStatus.Expired);
    }

    [Fact]
    public void IsCurrentlyActive_BeforeExpiry_True()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        s.Activate(T0, null);

        s.IsCurrentlyActive(T0.AddDays(29)).Should().BeTrue();
    }

    [Fact]
    public void IsCurrentlyActive_AfterExpiry_False()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        s.Activate(T0, null);

        s.IsCurrentlyActive(T0.AddDays(31)).Should().BeFalse();
    }

    [Fact]
    public void IsCurrentlyActive_WhenCancelled_False()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        s.Activate(T0, null);
        s.Cancel(T0.AddHours(1));

        s.IsCurrentlyActive(T0.AddHours(2)).Should().BeFalse();
    }

    [Fact]
    public void IsCurrentlyActive_WhenPending_False()
    {
        var s = PremiumSubscription.CreateMonthly(TravelerId, T0, null, false);
        // never activated
        s.IsCurrentlyActive(T0).Should().BeFalse();
    }
}