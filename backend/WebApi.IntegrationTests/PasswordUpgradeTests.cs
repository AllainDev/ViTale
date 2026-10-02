using System.Net;
using System.Net.Http.Json;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace WebApi.IntegrationTests;

/// <summary>
/// F-034: hash BCrypt cũ vẫn đăng nhập được và được nâng cấp lên Argon2id ngay sau
/// lần đăng nhập thành công đầu tiên (không bắt người dùng đổi mật khẩu).
/// Lưu ý: /auth/login giới hạn 5 lần/60s/IP cho cả collection "api" (AuthFlowTests dùng 4).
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
            return await db.SaveChangesAsync();
        });

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        login.StatusCode.Should().Be(HttpStatusCode.OK, "hash BCrypt cũ vẫn phải đăng nhập được");

        var stored = await _factory.WithDbAsync(db =>
            db.PassportAccounts.Where(a => a.Email == email).Select(a => a.PasswordHash).SingleAsync());
        stored.Should().StartWith("$argon2id$", "hash phải được nâng cấp ngay sau khi đăng nhập thành công");
    }

    [Fact]
    public async Task AdminLogin_WithLegacyBCryptHash_Succeeds_AndUpgradesToArgon2id()
    {
        var client = _factory.CreateClient();
        var username = $"legacy-admin-{Guid.NewGuid():N}";
        const string password = "AdminLegacy123!";

        await _factory.WithDbAsync(async db =>
        {
            db.AdminUsers.Add(AdminUser.Create(username, username, null, Domain.Enums.StaffRole.Admin,
                BCrypt.Net.BCrypt.HashPassword(password, 4), mustChangePassword: false));
            return await db.SaveChangesAsync();
        });

        var login = await client.PostAsJsonAsync("/api/v1/admin/login", new { username, password });
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        var stored = await _factory.WithDbAsync(db =>
            db.AdminUsers.Where(a => a.Username == username).Select(a => a.PasswordHash).SingleAsync());
        stored.Should().StartWith("$argon2id$");
    }
}
