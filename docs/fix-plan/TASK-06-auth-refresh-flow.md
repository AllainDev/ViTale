# TASK-06 — AuthController: cấp / xoay vòng / thu hồi refresh token

| | |
|---|---|
| **Mức độ** | 🔴 CRITICAL |
| **Nhóm** | Auth |
| **Phụ thuộc** | TASK-04, TASK-05 |
| **Ước lượng** | 2–3 giờ |

---

## 1. Vấn đề

`backend/WebApi/Controllers/AuthController.cs` hiện tại:

| Dòng | Vấn đề |
|---|---|
| 170–171 | `/auth/refresh` đọc chính cookie `vitale_jwt` (sống 15 phút) — sau 15 phút cookie **tự biến mất**, refresh không bao giờ chạy được qua cookie |
| 176 | Dùng `ValidateJwt` → sau TASK-04 sẽ luôn trả `null` với token hết hạn ⇒ **`/auth/refresh` đang hỏng, TASK này phải sửa** |
| 190–192 | `Cookies.Delete(...)` **không truyền `Path`** ⇒ cookie `vitale_refresh_token` (Path `/api/v1/auth/refresh`) **không bị xoá** |
| 561 | Refresh token được sinh và gửi cho client nhưng **không lưu ở đâu**, server không bao giờ đối chiếu |

---

## 2. File bị ảnh hưởng

- `backend/WebApi/Controllers/AuthController.cs` — **file duy nhất**

---

## 3. Các bước thực hiện

### ⚠️ Bước 3.0 — ĐỌC TRƯỚC: xung đột tên bắt buộc phải xử lý

Class có sẵn một action tên `RefreshToken()` (dòng 167). TASK-05 vừa thêm **entity** `Domain.Entities.RefreshToken`.

Trong C#, khi một class có member tên `RefreshToken`, biểu thức `RefreshToken.Issue(...)` sẽ phân giải vào **method group** chứ không vào type ⇒ **lỗi biên dịch CS0119**.

👉 **Bắt buộc đổi tên action `RefreshToken()` thành `Refresh()`.** URL không đổi vì route nằm ở attribute `[HttpPost("auth/refresh")]`. Đã kiểm tra: không có `nameof(RefreshToken)` ở bất kỳ đâu.

---

### Bước 3.1 — Thêm hằng số cookie + field repository

**BEFORE** (dòng 14–24):
```csharp
public class AuthController : BaseController
{
    private readonly IPassportAccountRepository _accounts;
    private readonly ITravelerRepository _travelers;
    private readonly Application.Interfaces.Services.IAuthenticationService _auth;
    private readonly IEmailService _emailService;
    private readonly IEmailValidationService _emailValidation;
    private readonly IConfiguration _config;
    private readonly ILogger<AuthController> _logger;
    private readonly ApplicationDbContext _db;
```

**AFTER**:
```csharp
public class AuthController : BaseController
{
    private const string JwtCookieName     = "vitale_jwt";
    private const string RefreshCookieName = "vitale_refresh_token";

    /// <summary>
    /// Path của cookie refresh token. Phải bao phủ cả /auth/refresh lẫn /auth/logout
    /// để logout đọc và thu hồi được token. Giá trị này phải GIỐNG HỆT khi set và khi xoá,
    /// nếu không trình duyệt sẽ không xoá đúng cookie.
    /// </summary>
    private const string RefreshCookiePath = "/api/v1/auth";

    private readonly IPassportAccountRepository _accounts;
    private readonly ITravelerRepository _travelers;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly Application.Interfaces.Services.IAuthenticationService _auth;
    private readonly IEmailService _emailService;
    private readonly IEmailValidationService _emailValidation;
    private readonly IConfiguration _config;
    private readonly ILogger<AuthController> _logger;
    private readonly ApplicationDbContext _db;
```

### Bước 3.2 — Thêm tham số constructor

