using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace WebApi.IntegrationTests;

/// <summary>
/// TASK-25: admin kích hoạt tài khoản (xác thực email) hộ người dùng qua
/// PATCH /api/v1/admin/accounts/{id}/verify-email.
/// Đăng nhập admin 1 lần qua static lazy, tránh rate-limit /admin/login = 5/60s.
/// </summary>
[Collection("api")]
public class AdminVerifyEmailTests
{
    private readonly ViTaleApiFactory _factory;
    public AdminVerifyEmailTests(ViTaleApiFactory factory) => _factory = factory;

    private const string AdminUsername = "admin-verify";
    private const string AdminPassword = "AdminVerifyTest123!";

    private static string? s_token;
    private static readonly SemaphoreSlim s_initLock = new(1, 1);

    private async Task<HttpClient> GetAdminClientAsync()
    {
        await s_initLock.WaitAsync();
        try
        {
            if (s_token == null)
            {
                await _factory.WithDbAsync(async db =>
                {
                    if (!await db.AdminUsers.AnyAsync(a => a.Username == AdminUsername))
                    {
                        db.AdminUsers.Add(Domain.Entities.AdminUser.Create(
                            AdminUsername,
                            AdminUsername,
                            null,
                            Domain.Enums.StaffRole.Admin,
                            BCrypt.Net.BCrypt.HashPassword(AdminPassword, 4),
                            mustChangePassword: false));
                        return await db.SaveChangesAsync();
                    }
                    return 0;
                });

                using var boot = _factory.CreateClient();
                var login = await boot.PostAsJsonAsync("/api/v1/admin/login",
                    new { username = AdminUsername, password = AdminPassword });
                login.StatusCode.Should().Be(HttpStatusCode.OK, "admin phải đăng nhập được");
                var body = await login.Content.ReadFromJsonAsync<JsonElement>();
                s_token = body.GetProperty("token").GetString()!;
            }

            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", s_token);
            return client;
        }
        finally { s_initLock.Release(); }
    }

    /// Tạo tài khoản user chưa xác thực email bằng cách gieo thẳng vào DB.
    private async Task<Guid> SeedUnverifiedUserAsync(string email)
    {
        return await _factory.WithDbAsync(async db =>
        {
            var account = Domain.Entities.PassportAccount.CreateWithEmailPassword(
                email,
                BCrypt.Net.BCrypt.HashPassword("UserTest123!", 4),
                "User Test");
            // Vừa tạo đã sinh token, nhưng IsEmailVerified = false. Đảm bảo token không null.
            account.GenerateEmailVerificationToken();
            db.PassportAccounts.Add(account);
            await db.SaveChangesAsync();
            return account.Id;
        });
    }

