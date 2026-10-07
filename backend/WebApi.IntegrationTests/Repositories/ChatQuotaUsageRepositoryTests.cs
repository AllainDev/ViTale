using Application.Interfaces.Repositories;
using Domain.Entities;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests.Repositories;

[Collection("postgres")]
public class ChatQuotaUsageRepositoryTests : IClassFixture<ViTaleApiFactory>
{
    private readonly ViTaleApiFactory _factory;
    public ChatQuotaUsageRepositoryTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task GetOrCreate_NewTraveler_CreatesRow()
    {
        using var scope = _factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IChatQuotaUsageRepository>();

        var travelerId = Guid.NewGuid();
        var u = await repo.GetOrCreateAsync(travelerId, DateTime.UtcNow, CancellationToken.None);

        u.Should().NotBeNull();
        u.TravelerId.Should().Be(travelerId);
        u.DailyCount.Should().Be(0);
    }

    [Fact]
    public async Task GetOrCreate_ExistingTraveler_ReturnsExisting()
    {
        using var scope = _factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IChatQuotaUsageRepository>();

        var travelerId = Guid.NewGuid();
        var first = await repo.GetOrCreateAsync(travelerId, DateTime.UtcNow, CancellationToken.None);
        first.Consume(DateTime.UtcNow);
        await repo.SaveChangesAsync(CancellationToken.None);

        var second = await repo.GetOrCreateAsync(travelerId, DateTime.UtcNow, CancellationToken.None);

        second.DailyCount.Should().Be(1);
    }
}