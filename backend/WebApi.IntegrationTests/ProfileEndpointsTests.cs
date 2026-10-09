using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests;

/// <summary>V3-15: màn Hồ sơ — GET /me/requests (phiếu của tôi), POST /auth/logout-all (đăng xuất mọi thiết bị).</summary>
[Collection("api")]
public class ProfileEndpointsTests
{
    private readonly ViTaleApiFactory _factory;
    public ProfileEndpointsTests(ViTaleApiFactory factory) => _factory = factory;

    private async Task<(HttpClient Client, Guid TravelerId, string Email)> RegisteredAsync()
    {
        _ = _factory.CreateClient();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
        var email = $"itest-profile-{Guid.NewGuid():N}@example.com";
        var account = PassportAccount.CreateWithEmailPassword(email, auth.HashPassword("IntegrationTest123!"), "Profile Test");
        account.MarkEmailVerified();
        db.PassportAccounts.Add(account);
        var traveler = Traveler.CreateAnonymous($"itest-{Guid.NewGuid():N}");
        traveler.LinkAccount(account.Id);
        db.Travelers.Add(traveler);
        await db.SaveChangesAsync();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GenerateJwt(traveler.Id, email, true));
        return (client, traveler.Id, email);
    }

    private static CustomerRequest NewRequest(string email, Guid? travelerId) =>
        CustomerRequest.Create("VT-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(), RequestType.Other, "Tester", email, null, "email",
            "vi", "Xin chào, đây là phiếu thử.", null, null, null, null, null, travelerId, DateOnly.FromDateTime(DateTime.UtcNow));

    [Fact]
    public async Task MyRequests_ReturnsOwnRequests_NotOthers()
    {
        var (client, travelerId, email) = await RegisteredAsync();
        var mine = NewRequest("other-address@example.com", travelerId);
        var byEmail = NewRequest(email, null);
        var other = NewRequest($"stranger-{Guid.NewGuid():N}@example.com", null);
        await _factory.WithDbAsync(async db => { db.CustomerRequests.AddRange(mine, byEmail, other); await db.SaveChangesAsync(); return 0; });

        var res = await client.GetAsync("/api/v1/me/requests");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var codes = (await res.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().Select(e => e.GetProperty("code").GetString()).ToList();
        codes.Should().BeEquivalentTo(new[] { mine.Code, byEmail.Code });
    }

    [Fact]
    public async Task MyRequests_Anonymous_401()
    {
        var res = await _factory.CreateCookieClient().GetAsync("/api/v1/me/requests");
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task LogoutAll_RevokesEverySession()
    {
        var (client, travelerId, _) = await RegisteredAsync();
        await _factory.WithDbAsync(async db =>
        {
            db.RefreshTokens.Add(RefreshToken.Issue(travelerId, Guid.NewGuid().ToString("N"), DateTime.UtcNow.AddDays(7), null));
            db.RefreshTokens.Add(RefreshToken.Issue(travelerId, Guid.NewGuid().ToString("N"), DateTime.UtcNow.AddDays(7), null));
            await db.SaveChangesAsync();
            return 0;
        });

        var res = await client.PostAsync("/api/v1/auth/logout-all", null);
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var active = await _factory.WithDbAsync(db => db.RefreshTokens.CountAsync(t => t.TravelerId == travelerId && t.RevokedAt == null));
        active.Should().Be(0);
    }
}
