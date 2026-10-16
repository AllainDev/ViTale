using System.Data.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests;

/// <summary>
/// V4-23: traveler của JWT được đọc đúng 1 lần/request bằng async (CurrentTravelerMiddleware);
/// email tài khoản lưu chữ thường + bỏ khoảng trắng, tra bằng `==` (dùng chỉ mục unique).
/// </summary>
[Collection("api")]
public class CurrentTravelerTests
{
    private const string Password = "IntegrationTest123!";
    private readonly ViTaleApiFactory _factory;
    public CurrentTravelerTests(ViTaleApiFactory factory) => _factory = factory;

    /// <summary>Đếm câu SELECT traveler theo id (câu của <c>TravelerRepository.GetByIdAsync</c>).</summary>
    private sealed class TravelerByIdCounter : DbCommandInterceptor
    {
        private static readonly Regex ById = new(@"FROM travelers AS (\w+)\s+WHERE \1\.id = ", RegexOptions.Compiled);
        private int _count;
        public int Count => Volatile.Read(ref _count);

        public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
        {
            Track(command);
            return result;
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData,
            InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Track(command);
            return ValueTask.FromResult(result);
        }

        private void Track(DbCommand command)
        {
            if (ById.IsMatch(command.CommandText)) Interlocked.Increment(ref _count);
        }
    }

    /// <summary>Không tự giữ cookie ⇒ mỗi request gửi đúng cookie test muốn.</summary>
    private HttpClient NoCookieClient() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false, AllowAutoRedirect = false });

    private HttpClient JwtClient(Guid travelerId)
    {
        using var scope = _factory.Services.CreateScope();
        var jwt = scope.ServiceProvider.GetRequiredService<IAuthenticationService>().GenerateJwt(travelerId, "itest@example.com", true);
        var client = NoCookieClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        return client;
    }

    private Task<Guid> SeedAnonymousAsync() =>
        _factory.WithDbAsync(async db =>
        {
            var t = Traveler.CreateAnonymous(Guid.NewGuid().ToString("N")[..12]);
            db.Travelers.Add(t);
            await db.SaveChangesAsync();
            return t.Id;
        });

    private static async Task<JsonElement> ProfileAsync(HttpClient client, Guid? sessionCookie = null)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/profile");
        if (sessionCookie is { } s) req.Headers.Add("Cookie", $"vitale_session={s}");
        var res = await client.SendAsync(req);
        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task Jwt_ReadsTravelerOnce_PerRequest()
    {
        var counter = new TravelerByIdCounter();
        var host = _factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
            s.ConfigureDbContext<ApplicationDbContext>(o => o.AddInterceptors(counter))));
        var (client, _) = await ChatTestAuth.RegisteredClientAsync(host);

        // gamification/status dùng CurrentTraveler 2 lần trong 1 action — trước V4-23 là 2 truy vấn.
        foreach (var path in new[] { "/api/v1/auth/profile", "/api/v1/gamification/status" })
        {
            var before = counter.Count;
            var res = await client.GetAsync(path);
            res.StatusCode.Should().Be(HttpStatusCode.OK, path);
            (counter.Count - before).Should().Be(1, $"{path}: traveler của JWT chỉ được đọc 1 lần");
        }
    }

    [Fact]
    public async Task Jwt_OfDeletedTraveler_Returns401()
    {
        var client = JwtClient(Guid.CreateVersion7()); // traveler không tồn tại (đã xoá)

        (await client.GetAsync("/api/v1/auth/profile")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await client.GetAsync("/api/v1/gamification/status")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Jwt_WinsOver_OtherAnonymousSessionCookie()
    {
        var (registered, travelerId) = await ChatTestAuth.RegisteredClientAsync(_factory);
        var anonId = await SeedAnonymousAsync();
        var client = NoCookieClient();
        client.DefaultRequestHeaders.Authorization = registered.DefaultRequestHeaders.Authorization;

        var body = await ProfileAsync(client, anonId);

        body.GetProperty("id").GetGuid().Should().Be(travelerId);
        body.GetProperty("isRegistered").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task NoJwt_AnonymousSessionCookie_StillWorks()
    {
        var anonId = await SeedAnonymousAsync();

        var body = await ProfileAsync(NoCookieClient(), anonId);

        body.GetProperty("id").GetGuid().Should().Be(anonId);
        body.GetProperty("isRegistered").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Register_TrimsAndLowercasesEmail_LoginIgnoresCase()
    {
        var id = Guid.NewGuid().ToString("N");
        var client = _factory.CreateCookieClient();

        var register = await client.PostAsJsonAsync("/api/v1/auth/register",
            new { email = $" Foo-{id}@Bar.com ", password = Password, fullName = "Case Test" });
        register.StatusCode.Should().Be(HttpStatusCode.OK, await register.Content.ReadAsStringAsync());

        var stored = $"foo-{id}@bar.com";
        await _factory.WithDbAsync(async db =>
        {
            var account = await db.PassportAccounts.SingleAsync(a => a.Email == stored);
            account.MarkEmailVerified();
            return await db.SaveChangesAsync();
        });

        var login = await _factory.CreateCookieClient().PostAsJsonAsync("/api/v1/auth/login",
            new { email = $"FOO-{id.ToUpperInvariant()}@bar.com", password = Password });
        login.StatusCode.Should().Be(HttpStatusCode.OK, await login.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task OAuthAccount_EmailStoredLowercase_FoundByAnyCase()
    {
        var uid = Guid.NewGuid().ToString("N");
        var anonId = await SeedAnonymousAsync();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var current = await db.Travelers.SingleAsync(t => t.Id == anonId);

        var (account, _) = await scope.ServiceProvider.GetRequiredService<IOAuthSignInService>()
            .ResolveAsync(new OAuthIdentity(OAuthProvider.Google, uid, $"Mixed-{uid}@Case.com", true, "Mixed"), current, CancellationToken.None);

        account.Email.Should().Be($"mixed-{uid}@case.com");
        (await scope.ServiceProvider.GetRequiredService<IPassportAccountRepository>()
            .GetByEmailAsync($" MIXED-{uid.ToUpperInvariant()}@case.COM ")).Should().NotBeNull();
    }
}
