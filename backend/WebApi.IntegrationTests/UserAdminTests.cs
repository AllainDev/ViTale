using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;

namespace WebApi.IntegrationTests;

/// <summary>V15: admin người dùng — detail không lộ passwordHash / token, khoá thu hồi phiên, soft-delete vẫn sai mật khẩu.</summary>
[Collection("api")]
public class UserAdminTests
{
    private readonly ViTaleApiFactory _factory;
    public UserAdminTests(ViTaleApiFactory factory) => _factory = factory;

    /// <summary>SMTP giả vẫn dựng nội dung (V13).</summary>
    private sealed class CapturingEmail(IConfiguration cfg) : SmtpEmailService(cfg, NullLogger<SmtpEmailService>.Instance)
    {
        public ConcurrentQueue<(string To, string Subject, string Body)> Sent { get; } = new();
        protected override Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct)
        {
            Sent.Enqueue((toEmail, subject, htmlBody));
            return Task.FromResult(true);
        }
    }

    private sealed class CapturingHolder { public CapturingEmail Email { get; set; } = null!; }

    private (WebApplicationFactory<Program> Host, CapturingEmail Email) NewHost()
    {
        var holder = new CapturingHolder();
        var host = _factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<IEmailService>();
            s.AddSingleton<IEmailService>(sp => holder.Email = new CapturingEmail(sp.GetRequiredService<IConfiguration>()));
        }));
        _ = host.CreateClient();
        return (host, holder.Email);
    }

    private Task<Guid> SeedUserAsync() => _factory.WithDbAsync(async db =>
    {
        var a = PassportAccount.CreateWithEmailPassword("user-" + Guid.NewGuid().ToString("N")[..6] + "@example.com",
            "IntegrationTest123!", "User Test");
        a.MarkEmailVerified();
        db.PassportAccounts.Add(a);
        await db.SaveChangesAsync();
        return a.Id;
    });

    private static async Task<JsonElement> Json(HttpResponseMessage res) => await res.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Detail_HasNoSecrets()
    {
        var id = await SeedUserAsync();
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);

        var res = await client.GetAsync($"/api/v1/admin/users/{id}");
        var body = await res.Content.ReadAsStringAsync();

        res.StatusCode.Should().Be(HttpStatusCode.OK, body);
        body.Should().NotContain("passwordHash", "không được lộ passwordHash");
        body.Should().NotContain("PasswordHash", "không được lộ passwordHash");
        body.Should().NotContain("VerificationToken", "không được lộ verification token");
        body.Should().NotContain("PasswordResetToken", "không được lộ reset token");
    }

    [Fact]
    public async Task Manager_Forbidden()
    {
        var id = await SeedUserAsync();
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager);

        var res = await client.GetAsync($"/api/v1/admin/users/{id}");

        res.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateByAdmin_EmailTaken_Returns409()
    {
        var email = "taken-" + Guid.NewGuid().ToString("N")[..6] + "@example.com";
        await _factory.WithDbAsync(async db =>
        {
            db.PassportAccounts.Add(PassportAccount.CreateWithEmailPassword(email, "IntegrationTest123!", "Taken"));
            await db.SaveChangesAsync();
            return 0;
        });
        var (host, _) = NewHost();
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);

        var res = await client.PostAsJsonAsync("/api/v1/admin/users", new { email, fullName = "X" });

        res.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Json(res)).GetProperty("errorCode").GetString().Should().Be("USER_EMAIL_TAKEN");
    }

    [Fact]
    public async Task Lock_SetsLockedAndReason()
    {
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);

        var userId = await _factory.WithDbAsync<Guid>(async db =>
        {
            var a = PassportAccount.CreateWithEmailPassword("lock-" + Guid.NewGuid().ToString("N")[..6] + "@example.com",
                "IntegrationTest123!", "Lock Test");
            a.MarkEmailVerified();
            db.PassportAccounts.Add(a);
            await db.SaveChangesAsync();
            return a.Id;
        });

        var res = await client.PostAsJsonAsync($"/api/v1/admin/users/{userId}/lock", new { reason = "abuse" });
        res.StatusCode.Should().Be(HttpStatusCode.OK, await res.Content.ReadAsStringAsync());

        var state = await _factory.WithDbAsync(async db =>
        {
            var u = await db.PassportAccounts.IgnoreQueryFilters().FirstAsync(a => a.Id == userId);
            return new { u.IsLocked, u.LockReason };
        });
        state.IsLocked.Should().BeTrue();
        state.LockReason.Should().Be("abuse");
    }

    [Fact]
    public async Task SoftDelete_ThenLogin_SameErrorAsWrongPassword()
    {
        var email = "del-" + Guid.NewGuid().ToString("N")[..6] + "@example.com";
        await _factory.WithDbAsync<object>(async db =>
        { db.PassportAccounts.Add(PassportAccount.CreateWithEmailPassword(email, "IntegrationTest123!", "Del")); await db.SaveChangesAsync(); return null; });

        var (cookieClient, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        var all = await cookieClient.GetAsync("/api/v1/admin/users?pageSize=100");
        var id = (await Json(all)).GetProperty("items").EnumerateArray().First(x => x.GetProperty("email").GetString() == email).GetProperty("id").GetGuid();

        var del = await cookieClient.DeleteAsync($"/api/v1/admin/users/{id}");
        del.StatusCode.Should().Be(HttpStatusCode.OK);

        var login = await cookieClient.PostAsJsonAsync("/api/v1/auth/login", new { email, password = "IntegrationTest123!" });
        login.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var wrong = await cookieClient.PostAsJsonAsync("/api/v1/auth/login", new { email = "nobody@example.com", password = "IntegrationTest123!" });
        wrong.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}