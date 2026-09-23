# TASK-04 — JwtAuthService: ValidateJwt nghiêm ngặt + ValidateExpiredJwt

| | |
|---|---|
| **Mức độ** | 🔴 CRITICAL |
| **Nhóm** | Auth |
| **Phụ thuộc** | TASK-02 |
| **Ước lượng** | 1 giờ |

> ⚠️ **TASK-04 → 05 → 06 → 07 là MỘT CỤM.** Dừng giữa chừng sẽ làm người dùng bị đăng xuất sau 15 phút. Chỉ bắt đầu khi có đủ thời gian làm hết cụm.

---

## 1. Vấn đề

`backend/Infrastructure/Services/JwtAuthService.cs`:

```csharp
ValidateLifetime = false, // check manually for refresh window     ← dòng 126
...
if (DateTime.UtcNow > jwt.IssuedAt.AddMinutes(TokenExpiryMinutes).AddDays(RefreshWindowDays))
    return null;                                                   ← dòng 133-134
```

Hệ quả:
- Access token thiết kế sống **15 phút** thực tế được chấp nhận **30 ngày + 15 phút**.
- Admin token (1 ngày) cũng bị kéo dài thành 30 ngày (`AdminAuthFilter` dùng chung `ValidateJwt`).
- Kẻ tấn công trộm được access token dùng được 30 ngày, hoặc liên tục gọi `/auth/refresh` để gia hạn vô hạn mà **không cần refresh token hợp lệ**.

Ngoài ra `GenerateRefreshToken()` trả Base64 chuẩn (chứa `+`, `/`, `=`) — không an toàn khi đặt vào cookie/URL.

---

## 2. File bị ảnh hưởng

| File | Thay đổi |
|---|---|
| `backend/Domain/Common/Constants.cs` | Thêm 3 hằng số |
| `backend/Application/Interfaces/Services/IAuthenticationService.cs` | Thêm 2 method |
| `backend/Infrastructure/Services/JwtAuthService.cs` | Refactor validate + hash refresh token |

**Chưa động tới `AuthController.cs`** — việc đó thuộc TASK-06.

---

## 3. Các bước thực hiện

### Bước 3.1 — `Domain/Common/Constants.cs`

**GHI ĐÈ TOÀN BỘ FILE**:

```csharp
namespace Domain.Common;

public static class Constants
{
    public const string TidClaimType = "tid";

    // ── Auth token lifetimes ───────────────────────────────────────────────
    /// <summary>Access token (JWT) sống ngắn — luôn được enforce bởi ValidateLifetime.</summary>
    public const int AccessTokenLifetimeMinutes = 15;

    /// <summary>Admin access token sống 1 ngày.</summary>
    public const int AdminAccessTokenLifetimeHours = 24;

    /// <summary>Refresh token sống 30 ngày, lưu hash trong DB, xoay vòng mỗi lần dùng.</summary>
    public const int RefreshTokenLifetimeDays = 30;
}
```

### Bước 3.2 — `Application/Interfaces/Services/IAuthenticationService.cs`

**GHI ĐÈ TOÀN BỘ FILE**:

```csharp
namespace Application.Interfaces.Services;

using Application.DTOs;

public interface IAuthenticationService
{
    Task<OAuthValidationResult> ValidateOAuthTokenAsync(string provider, string token, CancellationToken ct = default);

    string GenerateJwt(Guid travelerId, string? email, bool isRegistered);
    string GenerateAdminJwt(Guid adminId, string username);

    /// <summary>
    /// Xác thực access token cho MỌI request thông thường.
    /// Hạn sử dụng LUÔN được kiểm tra — token hết hạn trả về null.
    /// </summary>
    JwtValidationResult? ValidateJwt(string token);

    /// <summary>
    /// Xác thực chữ ký / issuer / audience NHƯNG BỎ QUA hạn sử dụng.
    /// CHỈ được dùng trong luồng POST /auth/refresh để đọc danh tính từ
    /// access token đã hết hạn. TUYỆT ĐỐI không dùng ở nơi khác.
    /// </summary>
    JwtValidationResult? ValidateExpiredJwt(string token);

    /// <summary>Sinh refresh token thô (base64url, 64 byte ngẫu nhiên). Chỉ gửi cho client, KHÔNG lưu DB.</summary>
    string GenerateRefreshToken();

    /// <summary>Băm SHA-256 refresh token thô. ĐÂY là giá trị được lưu vào DB.</summary>
    string HashRefreshToken(string rawToken);

    string HashPassword(string password);
    bool VerifyPassword(string password, string passwordHash);
}
```

