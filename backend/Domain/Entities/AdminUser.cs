using Domain.Enums;

namespace Domain.Entities;

/// <summary>Tài khoản NHÂN VIÊN (tên lớp giữ "AdminUser" để không đổi bảng).
/// Role: Admin (kỹ thuật) hoặc Manager (kinh doanh). Chi tiết ở D1, schema ở B.2.</summary>
public class AdminUser
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    public const int MinPasswordLength = 12;
    public const int MaxPasswordLength = 128;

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

    /// <summary>Tính toán — KHÔNG map xuống cột (01-CONTRACTS B.2: totp_secret_enc + totp_enabled_at là nguồn sự thật).</summary>
    public bool TotpEnabled => TotpEnabledAt.HasValue && TotpSecretEnc != null;

    // Navigation (V04)
    public ICollection<StaffSession> StaffSessions { get; private set; } = new List<StaffSession>();
    public ICollection<StaffRecoveryCode> RecoveryCodes { get; private set; } = new List<StaffRecoveryCode>();

    protected AdminUser() { }

    public static AdminUser Create(string username, string displayName, string? email, StaffRole role,
        string passwordHash, bool mustChangePassword)
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new ArgumentException("Username is required.", nameof(username));
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash is required.", nameof(passwordHash));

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
        if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
            return $"Password must be at least {MinPasswordLength} characters.";
        if (password.Length > MaxPasswordLength)
            return $"Password must be at most {MaxPasswordLength} characters.";
        if (!string.IsNullOrEmpty(username)
            && password.Contains(username, StringComparison.OrdinalIgnoreCase))
            return "Password must not contain the username.";
        return null;
    }

    public bool IsLockedOut(DateTime nowUtc) =>
        LockoutUntil.HasValue && LockoutUntil.Value > nowUtc;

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

    public void ClearLockout()
    {
        FailedLoginCount = 0;
        LockoutUntil = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ChangePassword(string newPasswordHash, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash))
            throw new ArgumentException("Password hash is required.", nameof(newPasswordHash));
        PasswordHash = newPasswordHash;
        MustChangePassword = false;
        PasswordChangedAt = nowUtc;
        UpdatedAt = nowUtc;
    }

    /// <summary>Admin đặt mật khẩu tạm cho người khác ⇒ bắt đổi ở lần đăng nhập tới.</summary>
    public void SetTemporaryPassword(string tempPasswordHash, DateTime nowUtc)
    {
        PasswordHash = tempPasswordHash;
        MustChangePassword = true;
        UpdatedAt = nowUtc;
    }

    /// <summary>Nâng cấp thuật toán băm (F-034) — không đổi MustChangePassword.</summary>
    public void UpgradePasswordHash(string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash))
            throw new ArgumentException("Password hash is required.", nameof(newPasswordHash));
        PasswordHash = newPasswordHash;
    }

    public void EnableTotp(string secretEnc, long usedStep, DateTime nowUtc)
    {
        TotpSecretEnc = secretEnc;
        TotpEnabledAt = nowUtc;
        TotpLastStep = usedStep;
        UpdatedAt = nowUtc;
    }

    public void ResetTotp()
    {
        TotpSecretEnc = null;
        TotpEnabledAt = null;
        TotpLastStep = null;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>Ghi nhận bước TOTP vừa dùng. Trả false nếu bước này (hoặc cũ hơn) đã dùng ⇒ chặn dùng lại mã.</summary>
    public bool TryUseTotpStep(long step)
    {
        if (TotpLastStep.HasValue && step <= TotpLastStep.Value) return false;
        TotpLastStep = step;
        return true;
    }

    public void UpdateProfile(string? displayName, string? email)
    {
        if (displayName != null && !string.IsNullOrWhiteSpace(displayName))
            DisplayName = displayName.Trim();
        if (email != null)
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetRole(StaffRole role)
    {
        Role = role;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        UpdatedAt = DateTime.UtcNow;
    }
}