**BEFORE** (dòng 25–43):
```csharp
    public AuthController(
        IPassportAccountRepository accounts,
        ITravelerRepository travelers,
        Application.Interfaces.Services.IAuthenticationService auth,
        IEmailService emailService,
        IEmailValidationService emailValidation,
        IConfiguration config,
        ILogger<AuthController> logger,
        ApplicationDbContext db)
    {
        _accounts = accounts;
        _travelers = travelers;
        _auth = auth;
        _emailService = emailService;
        _emailValidation = emailValidation;
        _config = config;
        _logger = logger;
        _db = db;
    }
```

**AFTER**:
```csharp
    public AuthController(
        IPassportAccountRepository accounts,
        ITravelerRepository travelers,
        IRefreshTokenRepository refreshTokens,
        Application.Interfaces.Services.IAuthenticationService auth,
        IEmailService emailService,
        IEmailValidationService emailValidation,
        IConfiguration config,
        ILogger<AuthController> logger,
        ApplicationDbContext db)
    {
        _accounts = accounts;
        _travelers = travelers;
        _refreshTokens = refreshTokens;
        _auth = auth;
        _emailService = emailService;
        _emailValidation = emailValidation;
        _config = config;
        _logger = logger;
        _db = db;
    }
```

### Bước 3.3 — Thay 3 helper ở cuối file

Tìm method `SetAuthCookies(string jwt)` (bắt đầu khoảng dòng 547).

**BEFORE** (toàn bộ method, từ comment `/// <summary>` tới dấu `}` đóng method):
```csharp
    /// <summary>
    /// H-6: Access token cookie TTL matches JWT expiry (15 min).
    /// Refresh token gets its own longer-lived cookie (30 days).
    /// C-2: This is the ONLY place tokens are set — never in URL params.
    /// </summary>
    private void SetAuthCookies(string jwt)
    {
        var isProduction = !string.Equals(
            _config["ASPNETCORE_ENVIRONMENT"], "Development", StringComparison.OrdinalIgnoreCase);

        Response.Cookies.Append("vitale_jwt", jwt, new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Lax,
            Expires = DateTime.UtcNow.AddMinutes(15), // Matches JWT lifetime exactly
            Path = "/"
        });

        Response.Cookies.Append("vitale_refresh_token", _auth.GenerateRefreshToken(), new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Lax,
            Expires = DateTime.UtcNow.AddDays(30), // Refresh token lives 30 days
            Path = "/api/v1/auth/refresh" // Restrict cookie scope to refresh endpoint only
        });
    }
```

**AFTER** (thay bằng 5 method dưới đây):
```csharp
    private bool IsProductionCookieMode => !string.Equals(
        _config["ASPNETCORE_ENVIRONMENT"], "Development", StringComparison.OrdinalIgnoreCase);

    private string? GetClientIp() => HttpContext.Connection.RemoteIpAddress?.ToString();

    /// <summary>
    /// Cấp một phiên đăng nhập mới: sinh refresh token, LƯU HASH vào DB, rồi ghi 2 cookie.
    /// Đây là nơi DUY NHẤT phát hành refresh token cho luồng đăng nhập.
    /// Caller phải gọi SaveChanges thông qua repository (đã bao gồm bên trong).
    /// </summary>
    private async Task IssueSessionAsync(Guid travelerId, string jwt, CancellationToken ct)
    {
        var rawRefresh = _auth.GenerateRefreshToken();

        var entity = Domain.Entities.RefreshToken.Issue(
            travelerId,
            _auth.HashRefreshToken(rawRefresh),
            DateTime.UtcNow.AddDays(Domain.Common.Constants.RefreshTokenLifetimeDays),
            GetClientIp());

        await _refreshTokens.AddAsync(entity, ct);
        await _refreshTokens.SaveChangesAsync(ct);

        WriteAuthCookies(jwt, rawRefresh);
    }

    /// <summary>
    /// Ghi cookie access token + refresh token. C-2: đây là nơi DUY NHẤT token được gửi
    /// ra client qua cookie — không bao giờ đặt token vào URL.
    /// </summary>
    private void WriteAuthCookies(string jwt, string rawRefreshToken)
    {
        var isProduction = IsProductionCookieMode;

        Response.Cookies.Append(JwtCookieName, jwt, new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Lax,
            Expires = DateTime.UtcNow.AddMinutes(Domain.Common.Constants.AccessTokenLifetimeMinutes),
            Path = "/"
        });

        Response.Cookies.Append(RefreshCookieName, rawRefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Lax,
            Expires = DateTime.UtcNow.AddDays(Domain.Common.Constants.RefreshTokenLifetimeDays),
            Path = RefreshCookiePath
        });
    }

    /// <summary>
    /// Xoá cookie auth. Path/Secure/SameSite phải KHỚP CHÍNH XÁC lúc set,
    /// nếu không trình duyệt sẽ bỏ qua lệnh xoá.
    /// </summary>
    private void ClearAuthCookies()
    {
        var isProduction = IsProductionCookieMode;

        Response.Cookies.Delete(JwtCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Lax,
            Path = "/"
        });

        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = isProduction,
            SameSite = isProduction ? SameSiteMode.None : SameSiteMode.Lax,
            Path = RefreshCookiePath
        });

        Response.Cookies.Delete("vitale_session", new CookieOptions { Path = "/" });
    }
```

