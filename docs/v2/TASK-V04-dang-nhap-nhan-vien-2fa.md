# TASK-V04 — Đăng nhập nhân viên: phiên server-side (cookie HttpOnly) + TOTP 2FA + CSRF + nhật ký

| Mục | Giá trị |
|---|---|
| Giai đoạn | 1 |
| Phụ thuộc | V03 |
| Effort | **X** (phần khó nhất của đợt — nên chạy với effort cao nhất, chia 2 phiên: 4.1–4.6 rồi 4.7–4.12) |
| Xử lý | D2, F-017 (backend), F-044, N-11 |

> ⚠️ Sau task này trang admin frontend CŨ sẽ không gọi được API (nó dùng Bearer). Đó là dự kiến — V06 làm lại frontend.
> Không "chữa cháy" bằng cách giữ song song đăng nhập cũ.

## 0. Việc của chủ dự án TRƯỚC khi chạy task
Sinh khoá (PowerShell):
```powershell
$b = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)
```
Dán kết quả vào `backend/WebApi/.env`: `STAFF_SECRET_KEY=<chuỗi>` (và đặt trên server khi deploy). **Mất khoá = mọi nhân viên phải đăng ký lại 2FA.**

## 1. Mục tiêu (kiểm được)
1. Luồng đăng nhập 2 bước đúng 01-CONTRACTS C.1: `login` → (`totp` | `enroll`) → cookie `vitale_staff`.
2. Phiên lưu DB (`staff_sessions`, chỉ lưu SHA-256), hết hạn 8 h tuyệt đối / 30 phút rỗi, thu hồi có hiệu lực ngay.
3. Ủy quyền theo role bằng policy ASP.NET (`StaffPolicies.Admin`, `StaffPolicies.Manager`, `StaffPolicies.AnyStaff`); sai role ⇒ 403 `FORBIDDEN_ROLE`; chưa đăng nhập ⇒ 401 `STAFF_UNAUTHENTICATED`.
4. `mustChangePassword` ⇒ chặn mọi endpoint nhân viên trừ `me`, `logout`, `change-password` (403 `PASSWORD_CHANGE_REQUIRED`).
5. CSRF: request không phải GET/HEAD/OPTIONS tới `/api/v1/admin/*` thiếu `X-ViTale-Staff: 1` ⇒ 403 `CSRF_HEADER_MISSING`.
6. Khoá 5 lần sai, lỗi chung chung, chống dò thời gian, chống dùng lại mã TOTP, 10 mã khôi phục dùng một lần.
7. Mọi sự kiện đăng nhập ghi `staff_audit_logs`; có `IStaffAudit` cho các task sau ghi thao tác.
8. Bỏ hẳn: `POST /admin/login`, `GenerateAdminJwt`, `RequireAdminJwtAttribute`, `AdminLoginRequest`, hằng `AdminAccessTokenLifetimeHours`.

## 2. Phạm vi file
TẠO
- `backend/Infrastructure/Security/Base32.cs`, `Totp.cs`, `SecretProtector.cs`, `StaffTokens.cs`
- `backend/Infrastructure/Services/StaffAuthService.cs`
- `backend/Application/Interfaces/Services/IStaffAuthService.cs`, `IStaffAudit.cs`
- `backend/Application/DTOs/Staff/StaffAuthDtos.cs` (records request/response)
- `backend/WebApi/Security/StaffSessionAuthHandler.cs`, `StaffPolicies.cs`, `StaffClaims.cs`, `RequirePasswordChangedAttribute.cs`, `StaffAudit.cs`
- `backend/WebApi/Controllers/Admin/StaffControllerBase.cs`, `StaffAuthController.cs`
- `backend/Domain.Tests/Services/TotpTests.cs`, `SecretProtectorTests.cs`
- `backend/WebApi.IntegrationTests/StaffTestAuth.cs`, `StaffAuthTests.cs`
SỬA
- `backend/WebApi/Program.cs` (DI, scheme, policies, CSRF middleware, rate limit, RequireEnvVar)
- `backend/WebApi/Controllers/AdminController.cs` — CHỈ: xoá action `Login`; đổi attribute class `[RequireAdminJwt]` → `[Authorize(Policy = StaffPolicies.AnyStaff)]` + `[RequirePasswordChanged]`; trong `VerifyUserEmail` đổi cách lấy adminId sang claim `StaffClaims.StaffId`.
- `backend/Infrastructure/Services/JwtAuthService.cs`, `backend/Application/Interfaces/Services/IAuthenticationService.cs` (xoá `GenerateAdminJwt`)
- `backend/Domain/Common/Constants.cs` (xoá `AdminAccessTokenLifetimeHours`)
- `backend/Domain.Tests/Services/JwtAuthServiceTests.cs` (xoá test `GenerateAdminJwt_Lives24Hours`)
- `backend/WebApi.IntegrationTests/ViTaleApiFactory.cs` (thêm env `STAFF_SECRET_KEY`), `AdminVerifyEmailTests.cs`, `AdminProductImagesTests.cs`, `PasswordUpgradeTests.cs` (đổi sang `StaffTestAuth` / luồng mới)
- `.env.example` (thêm `STAFF_SECRET_KEY`, `STAFF_COOKIE_SAMESITE`)
XOÁ
- `backend/WebApi/Middleware/AdminAuthFilter.cs`, `backend/Application/DTOs/Auth/AdminLoginRequest.cs`

