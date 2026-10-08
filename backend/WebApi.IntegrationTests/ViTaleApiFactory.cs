using Application.Interfaces.Services;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;

namespace WebApi.IntegrationTests;

/// <summary>
/// Dựng API thật trong bộ nhớ, trỏ vào một container PostgreSQL riêng.
/// Không đụng tới DB dev, không cần docker-compose đang chạy.
/// </summary>
public class ViTaleApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder()
        .WithImage("postgis/postgis:16-3.4-alpine")
        .WithDatabase("vitale_integration")
        .WithUsername("postgres")
        .WithPassword("integration_test_password")
        .WithCleanUp(true)
        .Build();

    public async Task InitializeAsync()
    {
        await _db.StartAsync();

        // Program.cs đọc cấu hình từ biến môi trường và RequireEnvVar sẽ
        // ném lỗi nếu thiếu — phải đặt TRƯỚC khi host được dựng (host dựng
        // lười ở lần CreateClient/Services đầu tiên).
        Environment.SetEnvironmentVariable("DB_CONNECTION_STRING", _db.GetConnectionString());
        Environment.SetEnvironmentVariable("JWT_SECRET", "integration-test-jwt-secret-at-least-32-chars");
        Environment.SetEnvironmentVariable("DOLL_TOKEN_HMAC_SECRET", "integration-test-hmac-secret-at-least-32-chars");
        // V04: STAFF_SECRET_KEY — 32 byte base64 cố định cho test.
        Environment.SetEnvironmentVariable("STAFF_SECRET_KEY",
            Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray()));
        Environment.SetEnvironmentVariable("GROQ_API_KEYS", "dummy-key-not-called-in-tests");
        Environment.SetEnvironmentVariable("RUN_MIGRATIONS_ON_STARTUP", "true");
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
        Environment.SetEnvironmentVariable("TRUSTED_PROXIES", "");
        // F-RATELIMIT-TEST: test container dùng 1 IP cho cả collection ⇒ >5 login/phút ⇒ 429.
        // Tắt chỉ path auth/claim; RequestsTests.RateLimit_SixthRequestWithinTenMinutes vẫn cần bật.
        Environment.SetEnvironmentVariable("RATE_LIMIT_DISABLED", "/api/v1/auth/login,/api/v1/auth/register,/api/v1/me/dolls/claim");
        // R2StorageService (singleton của AdminController) ném lỗi nếu thiếu key ⇒ mọi endpoint
        // admin trả 500 (F-037). Giá trị giả — không bao giờ gọi R2 thật trong test.
        Environment.SetEnvironmentVariable("CLOUDFLARE_R2_ACCESS_KEY", "integration-test-dummy");
        Environment.SetEnvironmentVariable("CLOUDFLARE_R2_SECRET_KEY", "integration-test-dummy");
        Environment.SetEnvironmentVariable("CLOUDFLARE_R2_ENDPOINT", "http://127.0.0.1:9");
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        // Đăng ký thật tra DNS MX của domain email — phụ thuộc mạng và
        // example.com không có MX hợp lệ. Thay bằng bản giả chỉ kiểm tra định dạng.
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailValidationService>();
            services.AddSingleton<IEmailValidationService, AcceptAllEmailValidation>();

            // V32: mock segmenter để test không cần container thật. Mặc định trả input
            // (giống graceful fallback). Các test muốn assert "segmenter đã chạy" thì
            // dùng factory.WithWebHostBuilder(...) để override.
            services.RemoveAll<IChatTextSegmenter>();
            services.AddSingleton<IChatTextSegmenter, NoopChatTextSegmenter>();
        });
    }

    /// <summary>Chạy một thao tác trên DbContext của DB test (scope được giải phóng đúng cách).</summary>
    public async Task<T> WithDbAsync<T>(Func<ApplicationDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await action(db);
    }

    /// <summary>HttpClient giữ cookie giữa các request — cần cho luồng auth.</summary>
    public HttpClient CreateCookieClient() =>
        CreateDefaultClient(new CookieHandler());

    private sealed class AcceptAllEmailValidation : IEmailValidationService
    {
        public bool IsValidEmailFormat(string email) => email.Contains('@');
        public Task<bool> IsValidEmailDomainAsync(string email, CancellationToken ct = default) => Task.FromResult(true);
    }

    /// <summary>V32: mock segmenter — trả input không đổi (no-op). Test muốn verify
    /// segmenter được gọi thì dùng factory.WithWebHostBuilder(...).</summary>
    private sealed class NoopChatTextSegmenter : IChatTextSegmenter
    {
        public Task<string> SegmentAsync(string text, CancellationToken ct) =>
            Task.FromResult(text ?? string.Empty);
    }

    private sealed class CookieHandler : DelegatingHandler
    {
        private readonly System.Net.CookieContainer _cookies = new();

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken ct)
        {
            var uri = request.RequestUri!;
            var header = _cookies.GetCookieHeader(uri);
            if (!string.IsNullOrEmpty(header))
                request.Headers.Add("Cookie", header);

            var response = await base.SendAsync(request, ct);

            if (response.Headers.TryGetValues("Set-Cookie", out var setCookies))
                foreach (var c in setCookies)
                    try { _cookies.SetCookies(uri, c); } catch { /* bỏ qua cookie sai định dạng */ }

            return response;
        }
    }
}

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ViTaleApiFactory>;
