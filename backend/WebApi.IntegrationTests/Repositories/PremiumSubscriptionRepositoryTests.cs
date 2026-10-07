using Application.Interfaces.Repositories;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests.Repositories;

[Collection("api")]
public class PremiumSubscriptionRepositoryTests
{
    private readonly ViTaleApiFactory _factory;
    public PremiumSubscriptionRepositoryTests(ViTaleApiFactory factory) => _factory = factory;

    /// <summary>premium_subscriptions có FK tới travelers ⇒ phải tạo traveler thật.</summary>
    private Task<Guid> NewTravelerAsync() => _factory.WithDbAsync(async db =>
    {
        var t = Traveler.CreateAnonymous($"premium-{Guid.NewGuid():N}");
        db.Travelers.Add(t);
        await db.SaveChangesAsync();
        return t.Id;
    });

    [Fact]
    public async Task GetActiveByTraveler_NoSubscription_ReturnsNull()
    {
        using var scope = _factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IPremiumSubscriptionRepository>();

        var result = await repo.GetActiveByTravelerAsync(Guid.NewGuid(), DateTime.UtcNow, CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetActiveByTraveler_ActiveSubInWindow_ReturnsIt()
    {
        using var scope = _factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IPremiumSubscriptionRepository>();

        var travelerId = await NewTravelerAsync();
        var now = DateTime.UtcNow;
        var sub = PremiumSubscription.CreateMonthly(travelerId, now, paymentTxnId: null, createdByAdmin: true);
        sub.Activate(now, null);
        await repo.AddAsync(sub, CancellationToken.None);
        await repo.SaveChangesAsync(CancellationToken.None);

        var result = await repo.GetActiveByTravelerAsync(travelerId, now.AddDays(15), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Id.Should().Be(sub.Id);
    }

    [Fact]
    public async Task GetActiveByTraveler_ActiveSubExpired_ReturnsNull()
    {
        using var scope = _factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IPremiumSubscriptionRepository>();

        var travelerId = await NewTravelerAsync();
        var now = DateTime.UtcNow;
        var sub = PremiumSubscription.CreateMonthly(travelerId, now, paymentTxnId: null, createdByAdmin: true);
        sub.Activate(now, null);
        await repo.AddAsync(sub, CancellationToken.None);
        await repo.SaveChangesAsync(CancellationToken.None);

        var result = await repo.GetActiveByTravelerAsync(travelerId, now.AddDays(31), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetExpiredActive_BatchLimit_ReturnsOnlyActive()
    {
        using var scope = _factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IPremiumSubscriptionRepository>();

        var travelerId = await NewTravelerAsync();
        var now = DateTime.UtcNow;
        var expired = PremiumSubscription.CreateMonthly(travelerId, now, null, true);
        expired.Activate(now, null);
        await repo.AddAsync(expired, CancellationToken.None);
        await repo.SaveChangesAsync(CancellationToken.None);

        var result = await repo.GetExpiredActiveAsync(now.AddDays(31), batchSize: 10, CancellationToken.None);

        result.Should().Contain(s => s.Id == expired.Id);
    }
}