## 3. Đọc trước
`Program.cs` (auth, rate limiter, pipeline), `AdminController.cs` dòng 1–70 và `VerifyUserEmail`, `PasswordHasher.cs`, `JwtAuthService.cs`,
3 test admin trong `WebApi.IntegrationTests`, `AdminUser.cs` (sau V03), `StaffSession.cs`.

## 4. Các bước

### 4.1 `Infrastructure/Security/Base32.cs` (TẠO — RFC 4648, không padding)
```csharp
using System.Text;
namespace Infrastructure.Security;

public static class Base32
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string Encode(ReadOnlySpan<byte> data)
    {
        var sb = new StringBuilder((data.Length * 8 + 4) / 5);
        int buffer = 0, bits = 0;
        foreach (var b in data)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                sb.Append(Alphabet[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }
        }
        if (bits > 0) sb.Append(Alphabet[(buffer << (5 - bits)) & 31]);
        return sb.ToString();
    }

    public static byte[] Decode(string input)
    {
        var s = input.Trim().TrimEnd('=').Replace(" ", "").ToUpperInvariant();
        var output = new List<byte>(s.Length * 5 / 8);
        int buffer = 0, bits = 0;
        foreach (var c in s)
        {
            var v = Alphabet.IndexOf(c);
            if (v < 0) throw new FormatException("Invalid base32 character.");
            buffer = (buffer << 5) | v;
            bits += 5;
            if (bits >= 8)
            {
                output.Add((byte)((buffer >> (bits - 8)) & 0xFF));
                bits -= 8;
            }
        }
        return output.ToArray();
    }
}
```

### 4.2 `Totp.cs` (TẠO — RFC 6238, HMAC-SHA1)
```csharp
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
namespace Infrastructure.Security;

public static class Totp
{
    public const int Digits = 6;
    public const int StepSeconds = 30;

    /// <summary>20 byte ngẫu nhiên, mã hoá base32 (32 ký tự) — dạng các app Authenticator nhận.</summary>
    public static string GenerateSecret() => Base32.Encode(RandomNumberGenerator.GetBytes(20));

    public static long StepAt(DateTimeOffset time) => time.ToUnixTimeSeconds() / StepSeconds;

    public static string Compute(byte[] key, long step, int digits = Digits)
    {
        Span<byte> msg = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(msg, step);
        var hash = HMACSHA1.HashData(key, msg);
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        var mod = 1;
        for (var i = 0; i < digits; i++) mod *= 10;
        return (binary % mod).ToString().PadLeft(digits, '0');
    }

    /// <summary>Trả bước khớp (trong cửa sổ ±1) hoặc null. Bỏ qua bước ≤ lastUsedStep (chống dùng lại).</summary>
    public static long? Verify(byte[] key, string? code, DateTimeOffset now, long? lastUsedStep)
    {
        if (code is null) return null;
        code = code.Trim().Replace(" ", "");
        if (code.Length != Digits || !code.All(char.IsAsciiDigit)) return null;
        var current = StepAt(now);
        for (var step = current - 1; step <= current + 1; step++)
        {
            if (lastUsedStep.HasValue && step <= lastUsedStep.Value) continue;
            var expected = Encoding.ASCII.GetBytes(Compute(key, step));
            if (CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(code))) return step;
        }
        return null;
    }

    public static string BuildOtpAuthUri(string username, string secretBase32)
    {
        var label = Uri.EscapeDataString($"ViTale Admin:{username}");
        return $"otpauth://totp/{label}?secret={secretBase32}&issuer={Uri.EscapeDataString("ViTale Admin")}&algorithm=SHA1&digits={Digits}&period={StepSeconds}";
    }
}
```

### 4.3 `SecretProtector.cs` (TẠO — AES-256-GCM)
```csharp
using System.Security.Cryptography;
using System.Text;
namespace Infrastructure.Security;

/// <summary>Mã hoá bí mật TOTP trước khi lưu DB. Định dạng: "v1." + base64(nonce12 | tag16 | ciphertext).</summary>
public sealed class SecretProtector
{
    private readonly byte[] _key;

    public SecretProtector(byte[] key)
    {
        if (key.Length != 32) throw new ArgumentException("STAFF_SECRET_KEY must decode to exactly 32 bytes.");
        _key = key;
    }

    public static SecretProtector FromBase64(string? base64)
    {
        if (string.IsNullOrWhiteSpace(base64)) throw new InvalidOperationException("STAFF_SECRET_KEY is missing.");
        return new SecretProtector(Convert.FromBase64String(base64.Trim()));
    }

    public string Protect(string plaintext)
    {
        var nonce = RandomNumberGenerator.GetBytes(12);
        var pt = Encoding.UTF8.GetBytes(plaintext);
        var ct = new byte[pt.Length];
        var tag = new byte[16];
        using (var aes = new AesGcm(_key, 16)) aes.Encrypt(nonce, pt, ct, tag);
        var all = new byte[12 + 16 + ct.Length];
        nonce.CopyTo(all, 0); tag.CopyTo(all, 12); ct.CopyTo(all, 28);
        return "v1." + Convert.ToBase64String(all);
    }

    public string Unprotect(string payload)
    {
        if (!payload.StartsWith("v1.", StringComparison.Ordinal)) throw new CryptographicException("Unknown secret format.");
        var all = Convert.FromBase64String(payload[3..]);
        if (all.Length < 28) throw new CryptographicException("Secret payload too short.");
        var nonce = all.AsSpan(0, 12);
        var tag = all.AsSpan(12, 16);
        var ct = all.AsSpan(28);
        var pt = new byte[ct.Length];
        using (var aes = new AesGcm(_key, 16)) aes.Decrypt(nonce, ct, tag, pt);
        return Encoding.UTF8.GetString(pt);
    }
}
```

