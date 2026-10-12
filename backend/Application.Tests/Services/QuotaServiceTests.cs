using Application.DTOs.Chat;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Services;
using Domain.Entities;
using FluentAssertions;
using NSubstitute;

namespace Application.Tests.Services;

/// <summary>QuotaService (Dương) đọc trạng thái từ IChatQuotaService — một nguồn sự thật cho lượt chat.</summary>
public class QuotaServiceTests
{
    private static (QuotaService Svc, Traveler Traveler) Build(Traveler traveler, ChatQuotaDto status)
    {
        var chatQuota = Substitute.For<IChatQuotaService>();
        var travelers = Substitute.For<ITravelerRepository>();
        travelers.GetByIdAsync(traveler.Id, Arg.Any<CancellationToken>()).Returns(traveler);
        chatQuota.GetStatusAsync(traveler, Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(status);
        return (new QuotaService(chatQuota, travelers), traveler);
    }

    private static Traveler Registered()
    {
        var t = Traveler.CreateAnonymous($"t-{Guid.NewGuid():N}");
        t.LinkAccount(Guid.NewGuid());
        return t;
    }

    [Fact]
    public async Task GetStatus_Member_MapsUsedLimitRemaining()
    {
        var resetAt = DateTime.UtcNow.AddHours(20);
        var (svc, t) = Build(Registered(), new ChatQuotaDto("member_trial", 5, 2, resetAt, 3, false));

        var s = await svc.GetStatusAsync(t.Id, CancellationToken.None);

        s.Used.Should().Be(3);
        s.Limit.Should().Be(5);
        s.Remaining.Should().Be(2);
        s.WindowResetsAt.Should().Be(resetAt);
        s.IsPremium.Should().BeFalse();
        s.IsRegistered.Should().BeTrue();
        s.IsAnonymous.Should().BeFalse();
    }

    [Fact]
    public async Task GetStatus_Premium_FlagsPremium()
    {
        var (svc, t) = Build(Registered(), new ChatQuotaDto("premium", 50, 50, null, 0, true));

        var s = await svc.GetStatusAsync(t.Id, CancellationToken.None);

        s.IsPremium.Should().BeTrue();
        s.Limit.Should().Be(50);
    }

    [Fact]
    public async Task GetStatus_Guest_IsAnonymousWithZeroLimit()
    {
        var (svc, t) = Build(Traveler.CreateAnonymous("guest"), new ChatQuotaDto("guest_demo", null, null, null));

        var s = await svc.GetStatusAsync(t.Id, CancellationToken.None);

        s.IsAnonymous.Should().BeTrue();
        s.Limit.Should().Be(0);
        s.Remaining.Should().Be(0);
    }
}
