using System.Net;
using System.Net.Http.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests;

/// <summary>
/// V4-08 (S5, S6): FE vitale.com.vn và API api.vitale.com.vn cùng site ⇒ cookie SameSite=Lax + Secure + HttpOnly đủ dùng;
/// ngoài Development mọi phản hồi có HSTS 1 ngày. Factory chung chạy Development ⇒ host riêng môi trường Production.
/// </summary>
[Collection("api")]
public class CookieFlagsTests : IDisposable
{
    private readonly ViTaleApiFactory _factory;
    private readonly WebApplicationFactory<Program> _prod;
    public CookieFlagsTests(ViTaleApiFactory factory)
    {
        _factory = factory;
        _prod = factory.WithWebHostBuilder(b => b.UseEnvironment("Production"));
    }
    public void Dispose() => _prod.Dispose();

    private HttpClient NoCookieClient(WebApplicationFactory<Program>? host = null) =>
        (host ?? _prod).CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    private static string? CookieHeader(HttpResponseMessage res, string name) =>
        res.Headers.TryGetValues("Set-Cookie", out var all) ? all.FirstOrDefault(c => c.StartsWith(name + "=")) : null;

    private static void ShouldBeLaxSecureHttpOnly(string? header, string name)
    {
        header.Should().NotBeNull(name);
        Flags(header).Should().Contain("|samesite=lax|", name).And.Contain("|secure|", name).And.Contain("|httponly|", name);
    }

    private static string Flags(string? header) => header!.ToLowerInvariant().Split(';')
        .Skip(1).Select(p => p.Trim()).Aggregate("", (a, p) => a + "|" + p) + "|";

    private async Task<string> VerifiedEmailAsync()
    {
        _ = _factory.CreateClient();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
        var email = $"itest-cookie-{Guid.NewGuid():N}@example.com";
        var account = PassportAccount.CreateWithEmailPassword(email, auth.HashPassword("IntegrationTest123!"), "Cookie");
        account.MarkEmailVerified();
        db.PassportAccounts.Add(account);
        var traveler = Traveler.CreateAnonymous($"itest-{Guid.NewGuid():N}");
        traveler.LinkAccount(account.Id);
        db.Travelers.Add(traveler);
        await db.SaveChangesAsync();
        return email;
    }

    private async Task<HttpResponseMessage> LoginAsync(HttpClient client) =>
        await client.PostAsJsonAsync("/api/v1/auth/login", new { email = await VerifiedEmailAsync(), password = "IntegrationTest123!" });

    [Fact]
    public async Task Login_AuthCookies_AreLaxSecureHttpOnly()
    {
        var res = await LoginAsync(NoCookieClient());

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        ShouldBeLaxSecureHttpOnly(CookieHeader(res, "vitale_jwt"), "vitale_jwt");
        ShouldBeLaxSecureHttpOnly(CookieHeader(res, "vitale_refresh_token"), "vitale_refresh_token");
    }

    [Fact]
    public async Task Development_AuthCookies_LaxWithoutSecure_ForHttpLocalhost()
    {
        var res = await LoginAsync(NoCookieClient(_factory));

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var flags = Flags(CookieHeader(res, "vitale_jwt"));
        flags.Should().Contain("|samesite=lax|").And.NotContain("|secure|");
    }

    [Fact]
    public async Task AnonymousSessionCookie_IsLaxSecureHttpOnly()
    {
        var res = await NoCookieClient().GetAsync("/api/v1/gamification/status");

        ShouldBeLaxSecureHttpOnly(CookieHeader(res, "vitale_session"), "vitale_session");
    }

    [Fact]
    public async Task Responses_HaveHsts_OneDay_ExceptDevelopment()
    {
        var res = await NoCookieClient().GetAsync("/api/v1/collections");
        res.Headers.GetValues("Strict-Transport-Security").Should().ContainSingle().Which.Should().Be("max-age=86400");

        var dev = await NoCookieClient(_factory).GetAsync("/api/v1/collections");
        dev.Headers.Contains("Strict-Transport-Security").Should().BeFalse();
    }

    [Fact]
    public async Task Logout_ClearsAllThreeCookies()
    {
        var client = NoCookieClient();
        var res = await client.PostAsync("/api/v1/auth/logout", null);

        foreach (var name in new[] { "vitale_jwt", "vitale_refresh_token", "vitale_session" })
        {
            var h = CookieHeader(res, name);
            h.Should().NotBeNull(name);
            h!.Should().StartWith(name + "=;", name);
            h!.ToLowerInvariant().Should().Contain("expires=thu, 01 jan 1970", name);
        }
    }
}