### 4.4 `StaffTokens.cs` (TẠO — sinh/băm chuỗi ngẫu nhiên)
```csharp
using System.Security.Cryptography;
using System.Text;
namespace Infrastructure.Security;

public static class StaffTokens
{
    private const string Crockford = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    public static string NewSessionToken() => Base64Url(RandomNumberGenerator.GetBytes(32));
    public static string NewChallengeId() => Base64Url(RandomNumberGenerator.GetBytes(24));

    public static string Sha256Hex(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    /// <summary>Mã khôi phục dạng XXXXX-XXXXX (Crockford, không I L O U).</summary>
    public static string NewRecoveryCode()
    {
        Span<char> c = stackalloc char[10];
        for (var i = 0; i < 10; i++) c[i] = Crockford[RandomNumberGenerator.GetInt32(Crockford.Length)];
        return $"{new string(c[..5])}-{new string(c[5..])}";
    }

    public static string NormalizeRecoveryCode(string code) =>
        code.Trim().Replace("-", "").Replace(" ", "").ToUpperInvariant();

    /// <summary>Mật khẩu tạm 16 ký tự (chữ + số), dùng khi tạo/đặt lại tài khoản nhân viên (V15).</summary>
    public static string NewTemporaryPassword()
    {
        const string chars = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        Span<char> c = stackalloc char[16];
        for (var i = 0; i < 16; i++) c[i] = chars[RandomNumberGenerator.GetInt32(chars.Length)];
        return new string(c);
    }

    private static string Base64Url(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
```

### 4.5 DTO (`Application/DTOs/Staff/StaffAuthDtos.cs`)
```csharp
namespace Application.DTOs.Staff;
public sealed record StaffLoginRequest(string Username, string Password);
public sealed record StaffCodeRequest(string ChallengeId, string Code);
public sealed record StaffChangePasswordRequest(string CurrentPassword, string NewPassword);
public sealed record StaffRecoveryRegenerateRequest(string Code);
public sealed record StaffLoginStep(string Step, string ChallengeId, string? OtpauthUri = null, string? Secret = null);
public sealed record StaffMe(Guid Id, string Username, string DisplayName, string? Email, string Role,
    bool MustChangePassword, bool TotpEnabled, DateTime SessionExpiresAt);
public sealed record StaffSessionDto(Guid Id, DateTime CreatedAt, DateTime LastSeenAt, DateTime ExpiresAt, string? Ip, string? UserAgent, bool IsCurrent);
/// <summary>Kết quả bước cuối: phiên mới (chuỗi thô để đặt cookie) + thông tin.</summary>
public sealed record StaffSessionIssued(string RawToken, DateTime ExpiresAt, StaffMe Me, IReadOnlyList<string>? RecoveryCodes);
/// <summary>Kết quả xác thực cookie.</summary>
public sealed record StaffPrincipalInfo(Guid StaffId, Guid SessionId, string Username, string Role, bool MustChangePassword, DateTime ExpiresAt);
```