    [Fact]
    public async Task Unauthenticated_Returns401()
    {
        using var anon = _factory.CreateClient();
        var res = await anon.PatchAsync(
            $"/api/v1/admin/accounts/{Guid.NewGuid()}/verify-email", content: null);
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            "PATCH không có token → 401 trước khi vào controller");
    }

    [Fact]
    public async Task RegularUser_Returns403()
    {
        // Tạo user qua DB + sinh JWT non-admin qua auth service (tránh /auth/login để
        // không chạm rate limit 5/60s khi chạy chung với test khác).
        var email = $"itest-verify-{Guid.NewGuid():N}@example.com";
        var userId = await SeedUnverifiedUserAsync(email);

        // Verify email + tạo JWT non-admin trong cùng scope (auth service là scoped).
        var userJwt = await _factory.WithDbAsync(async db =>
        {
            // AuthService là scoped — tạo scope riêng trong scope WithDbAsync.
            using var inner = _factory.Services.CreateScope();
            var auth = inner.ServiceProvider.GetRequiredService<Application.Interfaces.Services.IAuthenticationService>();
            var acc = await db.PassportAccounts.SingleAsync(a => a.Id == userId);
            acc.MarkEmailVerified();
            await db.SaveChangesAsync();
            return auth.GenerateJwt(acc.Id, acc.Email, true);
        });

        using var userAuthed = _factory.CreateClient();
        userAuthed.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", userJwt);
        var res = await userAuthed.PatchAsync(
            $"/api/v1/admin/accounts/{Guid.NewGuid()}/verify-email", content: null);
        // AdminAuthFilter hiện không phân biệt 401 (thiếu/sai token) và 403 (sai role) —
        // cả hai đều trả 401 "Unauthorized Admin." (xem FINDINGS-F44).
        // Test chấp nhận cả hai: ý nghĩa bảo mật giống nhau — endpoint bị từ chối.
        ((int)res.StatusCode).Should().BeOneOf(new[] { 401, 403 },
            "JWT user thường (role != Admin) phải bị từ chối; filter hiện trả 401 vì không phân biệt role (F-044)");
    }

    [Fact]
    public async Task UnknownUser_Returns404()
    {
        var client = await GetAdminClientAsync();
        var res = await client.PatchAsync(
            $"/api/v1/admin/accounts/{Guid.NewGuid()}/verify-email", content: null);
        res.StatusCode.Should().Be(HttpStatusCode.NotFound,
            "user không tồn tại → 404");
    }

    [Fact]
    public async Task AlreadyVerified_Returns409()
    {
        var email = $"itest-already-{Guid.NewGuid():N}@example.com";
        var userId = await _factory.WithDbAsync(async db =>
        {
            var account = Domain.Entities.PassportAccount.CreateWithEmailPassword(
                email,
                BCrypt.Net.BCrypt.HashPassword("UserTest123!", 4),
                "Already Verified");
            account.MarkEmailVerified(); // đã verify sẵn
            db.PassportAccounts.Add(account);
            await db.SaveChangesAsync();
            return account.Id;
        });

        var client = await GetAdminClientAsync();
        var res = await client.PatchAsync(
            $"/api/v1/admin/accounts/{userId}/verify-email", content: null);
        res.StatusCode.Should().Be(HttpStatusCode.Conflict,
            "user đã được xác thực trước đó → 409");
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("message").GetString().Should().Be("Tài khoản đã được xác thực trước đó");
    }

    [Fact]
    public async Task Admin_VerifiesUser_Returns200_AndClearsToken()
    {
        var email = $"itest-ok-{Guid.NewGuid():N}@example.com";
        var userId = await SeedUnverifiedUserAsync(email);

        var before = await _factory.WithDbAsync(async db =>
        {
            var a = await db.PassportAccounts.SingleAsync(x => x.Id == userId);
            return new
            {
                a.IsEmailVerified,
                a.EmailVerificationToken,
                a.EmailVerificationTokenExpiresAt
            };
        });
        before.IsEmailVerified.Should().BeFalse();
        before.EmailVerificationToken.Should().NotBeNullOrEmpty();

        var client = await GetAdminClientAsync();
        var res = await client.PatchAsync(
            $"/api/v1/admin/accounts/{userId}/verify-email", content: null);
        res.StatusCode.Should().Be(HttpStatusCode.OK,
            "admin verify user chưa xác thực → 200");
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("id").GetGuid().Should().Be(userId);
        body.GetProperty("email").GetString().Should().Be(email);
        body.GetProperty("isEmailVerified").GetBoolean().Should().BeTrue();

        // Response KHÔNG được lộ token
        var hasTokenField = body.TryGetProperty("passwordHash", out _) ||
                           body.TryGetProperty("emailVerificationToken", out _) ||
                           body.TryGetProperty("passwordResetToken", out _);
        hasTokenField.Should().BeFalse("response không được lộ passwordHash/emailVerificationToken/passwordResetToken");

        // DB phải cập nhật: IsEmailVerified = true, token bị xoá
        var after = await _factory.WithDbAsync(async db =>
        {
            var a = await db.PassportAccounts.SingleAsync(x => x.Id == userId);
            return new
            {
                a.IsEmailVerified,
                a.EmailVerificationToken,
                a.EmailVerificationTokenExpiresAt
            };
        });
        after.IsEmailVerified.Should().BeTrue();
        after.EmailVerificationToken.Should().BeNull("token xác thực phải bị xoá");
        after.EmailVerificationTokenExpiresAt.Should().BeNull();

        // Sau khi admin verify, link xác thực cũ phải trả 400 (không 500)
        var oldLink = await _factory.CreateClient().GetAsync(
            $"/api/v1/auth/verify-email?token={before.EmailVerificationToken}");
        oldLink.StatusCode.Should().Be(HttpStatusCode.BadRequest,
            "link cũ trả 400 vì token đã bị xoá khỏi DB, không crash 500");
    }

    [Fact]
    public async Task NormalVerifyEmailFlow_StillWorks_AfterRefactor()
    {
        // Sanity check: refactor VerifyEmail(token) để gọi MarkEmailVerified() chung
        // không được phá luồng bấm link xác thực bình thường.
        // Không gọi /auth/login (đụng rate limit 5/60s khi chạy chung với test khác).
        var client = _factory.CreateCookieClient();
        var email = $"itest-flow-{Guid.NewGuid():N}@example.com";

        var register = await client.PostAsJsonAsync("/api/v1/auth/register",
            new { email, password = "UserTest123!", fullName = "Flow" });
        register.StatusCode.Should().Be(HttpStatusCode.OK);

        var token = await _factory.WithDbAsync(async db =>
        {
            var acc = await db.PassportAccounts.SingleAsync(a => a.Email == email);
            return acc.EmailVerificationToken;
        });
        var verify = await client.GetAsync($"/api/v1/auth/verify-email?token={token}");
        verify.StatusCode.Should().Be(HttpStatusCode.OK,
            "luồng bấm link xác thực bình thường phải hoạt động sau khi refactor");

        // DB đã cập nhật: IsEmailVerified = true, token bị xoá.
        var after = await _factory.WithDbAsync(async db =>
        {
            var acc = await db.PassportAccounts.SingleAsync(a => a.Email == email);
            return new { acc.IsEmailVerified, acc.EmailVerificationToken };
        });
        after.IsEmailVerified.Should().BeTrue();
        after.EmailVerificationToken.Should().BeNull();
    }
}