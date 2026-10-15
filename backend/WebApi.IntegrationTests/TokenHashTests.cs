using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Application.Interfaces.Services;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using FluentAssertions;
using Infrastructure.Migrations;
using Infrastructure.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;

namespace WebApi.IntegrationTests;

/// <summary>SMTP giả: giữ nội dung thư để lấy token gốc trong link (V4-26: DB chỉ giữ SHA-256).</summary>
internal sealed class TokenCapturingEmail(IConfiguration cfg) : SmtpEmailService(cfg, NullLogger<SmtpEmailService>.Instance)
{
    private readonly ConcurrentQueue<(string To, string Body)> _sent = new();

    protected override Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct)
    {
        _sent.Enqueue((toEmail, htmlBody));
        return Task.FromResult(true);
    }

    /// <summary>Token gốc trong link (verify-email / reset-password) của thư mới nhất gửi tới <paramref name="to"/>.</summary>
    public string LastToken(string to) =>
        Regex.Match(_sent.Last(m => m.To == to).Body, @"\?token=([0-9a-f]{32})").Groups[1].Value;

    public static (WebApplicationFactory<Program> Host, TokenCapturingEmail Mail) Host(WebApplicationFactory<Program> factory)
    {
        var host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<IEmailService>();
            s.AddSingleton<IEmailService>(sp => new TokenCapturingEmail(sp.GetRequiredService<IConfiguration>()));
        }));
        return (host, (TokenCapturingEmail)host.Services.GetRequiredService<IEmailService>());
    }
}

/// <summary>V4-26 (L6): token xác minh / đặt lại mật khẩu chỉ lưu SHA-256; token gốc chỉ nằm trong thư.</summary>
[Collection("api")]
public class TokenHashTests
{
    private const string Password = "IntegrationTest123!";
    private readonly ViTaleApiFactory _factory;
    public TokenHashTests(ViTaleApiFactory factory) => _factory = factory;

    private static string NewEmail(string tag) => $"itest-token-{tag}-{Guid.NewGuid():N}@example.com";

    /// <summary>Lộ ra <c>Up</c> của migration để chạy đúng câu SQL thật trong test.</summary>
    private sealed class HashAccountTokensUp : HashAccountTokens
    {
        public string Sql()
        {
            var b = new MigrationBuilder("Npgsql.EntityFrameworkCore.PostgreSQL");
            Up(b);
            return b.Operations.OfType<SqlOperation>().Single().Sql;
        }
    }

    private Task<string> StoredAsync(string email, bool reset) => _factory.WithDbAsync(db =>
        db.PassportAccounts.Where(a => a.Email == email)
            .Select(a => reset ? a.PasswordResetToken! : a.EmailVerificationToken!).SingleAsync());

    private static async Task<string?> ErrorCodeAsync(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString();

    [Fact]
    public async Task Register_StoresOnlyHash_TokenFromEmailVerifies()
    {
        var (host, mail) = TokenCapturingEmail.Host(_factory);
        var client = host.CreateClient();
        var email = NewEmail("reg");

        var register = await client.PostAsJsonAsync("/api/v1/auth/register", new { email, password = Password, fullName = "Token Test" });
        register.StatusCode.Should().Be(HttpStatusCode.OK, await register.Content.ReadAsStringAsync());

        var raw = mail.LastToken(email);
        raw.Should().HaveLength(32);
        var stored = await StoredAsync(email, reset: false);
        stored.Should().HaveLength(64).And.Be(TokenHash.Sha256Hex(raw)).And.NotBe(raw);

        (await client.GetAsync($"/api/v1/auth/verify-email?token={stored[..32]}")).StatusCode
            .Should().Be(HttpStatusCode.BadRequest, "giá trị trong DB (lộ bản sao) không dùng làm link được");
        (await client.GetAsync($"/api/v1/auth/verify-email?token={raw}")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ForgotPassword_TokenFromEmailResetsOnce()
    {
        var (host, mail) = TokenCapturingEmail.Host(_factory);
        var client = host.CreateClient();
        var email = NewEmail("reset");
        await _factory.WithDbAsync(async db =>
        {
            var a = PassportAccount.CreateWithEmailPassword(email, "x", "Reset Test");
            a.MarkEmailVerified();
            db.PassportAccounts.Add(a);
            return await db.SaveChangesAsync();
        });

        (await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email })).StatusCode.Should().Be(HttpStatusCode.OK);
        var raw = mail.LastToken(email);
        (await StoredAsync(email, reset: true)).Should().Be(TokenHash.Sha256Hex(raw));

        var body = new { token = raw, newPassword = "IntegrationTest456!" };
        (await client.PostAsJsonAsync("/api/v1/auth/reset-password", body)).StatusCode.Should().Be(HttpStatusCode.OK);
        var again = await client.PostAsJsonAsync("/api/v1/auth/reset-password", body);
        again.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ErrorCodeAsync(again)).Should().Be("AUTH_TOKEN_INVALID");
    }

