# TASK-19 — Xoá boilerplate `UnitTest1` + dựng Integration Test thật

| | |
|---|---|
| **Mức độ** | 🟢 LOW (nhưng giá trị cao) |
| **Nhóm** | Test |
| **Phụ thuộc** | TASK-09, TASK-17 |
| **Ước lượng** | 2 giờ |

---

## 1. Vấn đề

Hai file boilerplate do `dotnet new xunit` sinh ra vẫn còn nguyên:

`backend/Domain.Tests/UnitTest1.cs` và `backend/WebApi.IntegrationTests/UnitTest1.cs`:
```csharp
public class UnitTest1
{
    [Fact]
    public void Test1() { }
}
```

Test rỗng **luôn pass**, làm số liệu "test đã chạy" trông đẹp mà không kiểm chứng gì. Dự án `WebApi.IntegrationTests` **chưa có một integration test thật nào** — không có `WebApplicationFactory`, coverage thực tế = 0%.

`Program.cs` dòng 363 đã có `public partial class Program { }` để `WebApplicationFactory` dùng được — hạ tầng có sẵn, chỉ thiếu test.

---

## 2. File bị ảnh hưởng

| File | Thay đổi |
|---|---|
| `backend/Domain.Tests/UnitTest1.cs` | **XOÁ** |
| `backend/WebApi.IntegrationTests/UnitTest1.cs` | **XOÁ** |
| `backend/WebApi.IntegrationTests/WebApi.IntegrationTests.csproj` | Thêm 3 package |
| `backend/WebApi.IntegrationTests/ViTaleApiFactory.cs` | **TẠO MỚI** |
| `backend/WebApi.IntegrationTests/HealthEndpointTests.cs` | **TẠO MỚI** |
| `backend/WebApi.IntegrationTests/AuthFlowTests.cs` | **TẠO MỚI** |
| `backend/WebApi.IntegrationTests/ErrorHandlingTests.cs` | **TẠO MỚI** |

---

## 3. Các bước thực hiện

### Bước 3.1 — Xoá boilerplate

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
Remove-Item Domain.Tests\UnitTest1.cs
Remove-Item WebApi.IntegrationTests\UnitTest1.cs
```

### Bước 3.2 — Thêm package

**BEFORE** (`WebApi.IntegrationTests.csproj`):
```xml
  <ItemGroup>
    <PackageReference Include="coverlet.collector" Version="6.0.4" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
  </ItemGroup>
```
**AFTER**:
```xml
  <ItemGroup>
    <PackageReference Include="coverlet.collector" Version="6.0.4" />
    <PackageReference Include="FluentAssertions" Version="7.0.0" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.9" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="Testcontainers.PostgreSql" Version="4.1.0" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
  </ItemGroup>
```

Thêm global using:
```xml
  <ItemGroup>
    <Using Include="Xunit" />
    <Using Include="FluentAssertions" />
  </ItemGroup>
```

> `Microsoft.AspNetCore.Mvc.Testing` **10.0.9** để khớp với các package ASP.NET Core khác trong `WebApi.csproj`.
> ⚠️ `FluentAssertions` ghim **7.0.0** — xem cảnh báo giấy phép ở TASK-18.

### Bước 3.3 — TẠO `WebApi.IntegrationTests/ViTaleApiFactory.cs`

```csharp
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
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
        // ném lỗi nếu thiếu — phải đặt TRƯỚC khi host được dựng.
        Environment.SetEnvironmentVariable("DB_CONNECTION_STRING", _db.GetConnectionString());
        Environment.SetEnvironmentVariable("JWT_SECRET", "integration-test-jwt-secret-at-least-32-chars");
        Environment.SetEnvironmentVariable("DOLL_TOKEN_HMAC_SECRET", "integration-test-hmac-secret-at-least-32-chars");
        Environment.SetEnvironmentVariable("GROQ_API_KEYS", "dummy-key-not-called-in-tests");
        Environment.SetEnvironmentVariable("RUN_MIGRATIONS_ON_STARTUP", "true");
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
        Environment.SetEnvironmentVariable("TRUSTED_PROXIES", "");
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
    }

    /// <summary>Mở DbContext trỏ vào DB của test để dựng dữ liệu hoặc kiểm tra kết quả.</summary>
    public ApplicationDbContext CreateDbContext()
    {
        var scope = Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    }

    /// <summary>HttpClient giữ cookie giữa các request — cần cho luồng auth.</summary>
    public HttpClient CreateCookieClient() =>
        CreateDefaultClient(new CookieHandler());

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
```

### Bước 3.4 — TẠO `WebApi.IntegrationTests/HealthEndpointTests.cs`

```csharp
using System.Net;

