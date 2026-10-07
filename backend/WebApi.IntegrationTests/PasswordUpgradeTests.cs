using System.Net;
using System.Net.Http.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace WebApi.IntegrationTests;

/// <summary>
/// F-034: hash BCrypt cũ vẫn đăng nhập được và được nâng cấp lên Argon2id ngay sau
/// lần đăng nhập thành công đầu tiên (không bắt người dùng đổi mật khẩu).
/// </summary>
[Collection("api")]
public class PasswordUpgradeTests
{
    private readonly ViTaleApiFactory _factory;
    public PasswordUpgradeTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task UserLogin_WithLegacyBCryptHash_Succeeds_AndUpgradesToArgon2id()
    {
        var client = _factory.CreateCookieClient();
        var email = $"legacy-{Guid.NewGuid():N}@example.com";
        const string password = "LegacyPass123!";

        await _factory.WithDbAsync(async db =>
        {
            var account = PassportAccount.CreateWithEmailPassword(email, BCrypt.Net.BCrypt.HashPassword(password, 4), "Legacy User");
            account.VerifyEmail(account.EmailVerificationToken!);
            db.PassportAccounts.Add(account);
            await db.SaveChangesAsync();
            return 0;
        });

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        login.StatusCode.Should().Be(HttpStatusCode.OK, "hash BCrypt cũ vẫn phải đăng nhập được");

        var stored = await _factory.WithDbAsync<string>(db =>
            db.PassportAccounts.Where(a => a.Email == email).Select(a => a.PasswordHash).SingleAsync());
        stored.Should().StartWith("$argon2id$", "hash phải được nâng cấp ngay sau khi đăng nhập thành công");
    }

    /// <summary>V04: admin login qua luồng mới POST /api/v1/admin/auth/login → step=totp/enroll.
    /// Hash cũ BCrypt phải được nâng cấp lên Argon2id ngay sau bước 1.</summary>
    [Fact]
    public async Task AdminLogin_WithLegacyBCryptHash_UpgradesToArgon2id()
    {
        var username = $"legacy-admin-{Guid.NewGuid():N}";
        const string password = "AdminLegacy123!";

        await _factory.WithDbAsync(async db =>
        {
            db.AdminUsers.Add(AdminUser.Create(username, username, null, StaffRole.Admin,
                BCrypt.Net.BCrypt.HashPassword(password, 4), mustChangePassword: false));
            await db.SaveChangesAsync();
            return 0;
        });

        // Bước 1: gửi mật khẩu qua luồng mới (kèm CSRF header).
        var boot = _factory.CreateClient();
        boot.DefaultRequestHeaders.Add("X-ViTale-Staff", "1");
        var login = await boot.PostAsJsonAsync("/api/v1/admin/auth/login",
            new { username, password });
        login.StatusCode.Should().Be(HttpStatusCode.OK, await login.Content.ReadAsStringAsync());
        var body = await login.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        body.GetProperty("step").GetString().Should().Be("enroll", "staff cũ chưa 2FA → enroll");

        var stored = await _factory.WithDbAsync<string>(db =>
            db.AdminUsers.Where(a => a.Username == username).Select(a => a.PasswordHash).SingleAsync());
        stored.Should().StartWith("$argon2id$", "F-034: hash phải nâng cấp ngay sau khi mật khẩu đúng");
    }
}