### 4.6 `IStaffAuthService` + `StaffAuthService` (Infrastructure/Services)
Interface (Application):
```csharp
public interface IStaffAuthService
{
    Task<StaffLoginStep> BeginLoginAsync(string username, string password, string? ip, string? userAgent, CancellationToken ct);
    Task<StaffSessionIssued> CompleteTotpAsync(string challengeId, string code, string? ip, string? userAgent, CancellationToken ct);
    Task<StaffSessionIssued> CompleteEnrollAsync(string challengeId, string code, string? ip, string? userAgent, CancellationToken ct);
    Task<StaffPrincipalInfo?> ValidateSessionAsync(string rawToken, CancellationToken ct);
    Task<StaffMe> GetMeAsync(Guid staffId, Guid sessionId, CancellationToken ct);
    Task LogoutAsync(Guid sessionId, CancellationToken ct);
    Task ChangePasswordAsync(Guid staffId, Guid currentSessionId, string currentPassword, string newPassword, CancellationToken ct);
    Task<IReadOnlyList<StaffSessionDto>> ListSessionsAsync(Guid staffId, Guid currentSessionId, CancellationToken ct);
    Task RevokeSessionAsync(Guid staffId, Guid sessionId, string reason, CancellationToken ct);
    Task<int> RevokeAllSessionsAsync(Guid staffId, string reason, Guid? exceptSessionId, CancellationToken ct);
    Task<IReadOnlyList<string>> RegenerateRecoveryCodesAsync(Guid staffId, string totpCode, CancellationToken ct);
}
```
Triển khai — hằng số & phụ thuộc:
```csharp
public sealed class StaffAuthService : IStaffAuthService
{
    public static readonly TimeSpan AbsoluteLifetime = TimeSpan.FromHours(8);
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan ChallengeLifetime = TimeSpan.FromMinutes(5);
    private const int MaxChallengeAttempts = 5;
    private static readonly Lazy<string> DummyHash = new(() => PasswordHasher.Hash("timing-equalizer-not-a-real-password"));

    private sealed class Challenge
    {
        public Guid StaffId { get; init; }
        public string Purpose { get; init; } = "totp";      // "totp" | "enroll"
        public string? PendingSecret { get; init; }         // base32, chỉ khi enroll
        public int Attempts { get; set; }
    }

    // ctor: ApplicationDbContext db, IMemoryCache cache, SecretProtector protector, ILogger<StaffAuthService> logger
```
Hành vi BẮT BUỘC từng hàm (viết code theo đúng thứ tự này):

**BeginLoginAsync**
1. `var uname = (username ?? "").Trim().ToLowerInvariant();` `var staff = await db.AdminUsers.FirstOrDefaultAsync(a => a.Username == uname)`.
2. `staff == null` ⇒ `PasswordHasher.Verify(password, DummyHash.Value)` (bỏ kết quả), audit `login.failed` (staffId null, username = uname, summary "unknown user"), ném `INVALID_CREDENTIALS` 401.
3. `!staff.IsActive` ⇒ verify dummy, audit `login.failed` summary "inactive", ném `INVALID_CREDENTIALS`.
4. `staff.IsLockedOut(now)` ⇒ verify dummy, audit `login.locked`, ném `INVALID_CREDENTIALS` (KHÔNG tăng đếm).
5. `!PasswordHasher.Verify(password, staff.PasswordHash)` ⇒ `staff.RegisterFailedLogin(now)`, save, audit `login.failed`; nếu giờ đã khoá audit thêm `login.locked`; ném `INVALID_CREDENTIALS`.
6. Mật khẩu đúng: nếu `PasswordHasher.NeedsRehash(staff.PasswordHash)` ⇒ `staff.UpgradePasswordHash(PasswordHasher.Hash(password))`. Save. Audit `login.password_ok`.
7. Tạo challenge: `id = StaffTokens.NewChallengeId()`; nếu `staff.TotpEnabled` ⇒ `Purpose="totp"`, trả `new StaffLoginStep("totp", id)`;
   ngược lại `secret = Totp.GenerateSecret()`, `Purpose="enroll"`, trả `new StaffLoginStep("enroll", id, Totp.BuildOtpAuthUri(staff.Username, secret), secret)`.
   `cache.Set("staff-challenge:" + id, challenge, ChallengeLifetime)`.
   (Mật khẩu đúng nhưng chưa xong 2FA ⇒ KHÔNG reset `FailedLoginCount`.)

**CompleteTotpAsync**
1. Lấy challenge; null hoặc `Purpose != "totp"` ⇒ `CHALLENGE_EXPIRED` 401.
2. Load staff; null/inactive/lockedOut ⇒ xoá challenge, `INVALID_CREDENTIALS`.
3. Nếu code (sau chuẩn hoá) dài 10 ký tự và không toàn số ⇒ thử mã khôi phục: tìm `StaffRecoveryCodes` của staff với `CodeHash == Sha256Hex(Normalize(code))` và `UsedAt == null`; có ⇒ `MarkUsed`, audit `recovery.used`, coi như thành công.
4. Ngược lại: `key = Base32.Decode(protector.Unprotect(staff.TotpSecretEnc!))`; `step = Totp.Verify(key, code, now, staff.TotpLastStep)`; `step != null && staff.TryUseTotpStep(step.Value)` ⇒ thành công.
5. Thất bại: `challenge.Attempts++`; `staff.RegisterFailedLogin(now)`; save; audit `login.2fa_failed`; nếu `Attempts >= 5` hoặc staff bị khoá ⇒ xoá challenge; ném `INVALID_2FA_CODE` 401.
6. Thành công: xoá challenge; `staff.RegisterSuccessfulLogin(now)`; tạo phiên (hàm `IssueSessionAsync`); audit `login.2fa_ok`; trả `StaffSessionIssued(raw, expires, me, null)`.

**CompleteEnrollAsync**: như trên nhưng `Purpose == "enroll"`, verify bằng `Base32.Decode(challenge.PendingSecret)` với `lastUsedStep = null`;
thành công ⇒ `staff.EnableTotp(protector.Protect(challenge.PendingSecret), step, now)`, xoá recovery codes cũ của staff, sinh 10 mã mới
(`StaffTokens.NewRecoveryCode()`, lưu `Sha256Hex(Normalize(code))`), `RegisterSuccessfulLogin`, tạo phiên, audit `login.2fa_enrolled`, trả kèm danh sách mã (dạng có gạch).

