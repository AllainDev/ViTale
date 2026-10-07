using Application.Interfaces.Repositories;
using Domain.Entities;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests.Repositories;

/// <summary>Lượt chat theo token, cửa sổ 24 h, giữ chỗ nguyên tử + giới hạn tài khoản / IP — trên Postgres thật.</summary>
[Collection("api")]
public class ChatQuotaUsageRepositoryTests
{
    private static readonly TimeSpan Window = TimeSpan.FromHours(24);
    private readonly ViTaleApiFactory _factory;
    public ChatQuotaUsageRepositoryTests(ViTaleApiFactory factory) => _factory = factory;

    private Task<Guid> NewTravelerAsync() => _factory.WithDbAsync(async db =>
    {
        var t = Traveler.CreateAnonymous($"quota-{Guid.NewGuid():N}");
        db.Travelers.Add(t);
        await db.SaveChangesAsync();
        return t.Id;
    });

    private async Task<T> WithRepoAsync<T>(Func<IChatQuotaUsageRepository, Task<T>> action)
    {
        using var scope = _factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<IChatQuotaUsageRepository>());
    }

    [Fact]
    public async Task Reserve_UntilLimit_ThenRejects()
    {
        var id = await NewTravelerAsync();
        var now = DateTime.UtcNow;

        for (var i = 0; i < 3; i++)
            (await WithRepoAsync(r => r.TryReserveAsync(id, 1000, 3000, now, Window, default))).Should().NotBeNull();
        (await WithRepoAsync(r => r.TryReserveAsync(id, 1000, 3000, now, Window, default))).Should().BeNull();

        var usage = await WithRepoAsync(r => r.GetAsync(id, default));
        usage!.TokensUsed.Should().Be(3000);
        usage.DailyCount.Should().Be(3);
    }

    [Fact]
    public async Task Reserve_Concurrent_CannotExceedLimit()
    {
        var id = await NewTravelerAsync();
        var now = DateTime.UtcNow;

        var results = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(_ => WithRepoAsync(r => r.TryReserveAsync(id, 1000, 5000, now, Window, default))));

        results.Count(r => r is not null).Should().Be(5);
    }

    [Fact]
    public async Task Reserve_AfterWindowExpired_StartsNewWindow()
    {
        var id = await NewTravelerAsync();
        var t0 = DateTime.UtcNow.AddHours(-25);
        await WithRepoAsync(r => r.TryReserveAsync(id, 3000, 3000, t0, Window, default));

        var now = DateTime.UtcNow;
        (await WithRepoAsync(r => r.TryReserveAsync(id, 1000, 3000, now, Window, default))).Should().NotBeNull();

        var usage = await WithRepoAsync(r => r.GetAsync(id, default));
        usage!.TokensUsed.Should().Be(1000);
        usage.DailyCount.Should().Be(1);
    }

    [Fact]
    public async Task Adjust_SettlesActualTokens_AndRefund()
    {
        var id = await NewTravelerAsync();
        await WithRepoAsync(r => r.TryReserveAsync(id, 1000, 9000, DateTime.UtcNow, Window, default));

        await WithRepoAsync(async r => { await r.AdjustAsync(id, 2500, 0, default); return 0; }); // thật 3500
        (await WithRepoAsync(r => r.GetAsync(id, default)))!.TokensUsed.Should().Be(3500);

        await WithRepoAsync(async r => { await r.AdjustAsync(id, -9999, -1, default); return 0; });
        var usage = await WithRepoAsync(r => r.GetAsync(id, default));
        usage!.TokensUsed.Should().Be(0);
        usage.DailyCount.Should().Be(0);
    }

    [Fact]
    public async Task TouchIp_AllowsMaxAccounts_ThenBlocksNewOnes_KnownStillAllowed()
    {
        var ip = $"ip-{Guid.NewGuid():N}";
        var now = DateTime.UtcNow;
        var ids = new List<Guid>();
        for (var i = 0; i < 4; i++) ids.Add(await NewTravelerAsync());

        for (var i = 0; i < 3; i++)
            (await WithRepoAsync(r => r.TryTouchIpAsync(ip, ids[i], 3, now, Window, default))).Should().BeTrue();

        (await WithRepoAsync(r => r.TryTouchIpAsync(ip, ids[3], 3, now, Window, default))).Should().BeFalse();
        (await WithRepoAsync(r => r.TryTouchIpAsync(ip, ids[0], 3, now, Window, default))).Should().BeTrue();
    }
}
