using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace WebApi.IntegrationTests;

/// <summary>Hồi quy cho TASK-04/05/06 (xoay vòng refresh token) ở tầng HTTP thật.</summary>
[Collection("api")]
public class AuthFlowTests
{
    private readonly ViTaleApiFactory _factory;
    public AuthFlowTests(ViTaleApiFactory factory) => _factory = factory;

    private sealed record Account(string email, string password, string fullName);

    private static Account NewAccount(string tag) => new(
        $"itest-{tag}-{Guid.NewGuid():N}@example.com",
        "IntegrationTest123!",
        "Integration Test");

    /// <summary>
    /// Đăng ký + (nếu cần) xác minh email qua endpoint thật — login từ chối email
    /// chưa xác minh. Token lấy từ DB test vì email chỉ được "gửi giả".
    /// </summary>
    private async Task RegisterVerifiedAsync(HttpClient client, Account account)
    {
        var register = await client.PostAsJsonAsync("/api/v1/auth/register", account);
        register.StatusCode.Should().Be(HttpStatusCode.OK);

        // V4-26: DB chỉ giữ SHA-256 của token ⇒ sinh token gốc mới (như thư "gửi lại xác minh") để bấm link.
        var (verified, token) = await _factory.WithDbAsync(async db =>
        {
            var a = await db.PassportAccounts.SingleAsync(x => x.Email == account.email);
            var raw = a.GenerateEmailVerificationToken();
            await db.SaveChangesAsync();
            return (a.IsEmailVerified, raw);
        });

        verified.Should().BeFalse("tài khoản mới phải chờ xác minh email (F-032)");
        {
            var verify = await client.GetAsync($"/api/v1/auth/verify-email?token={token}");
            verify.StatusCode.Should().Be(HttpStatusCode.OK, "verify-email trả: {0}", await verify.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task Register_Then_Login_SetsBothAuthCookies()
    {
        var client = _factory.CreateCookieClient();
        var account = NewAccount("login");
        await RegisterVerifiedAsync(client, account);

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", account);
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        // V4-24 (L1): JWT chỉ ở cookie HttpOnly — body không có khoá jwt/token.
        var body = await login.Content.ReadFromJsonAsync<JsonElement>();
        body.TryGetProperty("jwt", out _).Should().BeFalse();
        body.TryGetProperty("token", out _).Should().BeFalse();

        var cookies = login.Headers.GetValues("Set-Cookie").ToList();
        cookies.Should().Contain(c => c.StartsWith("vitale_jwt="));
        cookies.Should().Contain(c => c.StartsWith("vitale_refresh_token="));
        cookies.Where(c => c.StartsWith("vitale_jwt=") || c.StartsWith("vitale_refresh_token="))
            .Should().OnlyContain(c => c.Contains("httponly", StringComparison.OrdinalIgnoreCase),
                "cả hai cookie auth phải HttpOnly để JavaScript không đọc được");
    }

    [Fact]
    public async Task Login_IsRejected_UntilEmailIsVerified()
    {
        var client = _factory.CreateCookieClient();
        var account = NewAccount("unverified");

        var register = await client.PostAsJsonAsync("/api/v1/auth/register", account);
        register.StatusCode.Should().Be(HttpStatusCode.OK);

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", account);
        login.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            "không được đăng nhập bằng email chưa xác minh — nếu không ai cũng đăng ký được bằng email người khác");
        login.Headers.TryGetValues("Set-Cookie", out var cookies);
        (cookies ?? []).Should().NotContain(c => c.StartsWith("vitale_jwt="));
    }

    [Fact]
    public async Task Refresh_RotatesTheRefreshToken()
    {
        var client = _factory.CreateCookieClient();
        var account = NewAccount("rotate");
        await RegisterVerifiedAsync(client, account);
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", account);
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        var firstRefreshCookie = login.Headers.GetValues("Set-Cookie")
            .First(c => c.StartsWith("vitale_refresh_token="));

        var refresh = await client.PostAsync("/api/v1/auth/refresh", null);
        refresh.StatusCode.Should().Be(HttpStatusCode.OK);
        (await refresh.Content.ReadFromJsonAsync<JsonElement>()).TryGetProperty("token", out _)
            .Should().BeFalse("V4-24 (L1): refresh không trả JWT trong body");

        var secondRefreshCookie = refresh.Headers.GetValues("Set-Cookie")
            .First(c => c.StartsWith("vitale_refresh_token="));

        secondRefreshCookie.Should().NotBe(firstRefreshCookie,
            "mỗi lần refresh phải cấp refresh token MỚI (rotation)");
    }

    [Fact]
    public async Task Logout_RevokesTheSession()
    {
        var client = _factory.CreateCookieClient();
        var account = NewAccount("logout");
        await RegisterVerifiedAsync(client, account);
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", account);
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        // Giữ lại refresh token trước khi logout xoá cookie khỏi jar.
        var refreshCookie = login.Headers.GetValues("Set-Cookie")
            .First(c => c.StartsWith("vitale_refresh_token="))
            .Split(';')[0];

        var logout = await client.PostAsync("/api/v1/auth/logout", null);
        logout.StatusCode.Should().Be(HttpStatusCode.OK);

        // Gửi LẠI token cũ bằng tay: nếu server chỉ xoá cookie mà không thu hồi,
        // request này sẽ thành công.
        var replay = _factory.CreateClient();
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        req.Headers.Add("Cookie", refreshCookie);
        var afterLogout = await replay.SendAsync(req);
        afterLogout.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            "refresh token phải bị thu hồi phía server, không chỉ xoá cookie");
    }

    [Fact]
    public async Task ResetPassword_RevokesAllSessions()
    {
        var client = _factory.CreateCookieClient();
        var account = NewAccount("reset");
        await RegisterVerifiedAsync(client, account);
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", account);
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var refreshCookie = login.Headers.GetValues("Set-Cookie")
            .First(c => c.StartsWith("vitale_refresh_token="))
            .Split(';')[0];

        // Sinh token thẳng trong DB như forgot-password làm: endpoint đó giới hạn 5 lần/10 phút/IP,
        // dùng chung bộ đếm với LoadHardeningTests (cùng IP test) ⇒ 429 khi chạy cả bộ.
        var token = await _factory.WithDbAsync(async db =>
        {
            var a = await db.PassportAccounts.SingleAsync(x => x.Email == account.email);
            var raw = a.GeneratePasswordResetToken(); // V4-26: token gốc (DB giữ SHA-256)
            await db.SaveChangesAsync();
            return raw;
        });

        const string newPassword = "IntegrationTest456!";
        var reset = await client.PostAsJsonAsync("/api/v1/auth/reset-password", new { token, newPassword });
        reset.StatusCode.Should().Be(HttpStatusCode.OK, "reset-password trả: {0}", await reset.Content.ReadAsStringAsync());

        var replay = _factory.CreateClient();
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        req.Headers.Add("Cookie", refreshCookie);
        var afterReset = await replay.SendAsync(req);
        afterReset.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            "đặt lại mật khẩu phải thu hồi mọi phiên cũ (S4)");

        var relogin = await _factory.CreateCookieClient().PostAsJsonAsync("/api/v1/auth/login",
            account with { password = newPassword });
        relogin.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Register_DisposableEmail_Returns400_AUTH_EMAIL_INVALID()
    {
        // Host riêng dùng bộ kiểm email THẬT (factory mặc định nhận mọi email có '@').
        using var host = _factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<Application.Interfaces.Services.IEmailValidationService>();
            s.AddSingleton<Application.Interfaces.Services.IEmailValidationService, Infrastructure.Services.EmailValidationService>();
        }));

        var res = await host.CreateClient().PostAsJsonAsync("/api/v1/auth/register",
            new Account($"itest-{Guid.NewGuid():N}@mailinator.com", "IntegrationTest123!", "Integration Test"));

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var json = System.Text.Json.JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("errorCode").GetString().Should().Be("AUTH_EMAIL_INVALID");
    }

    [Fact]
    public async Task Profile_ReturnsAnonymous_WithoutLogin()
    {
        var client = _factory.CreateCookieClient();

        var res = await client.GetAsync("/api/v1/auth/profile");

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = System.Text.Json.JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("isRegistered").GetBoolean().Should().BeFalse();
    }
}