### Bước 3.3 — `Infrastructure/Services/JwtAuthService.cs`

#### 3.3a — Hằng số (dòng 17–21)

**BEFORE**:
```csharp
    private const string TravelerIdClaim = Domain.Common.Constants.TidClaimType;
    private const string IsRegisteredClaim = "reg";
    private const string RoleClaim = "role";
    private const int TokenExpiryMinutes = 15;
    private const int RefreshWindowDays = 30;
```

**AFTER**:
```csharp
    private const string TravelerIdClaim = Domain.Common.Constants.TidClaimType;
    private const string IsRegisteredClaim = "reg";
    private const string RoleClaim = "role";
    private const int TokenExpiryMinutes = Domain.Common.Constants.AccessTokenLifetimeMinutes;
```

> `RefreshWindowDays` bị **xoá hoàn toàn**. Nếu còn chỗ nào tham chiếu, build sẽ báo lỗi — đó là điều ta muốn.

#### 3.3b — `GenerateRefreshToken` (dòng 78–84)

**BEFORE**:
```csharp
    public string GenerateRefreshToken()
    {
        var randomNumber = new byte[32];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }
```

**AFTER**:
```csharp
    public string GenerateRefreshToken()
    {
        // 64 byte entropy, mã hoá base64url để an toàn khi đặt vào cookie/URL
        var randomBytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(randomBytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    public string HashRefreshToken(string rawToken)
    {
        var bytes = System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(bytes); // 64 ký tự hex, in hoa
    }
```

> `Encoding` đã được `using System.Text;` ở dòng 4 — không cần thêm using.

#### 3.3c — `GenerateAdminJwt` (dòng 104)

**BEFORE**:
```csharp
            expires: DateTime.UtcNow.AddDays(1), // Admins get 1 day token
```

**AFTER**:
```csharp
            expires: DateTime.UtcNow.AddHours(Domain.Common.Constants.AdminAccessTokenLifetimeHours),
```

#### 3.3d — `ValidateJwt` → tách thành 3 method (dòng 110–150)

**BEFORE** (toàn bộ method `ValidateJwt`, từ dòng 110 tới dòng 150):
```csharp
    public JwtValidationResult? ValidateJwt(string token)
    {
        try
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
            var handler = new JwtSecurityTokenHandler();

            var parameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidateIssuer = true,
                ValidIssuer = "vitale.vn",
                ValidateAudience = true,
                ValidAudience = "app.vitale.vn",
                ClockSkew = TimeSpan.FromMinutes(1),
                ValidateLifetime = false, // check manually for refresh window
            };

            var principal = handler.ValidateToken(token, parameters, out var validated);
            var jwt = (JwtSecurityToken)validated;

            // Token beyond refresh window is truly expired
            if (DateTime.UtcNow > jwt.IssuedAt.AddMinutes(TokenExpiryMinutes).AddDays(RefreshWindowDays))
                return null;

            var travelerId = Guid.Parse(jwt.Claims.First(c => c.Type == TravelerIdClaim).Value);
            var emailOrUsername = jwt.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Email)?.Value 
                                  ?? jwt.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Name)?.Value
                                  ?? principal.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value;
            var isRegistered = bool.Parse(jwt.Claims.FirstOrDefault(c => c.Type == IsRegisteredClaim)?.Value ?? "false");
            var role = jwt.Claims.FirstOrDefault(c => c.Type == RoleClaim)?.Value ?? "Traveler";

            return new JwtValidationResult(travelerId, emailOrUsername, isRegistered, role, jwt.IssuedAt);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "JWT validation failed");
            return null;
        }
    }
```

