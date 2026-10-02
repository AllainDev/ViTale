# TASK-V03 — Tài khoản nhân viên: role Admin/Manager, khoá, 2FA (DB + domain), seed an toàn

| Mục | Giá trị |
|---|---|
| Giai đoạn | 1 |
| Phụ thuộc | V01 |
| Effort | H |
| Xử lý | D1, D2 (phần dữ liệu), F-038 |

## 1. Mục tiêu (kiểm được)
1. Bảng `admin_users` có đủ cột ở 01-CONTRACTS B.2; có 3 bảng mới `staff_sessions`, `staff_recovery_codes`, `staff_audit_logs`.
2. Entity `AdminUser` có hành vi domain (khoá sau 5 lần sai, đổi mật khẩu, bật/tắt 2FA, chống dùng lại bước TOTP, đổi role…), có unit test.
3. Không còn seed `admin/123456`. Admin đầu tiên được tạo từ biến môi trường; Development có tài khoản mặc định bắt buộc đổi mật khẩu.
4. Mọi tài khoản cũ bị đánh dấu `must_change_password = true`, role `Admin`.
5. **Chưa đổi luồng đăng nhập** (V04 làm). Đăng nhập cũ `POST /admin/login` vẫn chạy sau task này.

## 2. Phạm vi file
TẠO
- `backend/Domain/Enums/StaffRole.cs`
- `backend/Domain/Constants/StaffAuditActions.cs`
- `backend/Domain/Entities/StaffSession.cs`, `StaffRecoveryCode.cs`, `StaffAuditLog.cs`
- `backend/Domain.Tests/Entities/AdminUserTests.cs`
- Migration `StaffAccountsAndRoles`
SỬA
- `backend/Domain/Entities/AdminUser.cs` (GHI ĐÈ TOÀN BỘ theo 4.2)
- `backend/Infrastructure/Persistence/ApplicationDbContext.cs` (cấu hình AdminUser + 3 bảng mới)
- `backend/Infrastructure/Persistence/DatabaseSeeder.cs` (thay `SeedAdminUserAsync`)
- `backend/Infrastructure/Services/MaintenanceCleanupService.cs` (thêm dọn `staff_sessions`)
- `backend/WebApi.IntegrationTests/AdminVerifyEmailTests.cs` và mọi file test khác gọi `AdminUser.Create(` (sửa theo chữ ký mới — chỉ dòng gọi Create)
- `.env.example` (thêm 3 biến `ADMIN_BOOTSTRAP_*`, có comment)

## 3. Đọc trước
`AdminUser.cs`, khối `AdminUser` trong `ApplicationDbContext`, `DatabaseSeeder.cs` (toàn bộ), `PasswordHasher.cs`, `grep -rn "AdminUser.Create(" backend`.

## 4. Các bước

### 4.1 `StaffRole`
```csharp
namespace Domain.Enums;
public enum StaffRole { Admin, Manager }
```