### Bước 3.4 — Cập nhật call site 1: OAuth Callback

**BEFORE** (dòng 156–158):
```csharp
        var jwt = _auth.GenerateJwt(traveler.Id, email, true);
        SetAuthCookies(jwt);
        _logger.LogInformation("OAuth login successful for TravelerId={TravelerId} Provider={Provider}", traveler.Id, provider);
```

**AFTER**:
```csharp
        var jwt = _auth.GenerateJwt(traveler.Id, email, true);
        await IssueSessionAsync(traveler.Id, jwt, ct);
        _logger.LogInformation("OAuth login successful for TravelerId={TravelerId} Provider={Provider}", traveler.Id, provider);
```

> Method `Callback` đã là `async Task<IActionResult>` và có tham số `ct` — dùng được ngay.

### Bước 3.5 — Cập nhật call site 2: Login email/password

**BEFORE** (dòng 303–304):
```csharp
        var jwt = _auth.GenerateJwt(traveler.Id, account.Email, true);
        SetAuthCookies(jwt);
```

**AFTER**:
```csharp
        var jwt = _auth.GenerateJwt(traveler.Id, account.Email, true);
        await IssueSessionAsync(traveler.Id, jwt, ct);
```

### Bước 3.6 — Viết lại action Refresh

**BEFORE** (dòng 165–184, toàn bộ action):
```csharp
    /// <summary>POST /api/v1/auth/refresh</summary>
    [HttpPost("auth/refresh")]
    public IActionResult RefreshToken()
    {
        // Read JWT from Authorization header or vitale_jwt cookie
        var token = Request.Cookies["vitale_jwt"]
                    ?? Request.Headers["Authorization"].FirstOrDefault()?.Replace("Bearer ", "");

        if (string.IsNullOrEmpty(token))
            throw new UnauthorizedException("No token to refresh");

        var result = _auth.ValidateJwt(token);
        if (result == null)
            throw new UnauthorizedException("Token expired or invalid");

        var newToken = _auth.GenerateJwt(result.Id, result.EmailOrUsername, result.IsRegistered);
        SetAuthCookies(newToken);

        return Ok(new RefreshTokenResponse(DateTime.UtcNow.AddMinutes(15), newToken));
    }
```