    [Fact]
    public async Task TokenOffByOneChar_IsInvalid()
    {
        var email = NewEmail("typo");
        var raw = await _factory.WithDbAsync(async db =>
        {
            var a = PassportAccount.CreateWithEmailPassword(email, "x", "Typo Test");
            var t = a.GenerateEmailVerificationToken();
            db.PassportAccounts.Add(a);
            await db.SaveChangesAsync();
            return t;
        });
        var typo = (raw[0] == 'a' ? 'b' : 'a') + raw[1..];

        var res = await _factory.CreateClient().GetAsync($"/api/v1/auth/verify-email?token={typo}");

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ErrorCodeAsync(res)).Should().Be("AUTH_TOKEN_INVALID");
    }

    [Fact]
    public async Task Migration_HashesPendingLegacyToken_OldLinkStillWorks()
    {
        var email = NewEmail("legacy");
        var legacy = Guid.NewGuid().ToString("N"); // token cũ 32 ký tự, lưu nguyên dạng như trước V4-26
        var id = await _factory.WithDbAsync(async db =>
        {
            var a = PassportAccount.CreateWithEmailPassword(email, "x", "Legacy Link");
            db.PassportAccounts.Add(a);
            await db.SaveChangesAsync();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE passport_accounts SET email_verification_token = {legacy}, email_verification_token_expires_at = now() + interval '1 day' WHERE id = {a.Id}");
            return a.Id;
        });

        var sql = new HashAccountTokensUp().Sql();
        await _factory.WithDbAsync(async db => await db.Database.ExecuteSqlRawAsync(sql));
        await _factory.WithDbAsync(async db => await db.Database.ExecuteSqlRawAsync(sql)); // chạy lại không băm 2 lần

        (await StoredAsync(email, reset: false)).Should().Be(TokenHash.Sha256Hex(legacy));
        (await _factory.CreateClient().GetAsync($"/api/v1/auth/verify-email?token={legacy}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await _factory.WithDbAsync(db => db.PassportAccounts.Where(a => a.Id == id).Select(a => a.IsEmailVerified).SingleAsync()))
            .Should().BeTrue();
    }

    [Fact]
    public async Task AdminInvite_TokenFromEmailSetsPassword_Within72Hours()
    {
        var (host, mail) = TokenCapturingEmail.Host(_factory);
        var (admin, _) = await StaffTestAuth.CreateClientAsync(_factory, host, StaffRole.Admin);
        var email = NewEmail("invite");

        var create = await admin.PostAsJsonAsync("/api/v1/admin/users", new { email, fullName = "Invited", sendInvite = true });
        create.StatusCode.Should().Be(HttpStatusCode.Created, await create.Content.ReadAsStringAsync());

        var raw = mail.LastToken(email);
        var stored = await _factory.WithDbAsync(db => db.PassportAccounts.Where(a => a.Email == email)
            .Select(a => new { a.PasswordResetToken, a.PasswordResetTokenExpiresAt }).SingleAsync());
        stored.PasswordResetToken.Should().Be(TokenHash.Sha256Hex(raw));
        stored.PasswordResetTokenExpiresAt.Should().BeCloseTo(DateTime.UtcNow.AddHours(72), TimeSpan.FromMinutes(1));

        (await host.CreateClient().PostAsJsonAsync("/api/v1/auth/reset-password", new { token = raw, newPassword = Password }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
