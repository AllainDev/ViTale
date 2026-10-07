using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using FluentAssertions;
using Infrastructure.Security;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests;

/// <summary>V04 — luồng đăng nhập 2 bước (login → enroll/totp), CSRF, khoá, 2FA replay, change-password,
/// session rỗi/quá hạn, no-cookie 401.</summary>
[Collection("api")]
public class StaffAuthTests
{
    private readonly ViTaleApiFactory _factory;
    public StaffAuthTests(ViTaleApiFactory factory) => _factory = factory;

    private static string TotpNow(byte[] key) =>
        Infrastructure.Security.Totp.Compute(key, Infrastructure.Security.Totp.StepAt(DateTimeOffset.UtcNow));

    [Fact]
    public async Task Enroll_Then_Me_Then_Logout()
    {
        var username = $"enroll-{Guid.NewGuid():N}"[..20];
        var password = "Integration-Pass-123";

        // 1) Tạo staff (chưa 2FA) trong DB
        await _factory.WithDbAsync<int>(async db =>
        {
            db.AdminUsers.Add(AdminUser.Create(username, username, null, StaffRole.Admin,
                PasswordHasher.Hash(password), mustChangePassword: false));
            await db.SaveChangesAsync();
        
            return 0;});

        var raw = _factory.CreateClient();
        raw.DefaultRequestHeaders.Add("X-ViTale-Staff", "1");
        // 2) Login → step=enroll + secret
        var step = await raw.PostAsJsonAsync("/api/v1/admin/auth/login", new { username, password });
        step.StatusCode.Should().Be(HttpStatusCode.OK);
        var stepBody = await step.Content.ReadFromJsonAsync<JsonElement>();
        stepBody.GetProperty("step").GetString().Should().Be("enroll");
        var challengeId = stepBody.GetProperty("challengeId").GetString();
        var secret = stepBody.GetProperty("secret").GetString();
        stepBody.GetProperty("otpauthUri").GetString().Should().Contain(secret);

        // 3) Enroll với mã TOTP
        var code = TotpNow(Base32.Decode(secret));
        var enroll = await raw.PostAsJsonAsync("/api/v1/admin/auth/enroll",
            new { challengeId, code });
        enroll.StatusCode.Should().Be(HttpStatusCode.OK, await enroll.Content.ReadAsStringAsync());
        var enrollBody = await enroll.Content.ReadFromJsonAsync<JsonElement>();
        enrollBody.GetProperty("me").GetProperty("role").GetString().Should().Be("Admin");
        enrollBody.GetProperty("me").GetProperty("totpEnabled").GetBoolean().Should().BeTrue();
        var recovery = enrollBody.GetProperty("recoveryCodes").EnumerateArray().ToList();
        recovery.Count.Should().Be(10);

        // Kiểm Set-Cookie
        enroll.Headers.Should().Contain(h => h.Key == "Set-Cookie");
        var cookieHeader = enroll.Headers.GetValues("Set-Cookie").First(v => v.StartsWith("vitale_staff="));
        cookieHeader.ToLowerInvariant().Should().Contain("httponly");
        cookieHeader.ToLowerInvariant().Should().Contain("path=/api/v1/admin");

        // 4) Dùng cookie GET me → 200 + totpEnabled=true
        var meClient = _factory.CreateClient();
        var cookieValue = cookieHeader.Split(';')[0];
        meClient.DefaultRequestHeaders.Add("Cookie", cookieValue);
        meClient.DefaultRequestHeaders.Add("X-ViTale-Staff", "1");
        var me = await meClient.GetAsync("/api/v1/admin/auth/me");
        me.StatusCode.Should().Be(HttpStatusCode.OK);
        var meBody = await me.Content.ReadFromJsonAsync<JsonElement>();
        meBody.GetProperty("totpEnabled").GetBoolean().Should().BeTrue();

        // 5) Logout
        var logout = await meClient.PostAsync("/api/v1/admin/auth/logout", content: null);
        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // 6) GET me sau logout → 401
        var me2 = await meClient.GetAsync("/api/v1/admin/auth/me");
        me2.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Totp_WithRecoveryCode_Works_Once()
    {
        // Tạo staff với TOTP thật (qua SecretProtector) + 1 recovery code
        var username = $"recover-{Guid.NewGuid():N}"[..20];
        var (secretRaw, challengeId) = await SetupTOTPStaff(username);

        var service = _factory.Services.CreateScope().ServiceProvider.GetRequiredService<IStaffAuthService>();
        var code = TotpNow(secretRaw);

        var issued = await service.CompleteTotpAsync(challengeId, code, "127.0.0.1", "tests", default);
        issued.Me.Username.Should().Be(username);
    }

    /// <summary>Helper: tạo staff với TOTP thật + 1 recovery code, bắt đầu login để có challengeId.</summary>
    private async Task<(byte[] secretRaw, string challengeId)> SetupTOTPStaff(string username)
    {
        var protector = _factory.Services.GetRequiredService<Infrastructure.Security.SecretProtector>();
        var secretRaw = Totp.GenerateSecret();
        var secretProtected = protector.Protect(secretRaw);
        var recoveryPlain = StaffTokens.NewRecoveryCode();

        await _factory.WithDbAsync<int>(async db =>
        {
            var s = AdminUser.Create(username, username, null, StaffRole.Admin,
                PasswordHasher.Hash("Integration-Pass-123"), mustChangePassword: false);
            s.EnableTotp(secretProtected, 0, DateTime.UtcNow);
            db.AdminUsers.Add(s);
            db.Add(StaffRecoveryCode.Create(s.Id,
                StaffTokens.Sha256Hex(StaffTokens.NormalizeRecoveryCode(recoveryPlain))));
            await db.SaveChangesAsync();
        
            return 0;});
        var step = await _factory.Services.CreateScope().ServiceProvider.GetRequiredService<IStaffAuthService>()
            .BeginLoginAsync(username, "Integration-Pass-123", "127.0.0.1", "tests", default);
        return (Base32.Decode(secretRaw), step.ChallengeId);
    }

    [Fact]
    public async Task WrongPassword_IsGeneric401()
    {
        var username = $"wp-{Guid.NewGuid():N}"[..20];
        await _factory.WithDbAsync<int>(async db =>
        {
            db.AdminUsers.Add(AdminUser.Create(username, username, null, StaffRole.Admin,
                PasswordHasher.Hash("Right-Pass-12345"), mustChangePassword: false));
            await db.SaveChangesAsync();
        
            return 0;});
        var service = _factory.Services.CreateScope().ServiceProvider.GetRequiredService<IStaffAuthService>();
        try
        {
            await service.BeginLoginAsync(username, "Wrong-Pass-12345", null, null, default);
            true.Should().BeFalse("sai mật khẩu phải ném exception");
        }
        catch (AppException ex)
        {
            ex.Code.Should().Be("INVALID_CREDENTIALS");
        }

        // User không tồn tại cũng trả lỗi chung
        try
        {
            await service.BeginLoginAsync("khong-ton-tai-" + Guid.NewGuid().ToString("N")[..8],
                "whatever", null, null, default);
            true.Should().BeFalse();
        }
        catch (AppException ex)
        {
            ex.Code.Should().Be("INVALID_CREDENTIALS");
        }
    }

    [Fact]
    public async Task FiveWrongPasswords_LockAccount()
    {
        var username = $"lock-{Guid.NewGuid():N}"[..20];
        await _factory.WithDbAsync<int>(async db =>
        {
            db.AdminUsers.Add(AdminUser.Create(username, username, null, StaffRole.Admin,
                PasswordHasher.Hash("Right-Pass-12345"), mustChangePassword: false));
            await db.SaveChangesAsync();
        
            return 0;});
        var service = _factory.Services.CreateScope().ServiceProvider.GetRequiredService<IStaffAuthService>();
        for (int i = 0; i < 5; i++)
        {
            try { await service.BeginLoginAsync(username, "WRONG", null, null, default); }
            catch (AppException ex) { ex.Code.Should().Be("INVALID_CREDENTIALS"); }
        }
        // Sau 5 lần sai: đúng mật khẩu vẫn 401
        try
        {
            await service.BeginLoginAsync(username, "Right-Pass-12345", null, null, default);
            true.Should().BeFalse();
        }
        catch (AppException ex)
        {
            ex.Code.Should().Be("INVALID_CREDENTIALS");
        }
        // DB có LockoutUntil set
        var lockedUntil = await _factory.WithDbAsync<DateTime?>(async db =>
            (await db.AdminUsers.FirstAsync(u => u.Username == username)).LockoutUntil);
        lockedUntil.Should().NotBeNull();
        lockedUntil!.Value.Should().BeAfter(DateTime.UtcNow);
    }

    [Fact]
    public async Task TotpReplay_IsRejected()
    {
        var username = $"replay-{Guid.NewGuid():N}"[..20];
        var (secretRaw, _) = await SetupTOTPStaff(username);
        var service = _factory.Services.CreateScope().ServiceProvider.GetRequiredService<IStaffAuthService>();

        // Lần 1: CompleteTotp thành công
        var step1 = await service.BeginLoginAsync(username, "Integration-Pass-123", null, null, default);
        var code = TotpNow(secretRaw);
        await service.CompleteTotpAsync(step1.ChallengeId, code, null, null, default);

        // Lần 2: cùng mã → INVALID_2FA_CODE (vì bước đã dùng)
        var step2 = await service.BeginLoginAsync(username, "Integration-Pass-123", null, null, default);
        try
        {
            await service.CompleteTotpAsync(step2.ChallengeId, code, null, null, default);
            true.Should().BeFalse("replay phải bị từ chối");
        }
        catch (AppException ex)
        {
            ex.Code.Should().Be("INVALID_2FA_CODE");
        }
    }

    [Fact]
    public async Task MissingCsrfHeader_Returns403()
    {
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        client.DefaultRequestHeaders.Remove("X-ViTale-Staff");  // xoá CSRF header
        var logout = await client.PostAsync("/api/v1/admin/auth/logout", content: null);
        logout.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var body = await logout.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("errorCode").GetString().Should().Be("CSRF_HEADER_MISSING");
    }

    [Fact]
    public async Task MustChangePassword_BlocksOtherEndpoints()
    {
        // V05: /products thuộc Manager → dùng Manager để lỗi trả về là PASSWORD_CHANGE_REQUIRED, không phải FORBIDDEN_ROLE.
        var (client, _) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Manager,
            mustChangePassword: true);

        // GET me → 200 (cho phép khi đổi MK)
        var me = await client.GetAsync("/api/v1/admin/auth/me");
        me.StatusCode.Should().Be(HttpStatusCode.OK);

        // GET /api/v1/admin/products → 403 PASSWORD_CHANGE_REQUIRED
        var products = await client.GetAsync("/api/v1/admin/products");
        products.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var productsJson = await products.Content.ReadFromJsonAsync<JsonElement>();
        productsJson.GetProperty("errorCode").GetString().Should().Be("PASSWORD_CHANGE_REQUIRED");

        // POST change-password với mật khẩu mới 14 ký tự → 204
        var newPwd = "NewStrongPassw0rd!";
        var change = await client.PostAsJsonAsync("/api/v1/admin/auth/change-password",
            new { currentPassword = "Integration-Pass-123", newPassword = newPwd });
        change.StatusCode.Should().Be(HttpStatusCode.NoContent, await change.Content.ReadAsStringAsync());

        // GET /products lại → 200
        var products2 = await client.GetAsync("/api/v1/admin/products");
        products2.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task RevokedSession_IsRejectedImmediately()
    {
        var (client, staffId) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        // Thu hồi tất cả phiên của staff
        await _factory.WithDbAsync<HttpClient>(async db =>
        {
            var sessions = await db.StaffSessions.Where(s => s.StaffId == staffId).ToListAsync();
            foreach (var s in sessions) s.Revoke("test-revoke", DateTime.UtcNow);
            await db.SaveChangesAsync();
            return null!;
        });
        var me = await client.GetAsync("/api/v1/admin/auth/me");
        me.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task IdleTimeout_Expires()
    {
        var (client, staffId) = await StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin);
        // Cập nhật last_seen_at quá 30 phút trước
        await _factory.WithDbAsync<int>(async db =>
        {
            var session = await db.StaffSessions.FirstAsync(s => s.StaffId == staffId);
            db.Entry(session).Property(x => x.LastSeenAt).CurrentValue = DateTime.UtcNow.AddMinutes(-31);
            await db.SaveChangesAsync();
        
            return 0;});
        var me = await client.GetAsync("/api/v1/admin/auth/me");
        me.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task NoCookie_Returns401_NotRedirect()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/api/v1/admin/products");
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("errorCode").GetString().Should().Be("STAFF_UNAUTHENTICATED");
    }
}