**AFTER**:
```csharp
    /// <summary>
    /// POST /api/v1/auth/refresh
    /// Xoay vòng refresh token: token cũ bị thu hồi, token mới được cấp.
    /// Nếu một token ĐÃ thu hồi được gửi lên (token reuse) → coi như bị trộm,
    /// thu hồi TOÀN BỘ phiên của traveler đó.
    /// </summary>
    [HttpPost("auth/refresh")]
    public async Task<IActionResult> Refresh(CancellationToken ct)
    {
        var rawRefresh = Request.Cookies[RefreshCookieName];
        if (string.IsNullOrWhiteSpace(rawRefresh))
        {
            ClearAuthCookies();
            throw new UnauthorizedException("No refresh token provided");
        }

        var stored = await _refreshTokens.GetByHashAsync(_auth.HashRefreshToken(rawRefresh), ct);

        if (stored is null)
        {
            ClearAuthCookies();
            throw new UnauthorizedException("Invalid refresh token");
        }

        // ── Phát hiện token reuse ────────────────────────────────────────────
        if (stored.IsRevoked)
        {
            _logger.LogWarning(
                "Refresh token reuse detected for TravelerId={TravelerId}. Revoking all sessions.",
                stored.TravelerId);
            await _refreshTokens.RevokeAllForTravelerAsync(stored.TravelerId, ct);
            ClearAuthCookies();
            throw new UnauthorizedException("Session revoked for security reasons. Please log in again.");
        }

        if (stored.IsExpired)
        {
            ClearAuthCookies();
            throw new UnauthorizedException("Refresh token expired. Please log in again.");
        }

        var traveler = await _travelers.GetByIdAsync(stored.TravelerId, ct);
        if (traveler is null)
        {
            ClearAuthCookies();
            throw new UnauthorizedException("Account no longer exists");
        }

        string? email = null;
        if (traveler.LinkedAccountId is not null)
            email = (await _accounts.GetByIdAsync(traveler.LinkedAccountId.Value, ct))?.Email;

        // ── Xoay vòng: thu hồi token cũ + cấp token mới trong MỘT lần save ───
        var newJwt        = _auth.GenerateJwt(traveler.Id, email, traveler.IsRegistered);
        var newRawRefresh = _auth.GenerateRefreshToken();
        var newEntity     = Domain.Entities.RefreshToken.Issue(
            traveler.Id,
            _auth.HashRefreshToken(newRawRefresh),
            DateTime.UtcNow.AddDays(Domain.Common.Constants.RefreshTokenLifetimeDays),
            GetClientIp());

        stored.Revoke(newEntity.Id);
        await _refreshTokens.AddAsync(newEntity, ct);
        await _refreshTokens.SaveChangesAsync(ct);

        WriteAuthCookies(newJwt, newRawRefresh);

        return Ok(new RefreshTokenResponse(
            DateTime.UtcNow.AddMinutes(Domain.Common.Constants.AccessTokenLifetimeMinutes),
            newJwt));
    }
```

### Bước 3.7 — Viết lại action Logout

**BEFORE** (dòng 186–194):
```csharp
    /// <summary>POST /api/v1/auth/logout - Clear JWT cookie</summary>
    [HttpPost("auth/logout")]
    public IActionResult Logout()
    {
        Response.Cookies.Delete("vitale_jwt");
        Response.Cookies.Delete("vitale_refresh_token");
        Response.Cookies.Delete("vitale_session"); // Clear anonymous session
        return Ok(new { success = true, message = "Logged out successfully" });
    }
```

**AFTER**:
```csharp
    /// <summary>POST /api/v1/auth/logout — thu hồi refresh token ở server rồi xoá cookie.</summary>
    [HttpPost("auth/logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var rawRefresh = Request.Cookies[RefreshCookieName];
        if (!string.IsNullOrWhiteSpace(rawRefresh))
        {
            var stored = await _refreshTokens.GetByHashAsync(_auth.HashRefreshToken(rawRefresh), ct);
            if (stored is not null && !stored.IsRevoked)
            {
                stored.Revoke();
                await _refreshTokens.SaveChangesAsync(ct);
                _logger.LogInformation("Refresh token revoked on logout for TravelerId={TravelerId}", stored.TravelerId);
            }
        }

        ClearAuthCookies();
        return Ok(new { success = true, message = "Logged out successfully" });
    }
```

### Bước 3.8 — Đổi mật khẩu ⇒ thu hồi mọi phiên

**BEFORE** (khoảng dòng 498–502):
```csharp
        var newPasswordHash = _auth.HashPassword(request.NewPassword);
        account.ChangePassword(newPasswordHash);
        await _accounts.UpdateAsync(account, ct);

        return Ok(new { success = true, message = "Mật khẩu đã được cập nhật thành công." });
```