**AFTER** (thay đúng khối trên bằng khối dưới):
```csharp
    /// <summary>
    /// Xác thực access token cho request thông thường — LUÔN kiểm tra hạn.
    /// </summary>
    public JwtValidationResult? ValidateJwt(string token)
        => ValidateInternal(token, validateLifetime: true);

    /// <summary>
    /// CHỈ dùng trong luồng POST /auth/refresh: đọc danh tính từ access token đã hết hạn.
    /// Chữ ký / issuer / audience vẫn được kiểm tra đầy đủ; chỉ bỏ qua thời hạn.
    /// Quyền cấp token mới KHÔNG dựa vào method này mà dựa vào refresh token hợp lệ trong DB.
    /// </summary>
    public JwtValidationResult? ValidateExpiredJwt(string token)
        => ValidateInternal(token, validateLifetime: false);

    private JwtValidationResult? ValidateInternal(string token, bool validateLifetime)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        try
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
            var handler = new JwtSecurityTokenHandler();

            var parameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidateIssuer = true,
                ValidIssuer = "vitale.vn",
                ValidateAudience = true,
                ValidAudience = "app.vitale.vn",
                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                ClockSkew = TimeSpan.FromMinutes(1),
                ValidateLifetime = validateLifetime,
            };

            var principal = handler.ValidateToken(token, parameters, out var validated);
            var jwt = (JwtSecurityToken)validated;

            var tidClaim = jwt.Claims.FirstOrDefault(c => c.Type == TravelerIdClaim)?.Value;
            if (!Guid.TryParse(tidClaim, out var travelerId))
            {
                _logger.LogDebug("JWT missing or malformed '{Claim}' claim", TravelerIdClaim);
                return null;
            }

            var emailOrUsername = jwt.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Email)?.Value
                                  ?? jwt.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Name)?.Value
                                  ?? principal.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value;
            var isRegistered = bool.TryParse(
                jwt.Claims.FirstOrDefault(c => c.Type == IsRegisteredClaim)?.Value, out var reg) && reg;
            var role = jwt.Claims.FirstOrDefault(c => c.Type == RoleClaim)?.Value ?? "Traveler";

            return new JwtValidationResult(travelerId, emailOrUsername, isRegistered, role, jwt.IssuedAt);
        }
        catch (SecurityTokenExpiredException)
        {
            // Trường hợp bình thường khi access token hết hạn — không log Error
            _logger.LogDebug("JWT expired");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "JWT validation failed");
            return null;
        }
    }
```

> `ValidAlgorithms` chặn tấn công đổi thuật toán (alg confusion). `SecurityAlgorithms` và `SecurityTokenExpiredException` nằm trong `Microsoft.IdentityModel.Tokens` — đã `using` ở dòng 6.

> `Guid.Parse(...First(...))` cũ sẽ ném `InvalidOperationException` nếu thiếu claim; bản mới dùng `TryParse` trả `null` sạch sẽ.

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Dùng `ValidateExpiredJwt` ở `AdminAuthFilter` | Lỗ hổng quay lại y như cũ | `AdminAuthFilter` **phải** giữ `ValidateJwt` |
| Quên xoá `RefreshWindowDays` | Không gì đổi, lỗ hổng còn nguyên | Build sẽ báo nếu còn tham chiếu; grep lại |
| Đổi `TokenExpiryMinutes` thành số khác 15 | Lệch với cookie `Expires` và `expiresAt` trong response | Giữ đúng 15 |
| Sửa `Program.cs` phần `AddJwtBearer` | Không cần — chỗ đó **đã** `ValidateLifetime = true` mặc định | Không đụng vào |
| `HashRefreshToken` trả Base64 thay vì Hex | Lệch với độ dài cột DB (64) ở TASK-05 | Dùng `Convert.ToHexString` |

### ⚠️ Hành vi thay đổi có chủ đích

1. **Admin sẽ phải đăng nhập lại sau 24 giờ** (trước đây là 30 ngày). Đây là hành vi đúng — báo team admin trước.
2. **Sau TASK-04, `/auth/refresh` sẽ hỏng** vì nó còn gọi `ValidateJwt` trên token hết hạn. **TASK-06 sẽ sửa.** Đây là lý do 04→07 phải làm liền mạch.

---

## 5. Rollback

```powershell
git checkout -- backend/Domain/Common/Constants.cs `
                backend/Application/Interfaces/Services/IAuthenticationService.cs `
                backend/Infrastructure/Services/JwtAuthService.cs
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Build

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet build backend.slnx
# → 0 Error(s)

Select-String -Path Infrastructure\Services\JwtAuthService.cs -Pattern "RefreshWindowDays"
# → phải RỖNG

Select-String -Path WebApi\Middleware\AdminAuthFilter.cs -Pattern "ValidateExpiredJwt"
# → phải RỖNG (admin filter KHÔNG được dùng method này)
```