**IssueSessionAsync(staff, ip, ua)** (private): `raw = StaffTokens.NewSessionToken()`; `StaffSession.Create(staff.Id, Sha256Hex(raw), now, AbsoluteLifetime, ip, ua)`; save; trả raw + session.

**ValidateSessionAsync(raw)**: `hash = Sha256Hex(raw)`; query session JOIN staff (`db.StaffSessions.Where(s => s.TokenHash == hash)` rồi load staff theo `StaffId`);
null ⇒ null; `!session.IsActive(now, IdleTimeout)` ⇒ null; `!staff.IsActive` ⇒ null; `session.Touch(now)` true ⇒ save;
trả `StaffPrincipalInfo(staff.Id, session.Id, staff.Username, staff.Role.ToString(), staff.MustChangePassword, session.ExpiresAt)`.

**ChangePasswordAsync**: verify mật khẩu cũ (sai ⇒ `WRONG_CURRENT_PASSWORD` 400, KHÔNG tăng khoá); `AdminUser.ValidatePassword(new, username)` lỗi ⇒ `PASSWORD_TOO_WEAK` 400 (details `{ reason }`);
`PasswordHasher.Verify(new, staff.PasswordHash)` ⇒ `PASSWORD_TOO_WEAK` (reason "must differ"); `staff.ChangePassword(Hash(new), now)`; `RevokeAllSessionsAsync(staffId, "password-changed", exceptSessionId: currentSessionId)`; audit `password.changed`.

**RegenerateRecoveryCodesAsync**: verify TOTP như 4 ở trên (dùng `TryUseTotpStep`), sai ⇒ `INVALID_2FA_CODE`; xoá mã cũ, sinh 10 mã mới; audit `recovery.regenerated`.

**Logout / RevokeSession / RevokeAll / ListSessions**: theo tên. `RevokeSessionAsync` chỉ thu hồi phiên có `StaffId == staffId` (không thấy ⇒ `NOT_FOUND`). Audit `logout` / `session.revoked`.

Audit trong service: ghi thẳng `db.StaffAuditLogs.Add(StaffAuditLog.Create(...))` (service không có HttpContext ⇒ nhận ip/ua qua tham số).

### 4.7 Scheme xác thực — `WebApi/Security`
```csharp
// StaffClaims.cs
public static class StaffClaims
{
    public const string StaffId = "sid_staff";          // V01 ResolveActor đọc claim này
    public const string SessionId = "sid_session";
    public const string MustChangePassword = "sid_mcp";
}
// StaffPolicies.cs
public static class StaffPolicies
{
    public const string AnyStaff = "staff.any";
    public const string Admin = "staff.admin";
    public const string Manager = "staff.manager";
}
```
```csharp
// StaffSessionAuthHandler.cs
public sealed class StaffSessionAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string Scheme = "StaffSession";
    public const string CookieName = "vitale_staff";
    private readonly IStaffAuthService _auth;

    public StaffSessionAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder, IStaffAuthService auth) : base(options, logger, encoder) => _auth = auth;

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Cookies.TryGetValue(CookieName, out var raw) || string.IsNullOrWhiteSpace(raw))
            return AuthenticateResult.NoResult();
        var info = await _auth.ValidateSessionAsync(raw, Context.RequestAborted);
        if (info is null) return AuthenticateResult.Fail("Invalid or expired staff session.");
        var claims = new[]
        {
            new Claim(StaffClaims.StaffId, info.StaffId.ToString()),
            new Claim(StaffClaims.SessionId, info.SessionId.ToString()),
            new Claim(ClaimTypes.Name, info.Username),
            new Claim(ClaimTypes.Role, info.Role),
            new Claim(StaffClaims.MustChangePassword, info.MustChangePassword ? "1" : "0"),
        };
        var identity = new ClaimsIdentity(claims, Scheme);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        WriteAsync(401, "STAFF_UNAUTHENTICATED", "Staff sign-in required.");

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
        WriteAsync(403, "FORBIDDEN_ROLE", "Your role cannot access this resource.");

    private Task WriteAsync(int status, string code, string message)
    {
        Response.StatusCode = status;
        return Response.WriteAsJsonAsync(new { errorCode = code, error = message, traceId = TraceIds.Current(Context), timestamp = DateTime.UtcNow.ToString("o") });
    }
}
```
```csharp
// RequirePasswordChangedAttribute.cs
[AttributeUsage(AttributeTargets.Method)]
public sealed class AllowWhenPasswordChangeRequiredAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequirePasswordChangedAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext ctx)
    {
        var meta = ctx.ActionDescriptor.EndpointMetadata;
        if (meta.OfType<AllowWhenPasswordChangeRequiredAttribute>().Any() || meta.OfType<IAllowAnonymous>().Any()) return;
        if (ctx.HttpContext.User.FindFirst(StaffClaims.MustChangePassword)?.Value == "1")
            ctx.Result = new ObjectResult(new { errorCode = "PASSWORD_CHANGE_REQUIRED", error = "Change your password first.",
                traceId = TraceIds.Current(ctx.HttpContext), timestamp = DateTime.UtcNow.ToString("o") }) { StatusCode = 403 };
    }
}
```

