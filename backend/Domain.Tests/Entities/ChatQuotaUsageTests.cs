using Domain.Entities;
using FluentAssertions;

namespace Domain.Tests.Entities;

public class ChatQuotaUsageTests
{
    private static readonly DateTime T0 = new(2026, 10, 7, 8, 0, 0, DateTimeKind.Utc);
    private static readonly Guid TravelerId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    [Fact]
    public void CreateEmpty_HasZeroCount_NoWindow()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);

        u.DailyCount.Should().Be(0);
        u.WindowStartedAt.Should().BeNull();
        u.UpdatedAt.Should().Be(T0);
    }

    [Fact]
    public void EnsureWindow_NoWindow_NoReset()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        u.EnsureWindow(T0.AddHours(5), TimeSpan.FromHours(24));

        u.DailyCount.Should().Be(0);
        u.WindowStartedAt.Should().BeNull();
    }

    [Fact]
    public void EnsureWindow_WindowElapsed_ResetsCountAndStartsNew()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        u.Consume(T0);
        var later = T0.AddHours(25);
        u.EnsureWindow(later, TimeSpan.FromHours(24));

        u.DailyCount.Should().Be(0);
        u.WindowStartedAt.Should().Be(later);
    }

    [Fact]
    public void EnsureWindow_WindowNotElapsed_KeepsState()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        u.Consume(T0);
        var later = T0.AddHours(23);
        u.EnsureWindow(later, TimeSpan.FromHours(24));

        u.DailyCount.Should().Be(1);
        u.WindowStartedAt.Should().Be(T0);
    }

    [Fact]
    public void Consume_StartsWindowIfEmpty()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        u.Consume(T0);

        u.DailyCount.Should().Be(1);
        u.WindowStartedAt.Should().Be(T0);
    }

    [Fact]
    public void Consume_DoesNotOverwriteExistingWindow()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        u.Consume(T0);
        u.Consume(T0.AddMinutes(5));

        u.DailyCount.Should().Be(2);
        u.WindowStartedAt.Should().Be(T0);
    }

    [Fact]
    public void CanConsume_BelowLimit_ReturnsTrue()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        u.Consume(T0);
        u.CanConsume(10).Should().BeTrue();
    }

    [Fact]
    public void CanConsume_AtLimit_ReturnsFalse()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        for (var i = 0; i < 3; i++) u.Consume(T0);
        u.CanConsume(3).Should().BeFalse();
    }

    [Fact]
    public void Rollback_DecrementsCount()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        u.Consume(T0);
        u.Consume(T0);
        u.Rollback(T0);

        u.DailyCount.Should().Be(1);
    }

    [Fact]
    public void Rollback_AtZero_NoOp()
    {
        var u = ChatQuotaUsage.CreateEmpty(TravelerId, T0);
        u.Rollback(T0);

        u.DailyCount.Should().Be(0);
    }
}