### 4.2 `AdminUser.cs` (GHI ĐÈ)
```csharp
using Domain.Enums;

namespace Domain.Entities;

/// <summary>Tài khoản NHÂN VIÊN (tên lớp giữ "AdminUser" để không đổi bảng). Role: Admin (kỹ thuật) hoặc Manager (kinh doanh).</summary>
public class AdminUser
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    public const int MinPasswordLength = 12;

    public Guid Id { get; private set; }
    public string Username { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string? Email { get; private set; }
    public string PasswordHash { get; private set; } = string.Empty;
    public StaffRole Role { get; private set; }
    public bool IsActive { get; private set; }
    public bool MustChangePassword { get; private set; }
    public int FailedLoginCount { get; private set; }
    public DateTime? LockoutUntil { get; private set; }
    public string? TotpSecretEnc { get; private set; }
    public DateTime? TotpEnabledAt { get; private set; }
    public long? TotpLastStep { get; private set; }
    public DateTime? LastLoginAt { get; private set; }
    public DateTime? PasswordChangedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public bool TotpEnabled => TotpEnabledAt.HasValue && TotpSecretEnc != null;

    protected AdminUser() { }

    public static AdminUser Create(string username, string displayName, string? email, StaffRole role,
        string passwordHash, bool mustChangePassword)
    {
        if (string.IsNullOrWhiteSpace(username)) throw new ArgumentException("Username is required.", nameof(username));
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new ArgumentException("Password hash is required.", nameof(passwordHash));
        var now = DateTime.UtcNow;
        return new AdminUser
        {
            Id = Guid.CreateVersion7(),
            Username = username.Trim().ToLowerInvariant(),
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? username.Trim() : displayName.Trim(),
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant(),
            Role = role,
            PasswordHash = passwordHash,
            IsActive = true,
            MustChangePassword = mustChangePassword,
            CreatedAt = now,
            UpdatedAt = now,
            PasswordChangedAt = mustChangePassword ? null : now,
        };
    }

    /// <summary>Kiểm tra chính sách mật khẩu nhân viên. Trả null nếu đạt, ngược lại trả lý do (tiếng Anh ngắn).</summary>
    public static string? ValidatePassword(string? password, string username)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength) return $"Password must be at least {MinPasswordLength} characters.";
        if (password.Length > 128) return "Password must be at most 128 characters.";
        if (password.Contains(username, StringComparison.OrdinalIgnoreCase)) return "Password must not contain the username.";
        return null;
    }

    public bool IsLockedOut(DateTime nowUtc) => LockoutUntil.HasValue && LockoutUntil.Value > nowUtc;

    /// <summary>Gọi khi sai mật khẩu HOẶC sai mã 2FA.</summary>
    public void RegisterFailedLogin(DateTime nowUtc)
    {
        FailedLoginCount++;
        if (FailedLoginCount >= MaxFailedAttempts)
        {
            LockoutUntil = nowUtc.Add(LockoutDuration);
            FailedLoginCount = 0;
        }
        UpdatedAt = nowUtc;
    }

    /// <summary>Gọi khi hoàn tất đăng nhập (sau bước 2FA).</summary>
    public void RegisterSuccessfulLogin(DateTime nowUtc)
    {
        FailedLoginCount = 0;
        LockoutUntil = null;
        LastLoginAt = nowUtc;
        UpdatedAt = nowUtc;
    }

    public void ClearLockout() { FailedLoginCount = 0; LockoutUntil = null; UpdatedAt = DateTime.UtcNow; }

    public void ChangePassword(string newPasswordHash, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash)) throw new ArgumentException("Password hash is required.", nameof(newPasswordHash));
        PasswordHash = newPasswordHash;
        MustChangePassword = false;
        PasswordChangedAt = nowUtc;
        UpdatedAt = nowUtc;
    }

    /// <summary>Admin đặt lại mật khẩu tạm cho người khác ⇒ bắt đổi ở lần đăng nhập tới.</summary>
    public void SetTemporaryPassword(string tempPasswordHash, DateTime nowUtc)
    {
        PasswordHash = tempPasswordHash;
        MustChangePassword = true;
        UpdatedAt = nowUtc;
    }

    /// <summary>Nâng cấp thuật toán băm (F-034) — không đổi MustChangePassword.</summary>
    public void UpgradePasswordHash(string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash)) throw new ArgumentException("Password hash is required.", nameof(newPasswordHash));
        PasswordHash = newPasswordHash;
    }

    public void EnableTotp(string secretEnc, long usedStep, DateTime nowUtc)
    {
        TotpSecretEnc = secretEnc;
        TotpEnabledAt = nowUtc;
        TotpLastStep = usedStep;
        UpdatedAt = nowUtc;
    }

    public void ResetTotp() { TotpSecretEnc = null; TotpEnabledAt = null; TotpLastStep = null; UpdatedAt = DateTime.UtcNow; }

    /// <summary>Ghi nhận bước TOTP vừa dùng. Trả false nếu bước này (hoặc cũ hơn) đã dùng ⇒ chặn dùng lại mã.</summary>
    public bool TryUseTotpStep(long step)
    {
        if (TotpLastStep.HasValue && step <= TotpLastStep.Value) return false;
        TotpLastStep = step;
        return true;
    }

    public void UpdateProfile(string? displayName, string? email)
    {
        if (displayName != null && !string.IsNullOrWhiteSpace(displayName)) DisplayName = displayName.Trim();
        if (email != null) Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetRole(StaffRole role) { Role = role; UpdatedAt = DateTime.UtcNow; }
    public void SetActive(bool isActive) { IsActive = isActive; UpdatedAt = DateTime.UtcNow; }
}
```