namespace WebApi.IntegrationTests;

[Collection("api")]
public class HealthEndpointTests
{
    private readonly ViTaleApiFactory _factory;
    public HealthEndpointTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Health_Returns200()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/health");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Collections_Returns200_AndJsonArray()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/api/v1/collections");

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await res.Content.ReadAsStringAsync();
        body.TrimStart().Should().StartWith("[");
    }

    [Fact]
    public async Task SecurityHeaders_ArePresent()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/api/v1/collections");

        res.Headers.GetValues("X-Content-Type-Options").Should().Contain("nosniff");
        res.Headers.GetValues("X-Frame-Options").Should().Contain("DENY");
        res.Headers.GetValues("Referrer-Policy").Should().Contain("strict-origin-when-cross-origin");
    }
}
```

### Bước 3.5 — TẠO `WebApi.IntegrationTests/ErrorHandlingTests.cs`

> Đây là hồi quy cho **TASK-02** (bug exception trùng tên) ở tầng HTTP thật.

```csharp
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace WebApi.IntegrationTests;

[Collection("api")]
public class ErrorHandlingTests
{
    private readonly ViTaleApiFactory _factory;
    public ErrorHandlingTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task EmptyChatMessage_Returns400_NotServerError()
    {
        var client = _factory.CreateCookieClient();

        var res = await client.PostAsJsonAsync("/api/v1/chat/message", new { message = "" });

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest,
            "ValidationException phải ánh xạ thành 400, không phải 500");

        var json = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("errorCode").GetString().Should().Be("VALIDATION_ERROR");
    }

    [Fact]
    public async Task RefreshWithoutCookie_Returns401_NotServerError()
    {
        var client = _factory.CreateClient();

        var res = await client.PostAsync("/api/v1/auth/refresh", null);

        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var json = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("errorCode").GetString().Should().Be("UNAUTHORIZED");
    }

    [Fact]
    public async Task ErrorResponse_NeverLeaksStackTrace()
    {
        var client = _factory.CreateClient();
        var res = await client.PostAsync("/api/v1/auth/refresh", null);

        var body = await res.Content.ReadAsStringAsync();
        body.Should().NotContain("at WebApi.");
        body.Should().NotContain("System.");
        body.Should().NotContain("StackTrace");
    }
}
```

### Bước 3.6 — TẠO `WebApi.IntegrationTests/AuthFlowTests.cs`

> Hồi quy cho **TASK-04/05/06** (xoay vòng refresh token) ở tầng HTTP thật.

```csharp
using System.Net;
using System.Net.Http.Json;

namespace WebApi.IntegrationTests;

[Collection("api")]
public class AuthFlowTests
{
    private readonly ViTaleApiFactory _factory;
    public AuthFlowTests(ViTaleApiFactory factory) => _factory = factory;

    private static object NewAccount(string tag) => new
    {
        email = $"itest-{tag}-{Guid.NewGuid():N}@example.com",
        password = "IntegrationTest123",
        fullName = "Integration Test"
    };

    [Fact]
    public async Task Register_Then_Login_SetsBothAuthCookies()
    {
        var client = _factory.CreateCookieClient();
        var account = NewAccount("login");

        var register = await client.PostAsJsonAsync("/api/v1/auth/register", account);
        register.StatusCode.Should().Be(HttpStatusCode.OK);

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", account);
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        var cookies = login.Headers.GetValues("Set-Cookie").ToList();
        cookies.Should().Contain(c => c.StartsWith("vitale_jwt="));
        cookies.Should().Contain(c => c.StartsWith("vitale_refresh_token="));
        cookies.Should().Contain(c => c.Contains("HttpOnly"),
            "cả hai cookie auth phải HttpOnly để JavaScript không đọc được");
    }