### 4.8 `IStaffAudit` + `StaffAudit` (cho task sau ghi thao tác)
```csharp
public interface IStaffAudit
{
    Task LogAsync(string action, string? entityType = null, string? entityId = null, string? summary = null, bool success = true, CancellationToken ct = default);
}
```
`WebApi/Security/StaffAudit.cs` (scoped): lấy staffId/username từ `IHttpContextAccessor` (claim `StaffClaims.StaffId`, `ClaimTypes.Name`), ip `Connection.RemoteIpAddress`,
ua header; `db.StaffAuditLogs.Add(...)`; `await db.SaveChangesAsync(ct)`. Đăng ký `AddHttpContextAccessor()` + `AddScoped<IStaffAudit, StaffAudit>()`.

### 4.9 `StaffControllerBase` + `StaffAuthController` (`WebApi/Controllers/Admin/`, namespace `WebApi.Controllers.Admin`)
```csharp
[ApiController]
[Authorize(Policy = StaffPolicies.AnyStaff)]
[RequirePasswordChanged]
public abstract class StaffControllerBase : ControllerBase
{
    protected Guid CurrentStaffId => Guid.Parse(User.FindFirstValue(StaffClaims.StaffId)!);
    protected Guid CurrentSessionId => Guid.Parse(User.FindFirstValue(StaffClaims.SessionId)!);
    protected string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();
    protected string? ClientUa => Request.Headers.UserAgent.ToString();
}
```
`StaffAuthController : StaffControllerBase`, `[Route("api/v1/admin/auth")]`, 9 action đúng bảng C.1:
- `login`, `totp`, `enroll`: `[AllowAnonymous]`; validate body không rỗng (rỗng ⇒ `VALIDATION_ERROR`); `totp`/`enroll` gọi service rồi `SetSessionCookie(issued)` và trả `issued.Me` (enroll trả `{ me, recoveryCodes }`).
- `me`, `logout`, `change-password`: `[AllowWhenPasswordChangeRequired]`.
- `logout`: service.LogoutAsync(CurrentSessionId) + `Response.Cookies.Delete(CookieName, sameOptionsWithoutExpiry)` + 204.
Cookie:
```csharp
private void SetSessionCookie(StaffSessionIssued issued)
{
    var sameSite = Enum.TryParse<SameSiteMode>(Environment.GetEnvironmentVariable("STAFF_COOKIE_SAMESITE"), true, out var m) ? m : SameSiteMode.Lax;
    var env = HttpContext.RequestServices.GetRequiredService<IHostEnvironment>();
    Response.Cookies.Append(StaffSessionAuthHandler.CookieName, issued.RawToken, new CookieOptions
    {
        HttpOnly = true,
        Secure = !(env.IsDevelopment() && !Request.IsHttps) || sameSite == SameSiteMode.None,
        SameSite = sameSite,
        Path = "/api/v1/admin",
        Expires = issued.ExpiresAt,
        IsEssential = true,
    });
}
```

### 4.10 Program.cs
1. Đầu file cạnh `RequireEnvVar("JWT_SECRET")`: `RequireEnvVar("STAFF_SECRET_KEY");`
2. DI:
```csharp
builder.Services.AddSingleton(_ => Infrastructure.Security.SecretProtector.FromBase64(Environment.GetEnvironmentVariable("STAFF_SECRET_KEY")));
builder.Services.AddScoped<IStaffAuthService, StaffAuthService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IStaffAudit, WebApi.Security.StaffAudit>();
```
3. Sau `.AddFacebook(...)` nối: `.AddScheme<AuthenticationSchemeOptions, WebApi.Security.StaffSessionAuthHandler>(WebApi.Security.StaffSessionAuthHandler.Scheme, _ => { });`
4. Policies (nếu chưa có `AddAuthorization` thì thêm):
```csharp
builder.Services.AddAuthorization(o =>
{
    var s = WebApi.Security.StaffSessionAuthHandler.Scheme;
    o.AddPolicy(StaffPolicies.AnyStaff, p => p.AddAuthenticationSchemes(s).RequireAuthenticatedUser());
    o.AddPolicy(StaffPolicies.Admin,    p => p.AddAuthenticationSchemes(s).RequireAuthenticatedUser().RequireRole("Admin"));
    o.AddPolicy(StaffPolicies.Manager,  p => p.AddAuthenticationSchemes(s).RequireAuthenticatedUser().RequireRole("Manager"));
});
```
5. CSRF — ngay SAU khối security headers (bước 4 của pipeline):
```csharp
app.Use(async (ctx, next) =>
{
    var m = ctx.Request.Method;
    if (ctx.Request.Path.StartsWithSegments("/api/v1/admin")
        && !HttpMethods.IsGet(m) && !HttpMethods.IsHead(m) && !HttpMethods.IsOptions(m)
        && ctx.Request.Headers["X-ViTale-Staff"] != "1")
    {
        ctx.Response.StatusCode = 403;
        await ctx.Response.WriteAsJsonAsync(new { errorCode = "CSRF_HEADER_MISSING", error = "Missing X-ViTale-Staff header.",
            traceId = WebApi.Middleware.TraceIds.Current(ctx), timestamp = DateTime.UtcNow.ToString("o") });
        return;
    }
    await next();
});
```
6. Rate limit: thay dòng `("/api/v1/admin/login", true, 5, 60),` bằng
```csharp
("/api/v1/admin/auth/login",  true, 5,  60),
("/api/v1/admin/auth/totp",   true, 10, 60),
("/api/v1/admin/auth/enroll", true, 10, 60),
```