### 4.3 Ba entity mới (khớp 01-CONTRACTS B.3–B.5)
- `StaffSession`: thuộc tính `Id, StaffId, TokenHash, CreatedAt, LastSeenAt, ExpiresAt, Ip, UserAgent, RevokedAt, RevokeReason`;
  `static Create(Guid staffId, string tokenHash, DateTime nowUtc, TimeSpan absoluteLifetime, string? ip, string? userAgent)`;
  `bool IsActive(DateTime nowUtc, TimeSpan idleTimeout) => RevokedAt == null && ExpiresAt > nowUtc && LastSeenAt.Add(idleTimeout) > nowUtc;`
  `void Touch(DateTime nowUtc)` (chỉ cập nhật nếu `nowUtc - LastSeenAt >= 60s` — trả bool đã cập nhật hay chưa);
  `void Revoke(string reason, DateTime nowUtc)` (không ghi đè nếu đã revoke).
  Cắt `UserAgent` 512, `Ip` 64.
- `StaffRecoveryCode`: `Id, StaffId, CodeHash, UsedAt, CreatedAt`; `static Create(Guid staffId, string codeHash)`; `void MarkUsed(DateTime)`.
- `StaffAuditLog`: thuộc tính theo B.5; `static Create(Guid? staffId, string? username, string action, bool success, string? entityType = null, string? entityId = null, string? summary = null, string? ip = null, string? userAgent = null)`; cắt summary 2000.
- Mọi `Id = Guid.CreateVersion7()`.

### 4.4 `StaffAuditActions` (Domain/Constants)
`public static class StaffAuditActions { public const string LoginPasswordOk = "login.password_ok"; … }` — đủ MỌI giá trị liệt kê ở 01-CONTRACTS B.5
(tên hằng PascalCase, giá trị đúng chuỗi). Với `region.*`, `checkpoint.*`: tạo `RegionCreated="region.created"`, `RegionUpdated`, `RegionDeleted`, `CheckpointCreated`, `CheckpointUpdated`, `CheckpointDeleted`.

### 4.5 `ApplicationDbContext`
- `DbSet<StaffSession> StaffSessions`, `DbSet<StaffRecoveryCode> StaffRecoveryCodes`, `DbSet<StaffAuditLog> StaffAuditLogs`.
- Khối `AdminUser` thay bằng: map đủ cột B.2 (`HasColumnName`), `Role` → `.HasConversion<string>().HasDefaultValue(StaffRole.Admin)`,
  `IsActive` default true, `MustChangePassword`/`FailedLoginCount` default, `UpdatedAt` `.HasDefaultValueSql("now()")`,
  `e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();`, `e.Ignore(x => x.TotpEnabled);`,
  index unique username (giữ tên `idx_admin_users_username`), index unique email có filter: `.HasFilter("email IS NOT NULL")` tên `idx_admin_users_email`,
  check constraint: `e.ToTable("admin_users", t => t.HasCheckConstraint("ck_admin_users_role", "role in ('Admin','Manager')"));`