    [Fact]
    public async Task Refresh_RotatesTheRefreshToken()
    {
        var client = _factory.CreateCookieClient();
        var account = NewAccount("rotate");
        await client.PostAsJsonAsync("/api/v1/auth/register", account);
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", account);

        var firstRefreshCookie = login.Headers.GetValues("Set-Cookie")
            .First(c => c.StartsWith("vitale_refresh_token="));

        var refresh = await client.PostAsync("/api/v1/auth/refresh", null);
        refresh.StatusCode.Should().Be(HttpStatusCode.OK);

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
        await client.PostAsJsonAsync("/api/v1/auth/register", account);
        await client.PostAsJsonAsync("/api/v1/auth/login", account);

        var logout = await client.PostAsync("/api/v1/auth/logout", null);
        logout.StatusCode.Should().Be(HttpStatusCode.OK);

        var afterLogout = await client.PostAsync("/api/v1/auth/refresh", null);
        afterLogout.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            "refresh token phải bị thu hồi phía server, không chỉ xoá cookie");
    }

    [Fact]
    public async Task Profile_ReturnsAnonymous_WithoutLogin()
    {
        var client = _factory.CreateCookieClient();

        var res = await client.GetAsync("/api/v1/auth/profile");

        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await res.Content.ReadAsStringAsync();
        body.Should().Contain("\"isRegistered\":false");
    }
}
```

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Đặt biến môi trường **sau** khi host được dựng | `RequireEnvVar` ném lỗi, factory crash | Đặt trong `InitializeAsync`, trước mọi `CreateClient` |
| `CreateDefaultClient()` không giữ cookie | Toàn bộ test auth fail vô lý | Dùng `CreateCookieClient()` |
| Dùng `CreateClient()` cho test auth | Không có cookie jar | Như trên |
| Quên `[Collection("api")]` | Mỗi test class dựng một container ⇒ rất chậm | Bước 3.4–3.6 |
| Test phụ thuộc thứ tự chạy | Flaky | Mỗi test tự tạo email riêng bằng `Guid` |
| Mock `IChatProvider` bị bỏ qua | Test chat thật sự gọi Groq ⇒ tốn tiền, flaky | `ErrorHandlingTests` chỉ test message rỗng — **bị chặn trước khi gọi provider** |
| `Microsoft.AspNetCore.Mvc.Testing` lệch version với ASP.NET Core | Lỗi load assembly khó hiểu | Ghim `10.0.9` |
| Xoá `public partial class Program { }` ở `Program.cs` | `WebApplicationFactory<Program>` không biên dịch được | **Không đụng** dòng 363 |

---

## 5. Rollback

```powershell
cd C:\Users\Admin\Desktop\ViTale
git checkout -- backend/WebApi.IntegrationTests backend/Domain.Tests
git clean -fd backend/WebApi.IntegrationTests
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Boilerplate đã biến mất

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
Get-ChildItem -Recurse -Filter UnitTest1.cs | Where-Object { $_.FullName -notmatch "\\(bin|obj)\\" }
# → phải RỖNG
```

### 6.2 Integration test chạy được

Cần Docker Desktop đang chạy.

```powershell
dotnet test WebApi.IntegrationTests/WebApi.IntegrationTests.csproj
# → Passed! 10 passed, 0 failed
```

### 6.3 Chạy được khi DB dev đã TẮT

```powershell
cd C:\Users\Admin\Desktop\ViTale
docker compose down
cd backend
dotnet test WebApi.IntegrationTests/WebApi.IntegrationTests.csproj
# → vẫn PASS (Testcontainers tự dựng DB riêng)
```

### 6.4 Test thực sự BẮT được lỗi (kiểm tra ngược)

Tạm hoàn tác TASK-02 (thêm lại `public class ValidationException(string message) : Exception(message);` vào cuối `ExceptionHandlingMiddleware.cs`), chạy:
```powershell
dotnet test WebApi.IntegrationTests/WebApi.IntegrationTests.csproj --filter "EmptyChatMessage"
```
KỲ VỌNG: test **FAIL** (nhận 500 thay vì 400) → chứng minh test có giá trị.
Sau đó **hoàn lại** thay đổi tạm và chạy lại → PASS.

> Bước này quan trọng: một test không bao giờ đỏ là một test vô dụng.

### 6.5 Toàn bộ solution

```powershell
dotnet test backend.slnx
# → 0 failed
```

---

## 7. Commit

```
test(api): replace the xunit boilerplate with real integration tests

Domain.Tests and WebApi.IntegrationTests still carried the generated
UnitTest1.Test1() stubs — empty [Fact]s that always pass — and
WebApi.IntegrationTests had no WebApplicationFactory or any real test, so
integration coverage was zero.

- Delete both UnitTest1.cs files
- ViTaleApiFactory boots the real app against a dedicated Testcontainers
  Postgres, with a cookie-preserving HttpClient for the auth flow
- HealthEndpointTests: health, collections, security headers
- ErrorHandlingTests: regression for the exception-type unification
  (400/401 instead of 500) and no stack-trace leakage
- AuthFlowTests: register/login cookie shape, refresh rotation, and that
  logout revokes server-side

Refs: LOW-1
```