### 6.2 Unit test mới (BẮT BUỘC tạo)

Tạo file `backend/Domain.Tests/Services/JwtAuthServiceTests.cs`:

```csharp
using Application.Interfaces.Services;
using Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace Domain.Tests.Services;

public class JwtAuthServiceTests : IDisposable
{
    private const string Secret = "unit-test-jwt-secret-at-least-32-bytes-long-aaaaaa";

    public JwtAuthServiceTests() => Environment.SetEnvironmentVariable("JWT_SECRET", Secret);
    public void Dispose()  => Environment.SetEnvironmentVariable("JWT_SECRET", null);

    private static JwtAuthService Sut() => new(NullLogger<JwtAuthService>.Instance);

    [Fact]
    public void ValidateJwt_ReturnsResult_ForFreshToken()
    {
        var sut = Sut();
        var id = Guid.NewGuid();
        var token = sut.GenerateJwt(id, "a@b.com", true);

        var result = sut.ValidateJwt(token);

        Assert.NotNull(result);
        Assert.Equal(id, result!.Id);
        Assert.True(result.IsRegistered);
        Assert.Equal("Traveler", result.Role);
    }

    [Fact]
    public void ValidateJwt_ReturnsNull_ForTamperedSignature()
    {
        var sut = Sut();
        var token = sut.GenerateJwt(Guid.NewGuid(), "a@b.com", true);
        var tampered = token[..^4] + "AAAA";

        Assert.Null(sut.ValidateJwt(tampered));
    }

    [Fact]
    public void ValidateJwt_ReturnsNull_ForGarbage()
    {
        var sut = Sut();
        Assert.Null(sut.ValidateJwt("not-a-jwt"));
        Assert.Null(sut.ValidateJwt(""));
    }

    [Fact]
    public void GenerateRefreshToken_IsUrlSafe_AndUnique()
    {
        var sut = Sut();
        var a = sut.GenerateRefreshToken();
        var b = sut.GenerateRefreshToken();

        Assert.NotEqual(a, b);
        Assert.DoesNotContain('+', a);
        Assert.DoesNotContain('/', a);
        Assert.DoesNotContain('=', a);
        Assert.True(a.Length >= 80);
    }

    [Fact]
    public void HashRefreshToken_IsDeterministic_And64HexChars()
    {
        var sut = Sut();
        var raw = sut.GenerateRefreshToken();

        var h1 = sut.HashRefreshToken(raw);
        var h2 = sut.HashRefreshToken(raw);

        Assert.Equal(h1, h2);
        Assert.Equal(64, h1.Length);
        Assert.Matches("^[0-9A-F]{64}$", h1);
        Assert.NotEqual(raw, h1);
    }
}
```

Chạy:
```powershell
dotnet test Domain.Tests/Domain.Tests.csproj --filter "FullyQualifiedName~JwtAuthServiceTests"
# → Passed! 5 passed, 0 failed
```

### 6.3 Kiểm chứng hạn sử dụng được enforce (thủ công)

Không thể chờ 15 phút trong test. Cách kiểm tra:
1. Đăng nhập, copy access token từ response.
2. Dán vào https://jwt.io, xác nhận `exp - iat == 900` (15 phút).
3. Sửa tạm `AccessTokenLifetimeMinutes` = `-1` trong `Constants.cs`, build, chạy `ValidateJwt` trên token vừa sinh → **phải trả `null`**.
4. **Trả `AccessTokenLifetimeMinutes` về `15`**, build lại.

---

## 7. Commit

```
fix(auth): enforce JWT lifetime and split out expired-token validation

ValidateJwt ran with ValidateLifetime = false and manually allowed
IssuedAt + 15min + 30 days, so any stolen access token stayed usable for
30 days and admin tokens (1 day by design) were extended to 30 days too.

- ValidateJwt now always validates lifetime
- New ValidateExpiredJwt, used ONLY by the refresh flow
- Pin ValidAlgorithms to HS256 (blocks alg-confusion)
- Refresh tokens are now 64 random bytes, base64url encoded
- Add HashRefreshToken (SHA-256 hex) for DB-side storage
- Centralise token lifetimes in Domain.Common.Constants

Refs: CRITICAL-1
```