- 3 bảng mới: tên bảng/cột đúng B.3–B.5, `ValueGeneratedNever` cho Id, FK `staff_id` → `admin_users.id` `OnDelete(DeleteBehavior.Cascade)` cho sessions & recovery codes,
  `StaffAuditLog` KHÔNG có FK. Index như hợp đồng (`idx_staff_sessions_token_hash` unique, `idx_staff_sessions_staff_id`, `idx_staff_sessions_expires_at`,
  `idx_staff_audit_logs_created_at` desc, `idx_staff_audit_logs_staff_id`, `idx_staff_audit_logs_action`).

### 4.6 Migration + dữ liệu cũ
```bash
cd backend
dotnet ef migrations add StaffAccountsAndRoles --project Infrastructure --startup-project WebApi
```
Mở file migration, CUỐI hàm `Up` thêm:
```csharp
migrationBuilder.Sql("UPDATE admin_users SET display_name = username WHERE display_name = '';");
migrationBuilder.Sql("UPDATE admin_users SET must_change_password = TRUE, role = 'Admin';");
```
Kiểm `Down` đảo ngược đúng (drop 3 bảng, drop cột). Migration không được chứa thay đổi bảng khác.

### 4.7 Seeder (thay `SeedAdminUserAsync` — xoá hàm cũ)
```csharp
private const string DevDefaultStaffPassword = "ChangeMe-Dev-2026!";

private static async Task SeedStaffBootstrapAsync(ApplicationDbContext db, bool isDevelopment)
{
    if (await db.AdminUsers.AnyAsync(a => a.Role == StaffRole.Admin && a.IsActive)) return;

    var username = Environment.GetEnvironmentVariable("ADMIN_BOOTSTRAP_USERNAME");
    var password = Environment.GetEnvironmentVariable("ADMIN_BOOTSTRAP_PASSWORD");
    var email    = Environment.GetEnvironmentVariable("ADMIN_BOOTSTRAP_EMAIL");

    if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
    {
        if (!isDevelopment)
        {
            Serilog.Log.Warning("No active Admin staff and ADMIN_BOOTSTRAP_USERNAME/PASSWORD not set — admin area has no account.");
            return;
        }
        username = "admin";
        password = DevDefaultStaffPassword;
    }

    var policyError = AdminUser.ValidatePassword(password, username);
    if (policyError != null)
    {
        Serilog.Log.Error("ADMIN_BOOTSTRAP_PASSWORD rejected: {Reason}", policyError);
        return;
    }

    var existing = await db.AdminUsers.FirstOrDefaultAsync(a => a.Username == username.Trim().ToLowerInvariant());
    if (existing != null) { existing.SetActive(true); existing.SetRole(StaffRole.Admin); await db.SaveChangesAsync(); return; }

    db.AdminUsers.Add(AdminUser.Create(username, "Quản trị hệ thống", email, StaffRole.Admin,
        Infrastructure.Services.PasswordHasher.Hash(password), mustChangePassword: true));
    await db.SaveChangesAsync();
}

private static async Task SeedDevManagerAsync(ApplicationDbContext db)
{
    if (await db.AdminUsers.AnyAsync(a => a.Role == StaffRole.Manager)) return;
    db.AdminUsers.Add(AdminUser.Create("manager", "Quản lý kinh doanh", null, StaffRole.Manager,
        Infrastructure.Services.PasswordHasher.Hash(DevDefaultStaffPassword), mustChangePassword: true));
    await db.SaveChangesAsync();
}
```
Trong `SeedAsync`: thay `await SeedAdminUserAsync(db);` bằng
```csharp
await SeedStaffBootstrapAsync(db, isDevelopment);
if (isDevelopment) await SeedDevManagerAsync(db);
```
(Đọc tên tham số thật của `SeedAsync` — có thể là `isDevelopment`.) Dùng EF Add thay vì SQL thô vì bảng có thêm cột.
Nếu seeder không có `using Serilog;` thì dùng `Serilog.Log` đầy đủ như trên.

### 4.8 Dọn phiên (MaintenanceCleanupService.RunOnceAsync)
Thêm:
```csharp
var sessions = await db.StaffSessions.Where(s => s.ExpiresAt < now.AddDays(-30)).ExecuteDeleteAsync(ct);
```
và đưa `sessions` vào dòng log.