**AFTER**:
```csharp
        var newPasswordHash = _auth.HashPassword(request.NewPassword);
        account.ChangePassword(newPasswordHash);
        await _accounts.UpdateAsync(account, ct);

        // Đổi mật khẩu ⇒ mọi phiên cũ (kể cả của kẻ tấn công) phải bị vô hiệu.
        await _refreshTokens.RevokeAllForTravelerAsync(traveler.Id, ct);

        // Cấp phiên mới cho chính thiết bị vừa đổi mật khẩu để không bị đăng xuất.
        var freshJwt = _auth.GenerateJwt(traveler.Id, account.Email, true);
        await IssueSessionAsync(traveler.Id, freshJwt, ct);

        _logger.LogInformation("Password changed; all sessions revoked for TravelerId={TravelerId}", traveler.Id);

        return Ok(new { success = true, message = "Mật khẩu đã được cập nhật thành công." });
```

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Giữ tên action `RefreshToken()` | **CS0119** không build được | Bước 3.0 — đổi thành `Refresh()` |
| `Path` cookie lúc xoá ≠ lúc set | Logout không xoá được cookie | Dùng hằng `RefreshCookiePath` ở cả hai nơi |
| Dùng `ValidateExpiredJwt` để quyết định cấp token mới | Lỗ hổng quay lại | Quyết định **chỉ** dựa vào bản ghi refresh token trong DB |
| Gọi `SaveChangesAsync` hai lần (revoke rồi add) | Mất tính nguyên tử, có thể tạo 2 token hợp lệ | Một lần save duy nhất như Bước 3.6 |
| `RevokeAllForTravelerAsync` rồi mới `IssueSessionAsync` **cùng lúc** ở Bước 3.8 | `ExecuteUpdateAsync` bỏ qua change-tracker nhưng **chạy SQL ngay** ⇒ thứ tự đúng: revoke trước, issue sau | Giữ đúng thứ tự trong Bước 3.8 |
| Lưu token thô vào DB | DB leak = chiếm mọi phiên | Chỉ truyền `_auth.HashRefreshToken(...)` |
| Xoá field `token`/`jwt` khỏi response `/auth/login` ngay bây giờ | `Canvas.tsx` gọi `setJwt(data.token)` sẽ vỡ | Giữ nguyên response; TASK-07 xử lý phía frontend |
| Thêm `[Authorize]` vào `/auth/refresh` | Access token đã hết hạn ⇒ 401 trước khi vào action | **Không** thêm |

### Bảng hành vi trước / sau

| Tình huống | Trước | Sau |
|---|---|---|
| Access token hết hạn, refresh hợp lệ | 401 (cookie jwt đã mất) | **200** + token mới + refresh mới |
| Refresh token đã dùng rồi (rotation) | không phát hiện | **401** + thu hồi toàn bộ phiên |
| Logout | cookie refresh không bị xoá, token vẫn dùng được | cookie xoá sạch + token bị thu hồi trong DB |
| Đổi mật khẩu | phiên cũ vẫn sống | mọi phiên cũ bị thu hồi |

---

## 5. Rollback

```powershell
git checkout -- backend/WebApi/Controllers/AuthController.cs
```
> Nếu đã commit TASK-05, không cần rollback DB — bảng `refresh_tokens` chỉ nằm không, vô hại.

---

## 6. Kiểm chứng (Verify)

### 6.1 Build

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet build backend.slnx
# → 0 Error(s)

Select-String -Path WebApi\Controllers\AuthController.cs -Pattern "SetAuthCookies"
# → phải RỖNG (đã thay bằng IssueSessionAsync / WriteAuthCookies)

Select-String -Path WebApi\Controllers\AuthController.cs -Pattern "ValidateExpiredJwt"
# → phải RỖNG (luồng refresh KHÔNG dựa vào JWT hết hạn)
```

### 6.2 Kịch bản end-to-end (BẮT BUỘC chạy đủ 6 bước)

Khởi động: `docker compose up -d db` rồi `dotnet run --project WebApi`.

```powershell
$api = "http://localhost:5000/api/v1"

# ── B1. Đăng nhập, lưu cookie jar
curl.exe -i -c cookies.txt -X POST "$api/auth/login" `
  -H "Content-Type: application/json" `
  -d '{\"email\":\"dev@vitale.vn\",\"password\":\"DevPass123!\"}'
# KỲ VỌNG: 200. Header Set-Cookie có CẢ HAI:
#   vitale_jwt (Path=/)
#   vitale_refresh_token (Path=/api/v1/auth)