### 4.11 Gỡ đăng nhập cũ
- `AdminController`: xoá action `Login` (dòng ~46–65) và field/ctor param `_auth` NẾU không còn dùng ở chỗ khác (grep trong file). Attribute class:
  `[Authorize(Policy = StaffPolicies.AnyStaff)]` + `[RequirePasswordChanged]` (thêm `using WebApi.Security;`). Trong `VerifyUserEmail`: `var adminId = User.FindFirst(StaffClaims.StaffId)?.Value ?? "unknown";`.
- Xoá file `AdminAuthFilter.cs`, `AdminLoginRequest.cs`; xoá `GenerateAdminJwt` khỏi interface + `JwtAuthService`; xoá hằng `AdminAccessTokenLifetimeHours`; xoá test `GenerateAdminJwt_Lives24Hours`.

### 4.12 Test
**Domain.Tests/Services/TotpTests.cs** — vector chuẩn RFC 6238 (SHA1, 8 chữ số, key ASCII "12345678901234567890"):
| T (giây) | mã 8 số |
|---|---|
| 59 | 94287082 |
| 1111111109 | 07081804 |
| 1111111111 | 14050471 |
| 1234567890 | 89005924 |
| 2000000000 | 69279037 |
`Assert.Equal(expected, Totp.Compute(Encoding.ASCII.GetBytes("12345678901234567890"), T / 30, 8));`
Thêm: `Base32.Encode("foobar"u8)` = `"MZXW6YTBOI"`; `Decode(Encode(x)) == x` với 20 byte ngẫu nhiên; `Verify` chấp nhận bước hiện tại, ±1, từ chối ±2, từ chối `lastUsedStep = current`; mã 5 số/chữ cái ⇒ null.
**SecretProtectorTests**: protect→unprotect đúng; 2 lần protect ra chuỗi khác nhau; sửa 1 ký tự ⇒ `CryptographicException`; khoá 16 byte ⇒ `ArgumentException`.

**WebApi.IntegrationTests/StaffTestAuth.cs** (helper — tránh rate limit login):
```csharp
public static class StaffTestAuth
{
    /// <summary>Tạo nhân viên + phiên trực tiếp trong DB, trả HttpClient đã gắn cookie + header CSRF.</summary>
    public static async Task<(HttpClient Client, Guid StaffId)> CreateClientAsync(ViTaleApiFactory f, StaffRole role,
        bool mustChangePassword = false, string? username = null)
    {
        username ??= $"{role.ToString().ToLowerInvariant()}-{Guid.NewGuid():N}"[..20];
        var raw = StaffTokens.NewSessionToken();
        var staffId = await f.WithDbAsync(async db =>
        {
            var s = AdminUser.Create(username, username, null, role, PasswordHasher.Hash("Integration-Pass-123"), mustChangePassword);
            s.EnableTotp("v1.placeholder", 0, DateTime.UtcNow);
            db.AdminUsers.Add(s);
            db.StaffSessions.Add(StaffSession.Create(s.Id, StaffTokens.Sha256Hex(raw), DateTime.UtcNow, TimeSpan.FromHours(8), "127.0.0.1", "tests"));
            await db.SaveChangesAsync();
            return s.Id;
        });
        var client = f.CreateClient();
        client.DefaultRequestHeaders.Add("Cookie", $"vitale_staff={raw}");
        client.DefaultRequestHeaders.Add("X-ViTale-Staff", "1");
        return (client, staffId);
    }
}
```
(`PasswordHasher.Hash` Argon2 chậm ~100 ms — chấp nhận.)