### 4.9 Sửa test gọi `AdminUser.Create(` cũ
Ví dụ trong `AdminVerifyEmailTests`:
```csharp
db.AdminUsers.Add(Domain.Entities.AdminUser.Create(AdminUsername, AdminUsername, null, Domain.Enums.StaffRole.Admin,
    BCrypt.Net.BCrypt.HashPassword(AdminPassword, 4), mustChangePassword: false));
```
Không sửa logic test khác.

### 4.10 `.env.example`
```
# ── Nhân viên (admin) đầu tiên — chỉ dùng khi DB chưa có Admin hoạt động (V03) ──
# Mật khẩu >= 12 ký tự. Lần đăng nhập đầu sẽ bắt đổi mật khẩu + đăng ký 2FA.
ADMIN_BOOTSTRAP_USERNAME=
ADMIN_BOOTSTRAP_PASSWORD=
ADMIN_BOOTSTRAP_EMAIL=
```

## 5. Test — `Domain.Tests/Entities/AdminUserTests.cs`
1. `Create_NormalizesUsernameAndEmail` ("  Binh " → "binh", email lowercase).
2. `FiveFailures_LockForFifteenMinutes` (4 lần chưa khoá; lần 5 `IsLockedOut(now)` true, `IsLockedOut(now+16min)` false).
3. `SuccessfulLogin_ResetsCounterAndLockout`.
4. `TryUseTotpStep_RejectsSameOrOlderStep` (100 → true, 100 → false, 99 → false, 101 → true).
5. `ChangePassword_ClearsMustChange`; `SetTemporaryPassword_SetsMustChange`.
6. `ValidatePassword` — 11 ký tự → lỗi; 12 ký tự → null; chứa username (không phân biệt hoa thường) → lỗi.
7. `StaffSession_IsActive` — hết idle 31 phút → false; revoke → false; hết hạn tuyệt đối → false; `Touch` trong 30 s không đổi `LastSeenAt`.
Integration (thêm vào `WebApi.IntegrationTests/DemoAccountTests.cs`? KHÔNG — tạo `StaffSeedTests.cs`):
8. `DevelopmentSeed_CreatesAdminAndManager_MustChangePassword` — DB test có `admin` (role Admin) và `manager` (role Manager), cả hai `MustChangePassword = true`, KHÔNG có hash nào verify được với "123456".

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `cd backend && dotnet build backend.slnx` | 0 error |
| `dotnet test Domain.Tests/Domain.Tests.csproj --filter AdminUser` | PASS |
| `dotnet test WebApi.IntegrationTests/WebApi.IntegrationTests.csproj` | fail ≤ mốc (AdminVerifyEmailTests vẫn xanh) |
| `powershell ... scripts/migrate.ps1` rồi `docker exec vitale_db psql -U postgres -d vitale_db -c "select username, role, must_change_password, is_active from admin_users;"` | dòng cũ: role Admin, must_change_password = t |
| `docker exec vitale_db psql -U postgres -d vitale_db -c "\dt staff_*"` | 3 bảng |
| `grep -rn '"123456"' backend --include=*.cs \| grep -v Tests \| grep -v obj` | rỗng |

## 7. Commit
`feat(admin): V03 tài khoản nhân viên có role Admin/Manager, khoá đăng nhập, dữ liệu 2FA, bỏ seed admin/123456`

## 8. Bẫy thường gặp
- `Username` bị chuẩn hoá lowercase ⇒ login (V04) phải so sánh với `username.Trim().ToLowerInvariant()`.
- Login cũ `AdminController.Login` dùng `x.Username == req.Username` — sau task này user cũ có username lowercase sẵn ("admin") nên vẫn chạy; KHÔNG sửa controller ở task này.
- Đừng quên `ValueGeneratedNever()` cho Id các entity mới (bài học F-025/F5: thiếu là EF sinh UPDATE thay vì INSERT).