# ── B2. Refresh lần 1 → phải 200 và nhận refresh token MỚI
curl.exe -i -b cookies.txt -c cookies.txt -X POST "$api/auth/refresh"
# KỲ VỌNG: 200, Set-Cookie vitale_refresh_token có giá trị KHÁC B1

# ── B3. Refresh lần 2 với cookie mới → vẫn 200
curl.exe -i -b cookies.txt -c cookies.txt -X POST "$api/auth/refresh"
# KỲ VỌNG: 200
```

```powershell
# ── B4. PHÁT HIỆN TOKEN REUSE (quan trọng nhất)
# Đăng nhập lại vào jar riêng
curl.exe -c reuse.txt -X POST "$api/auth/login" `
  -H "Content-Type: application/json" `
  -d '{\"email\":\"dev@vitale.vn\",\"password\":\"DevPass123!\"}'
Copy-Item reuse.txt reuse-old.txt          # giữ lại token CŨ

curl.exe -b reuse.txt -c reuse.txt -X POST "$api/auth/refresh"   # xoay vòng → token cũ bị thu hồi

curl.exe -i -b reuse-old.txt -X POST "$api/auth/refresh"         # gửi lại token CŨ
# KỲ VỌNG: 401 + "Session revoked for security reasons"

curl.exe -i -b reuse.txt -X POST "$api/auth/refresh"             # token mới cũng phải chết theo
# KỲ VỌNG: 401
```

```powershell
# ── B5. Logout thực sự thu hồi
curl.exe -c s.txt -X POST "$api/auth/login" -H "Content-Type: application/json" `
  -d '{\"email\":\"dev@vitale.vn\",\"password\":\"DevPass123!\"}'
Copy-Item s.txt s-before-logout.txt

curl.exe -i -b s.txt -X POST "$api/auth/logout"
# KỲ VỌNG: 200, Set-Cookie có vitale_refresh_token=; expires=Thu, 01 Jan 1970 (Path=/api/v1/auth)

curl.exe -i -b s-before-logout.txt -X POST "$api/auth/refresh"
# KỲ VỌNG: 401 (token đã bị revoke trong DB, không phải chỉ mất cookie)
```

```powershell
# ── B6. Không có cookie → 401 sạch, không 500
curl.exe -i -X POST "$api/auth/refresh"
# KỲ VỌNG: 401 + errorCode "UNAUTHORIZED"
```

### 6.3 Kiểm tra DB

```powershell
docker exec -it vitale_db psql -U postgres -d vitale_db -c `
  "SELECT left(token_hash,12) AS hash, created_at, expires_at, revoked_at, replaced_by_token_id IS NOT NULL AS has_successor FROM refresh_tokens ORDER BY created_at DESC LIMIT 10;"
```

Phải thấy:
- ✅ Mỗi lần refresh sinh **1 dòng mới**
- ✅ Dòng cũ có `revoked_at` khác NULL và `has_successor = t`
- ✅ `token_hash` là chuỗi hex 64 ký tự, **không** trùng với giá trị cookie
- ❌ Không được có 2 dòng cùng `token_hash`

### 6.4 Không làm hỏng test cũ

```powershell
dotnet test backend.slnx
# → số failed KHÔNG tăng so với sau TASK-05
```

---

## 7. Commit

```
feat(auth): DB-backed refresh tokens with rotation and reuse detection

The refresh endpoint read the 15-minute vitale_jwt cookie (which the
browser deletes on expiry), never looked at vitale_refresh_token, and
logout deleted cookies without the Path they were set on — so sessions
could neither be refreshed reliably nor revoked.

- POST /auth/refresh now validates the refresh token against its stored
  SHA-256 hash, rotates it, and revokes the previous one atomically
- Replaying a revoked token revokes every session for that traveler
- Logout revokes server-side and clears cookies with the matching Path
- Changing the password revokes all sessions and re-issues the current one
- Rename the action RefreshToken() -> Refresh() to free the name for the
  Domain.Entities.RefreshToken type (URL unchanged)

Refs: CRITICAL-1, BASELINE B2
```