**StaffAuthTests.cs** (`[Collection("api")]`) — KHÔNG gọi `/auth/login` quá 3 lần trong cả file:
1. `Enroll_Then_Me_Then_Logout` (login #1): tạo staff `mustChangePassword:false`, chưa 2FA, mật khẩu biết trước → POST login → `step=="enroll"`, có `secret`;
   tính `code = Totp.Compute(Base32.Decode(secret), Totp.StepAt(DateTimeOffset.UtcNow))` → POST enroll → 200, 10 recoveryCodes, header `Set-Cookie` chứa `vitale_staff=` và `httponly`, `path=/api/v1/admin`;
   gửi cookie đó GET `me` → `role`, `totpEnabled=true`; POST logout → 204; GET me lại → 401 `STAFF_UNAUTHENTICATED`.
2. `Totp_WithRecoveryCode_Works_Once` (login #2): staff có TOTP thật (protect bằng `SecretProtector` lấy từ `f.Services`), 1 recovery code đã băm → login → `step=="totp"` → POST totp với recovery code → 200; DB: code có `UsedAt`.
3. `WrongPassword_IsGeneric401` (login #3): sai mật khẩu → 401 `INVALID_CREDENTIALS`; username không tồn tại cũng phải trả đúng body đó (gọi qua SERVICE trực tiếp để không tốn lượt rate-limit: `scope.ServiceProvider.GetRequiredService<IStaffAuthService>().BeginLoginAsync(...)` → `AppException.Code == "INVALID_CREDENTIALS"`).
4. `FiveWrongPasswords_LockAccount` — gọi SERVICE 5 lần sai rồi 1 lần ĐÚNG mật khẩu → vẫn `INVALID_CREDENTIALS`; DB `LockoutUntil > now`.
5. `TotpReplay_IsRejected` — qua service: BeginLogin → CompleteTotp với mã bước hiện tại → OK; BeginLogin lần 2 → CompleteTotp cùng mã → `INVALID_2FA_CODE`.
6. `MissingCsrfHeader_Returns403` — client có cookie (helper) nhưng xoá header `X-ViTale-Staff` → POST `/api/v1/admin/auth/logout` → 403 `CSRF_HEADER_MISSING`.
7. `MustChangePassword_BlocksOtherEndpoints` — helper `mustChangePassword:true` → GET `/api/v1/admin/products` → 403 `PASSWORD_CHANGE_REQUIRED`; GET `me` → 200; POST `change-password` (mật khẩu cũ "Integration-Pass-123", mới 14 ký tự) → 204; GET `products` → 200.
8. `RevokedSession_IsRejectedImmediately` — helper → update DB `revoked_at = now` → GET me → 401.
9. `IdleTimeout_Expires` — helper → update DB `last_seen_at = now - 31 phút` → GET me → 401.
10. `NoCookie_Returns401_NotRedirect` — client thường GET `/api/v1/admin/products` → 401 JSON `STAFF_UNAUTHENTICATED` (không 302).
Sửa `AdminVerifyEmailTests`, `AdminProductImagesTests`: thay hàm đăng nhập bằng `StaffTestAuth.CreateClientAsync(_factory, StaffRole.Admin)` (V05 sẽ đổi Product → Manager).
Sửa `PasswordUpgradeTests` phần admin: đăng nhập qua `POST /api/v1/admin/auth/login` (kèm header `X-ViTale-Staff: 1`) → mong `200 step` (không còn `token`) và hash trong DB đã thành `$argon2id$`.
`ViTaleApiFactory.InitializeAsync`: `Environment.SetEnvironmentVariable("STAFF_SECRET_KEY", Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray()));`

## 5. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `cd backend && dotnet build backend.slnx` | 0 error |
| `dotnet test Domain.Tests/Domain.Tests.csproj --filter "Totp\|SecretProtector\|AdminUser"` | PASS |
| `dotnet test WebApi.IntegrationTests/WebApi.IntegrationTests.csproj` | PASS toàn bộ (gồm 10 test mới) |
| `grep -rn "GenerateAdminJwt\|RequireAdminJwt\|AdminLoginRequest\|vitale_admin_token" backend --include=*.cs \| grep -v obj` | rỗng |
| Thủ công (app-smoke / dotnet run): `curl -i -X POST localhost:5000/api/v1/admin/auth/login -H "Content-Type: application/json" -d "{\"username\":\"admin\",\"password\":\"123456\"}"` | 403 `CSRF_HEADER_MISSING` |
| Thêm `-H "X-ViTale-Staff: 1"` | 200 `{"step":"enroll",…}` (tài khoản cũ chưa có 2FA) |
| `docker exec vitale_db psql -U postgres -d vitale_db -c "select action, success, staff_username from staff_audit_logs order by created_at desc limit 5;"` | có `login.password_ok` |
| `powershell ... scripts/verify.ps1` | không hồi quy |

## 6. Commit
`feat(admin): V04 đăng nhập nhân viên bằng phiên server-side + 2FA TOTP bắt buộc, CSRF, khoá đăng nhập, nhật ký`

## 7. Bẫy thường gặp
- KHÔNG dùng `Guid.NewGuid()`/`Random` cho token — chỉ `RandomNumberGenerator`.
- KHÔNG so sánh mã bằng `==` — dùng `FixedTimeEquals` (đã có trong `Totp.Verify`).
- KHÔNG log mật khẩu, mã 2FA, secret, raw session token (kể cả ở Debug).
- `Response.Cookies.Delete` phải truyền CÙNG `Path` (và SameSite/Secure) như lúc đặt, nếu không cookie không bị xoá.
- Policy có `AddAuthenticationSchemes(StaffSession)` ⇒ JWT khách KHÔNG thể vào admin. Đừng thêm JwtBearer vào policy.
- `[AllowAnonymous]` trên login/totp/enroll vẫn bị filter `RequirePasswordChanged` bỏ qua đúng (filter kiểm `IAllowAnonymous`).
- Test dùng `DateTimeOffset.UtcNow` ngay trước khi gửi mã; nếu đúng lúc sang bước mới, `Verify` vẫn chấp nhận ±1 bước.
