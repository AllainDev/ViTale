using Domain.Enums;
using Domain.Common;

namespace Domain.Entities;

public class PassportAccount
{
    public Guid Id { get; private set; }
    
    // OAuth fields (nullable for email/password accounts)
    public OAuthProvider? OAuthProvider { get; private set; }
    public string? OAuthUserId { get; private set; }
    
    // Email/Password fields
    public string Email { get; private set; } = string.Empty;
    public string? PasswordHash { get; private set; }
    public string? FullName { get; private set; }

    /// <summary>Khoá R2 của ảnh đại diện (mỗi tài khoản 1 ảnh); null ⇒ ảnh mặc định.</summary>
    public string? AvatarKey { get; private set; }
    
    // Email verification
    public bool IsEmailVerified { get; private set; }
    public string? EmailVerificationToken { get; private set; }
    public DateTime? EmailVerificationTokenExpiresAt { get; private set; }
    
    // Password reset
    public string? PasswordResetToken { get; private set; }
    public DateTime? PasswordResetTokenExpiresAt { get; private set; }
    
    // Account status
    public DateTime CreatedAt { get; private set; }
    public bool IsLocked { get; private set; }
    public string? LockReason { get; private set; }
    public DateTime? LockedAt { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public DateTime? AnonymizedAt { get; private set; }
    public DateTime? LastLoginAt { get; private set; }

    protected PassportAccount() { }

    // OAuth account creation
    public static PassportAccount CreateWithOAuth(OAuthProvider provider, string oAuthUserId, string email, string? fullName = null)
    {
        return new PassportAccount
        {
            Id = Guid.CreateVersion7(),
            OAuthProvider = provider,
            OAuthUserId = oAuthUserId,
            Email = (email ?? string.Empty).Trim().ToLowerInvariant(), // V4-23: email luôn chữ thường ⇒ tra bằng chỉ mục unique
            FullName = fullName,
            IsEmailVerified = true, // OAuth providers verify email
            CreatedAt = DateTime.UtcNow,
            IsLocked = false
        };
    }

    // Email/Password account creation
    public static PassportAccount CreateWithEmailPassword(string email, string passwordHash, string fullName)
    {
        var account = new PassportAccount
        {
            Id = Guid.CreateVersion7(),
            Email = (email ?? string.Empty).Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            FullName = fullName,
            IsEmailVerified = false, // F-032: phải xác minh qua link email trước khi đăng nhập
            CreatedAt = DateTime.UtcNow,
            IsLocked = false
        };
        // V4-26: token xác minh do nơi gửi thư sinh (GenerateEmailVerificationToken trả token gốc để gửi đi).
        return account;
    }

    public void LinkOAuthProvider(OAuthProvider provider, string oAuthUserId)
    {
        if (OAuthProvider != null)
            throw new InvalidOperationException("Account is already linked to an OAuth provider.");

        OAuthProvider = provider;
        OAuthUserId = oAuthUserId;
        IsEmailVerified = true;
    }

    /// <summary>
    /// V4-02 (S1): chủ thật của email đăng nhập Google/Facebook vào tài khoản người khác đăng ký trước mà
    /// CHƯA xác minh ⇒ bỏ mật khẩu + token của người đăng ký trước. Caller phải thu hồi phiên và gỡ traveler cũ.
    /// </summary>
    public void ClaimByOAuth(OAuthProvider provider, string oAuthUserId)
    {
        if (IsEmailVerified)
            throw new InvalidOperationException("Only an unverified account can be claimed by OAuth.");

        PasswordHash = null;
        EmailVerificationToken = null;
        EmailVerificationTokenExpiresAt = null;
        PasswordResetToken = null;
        PasswordResetTokenExpiresAt = null;
        OAuthProvider = provider;
        OAuthUserId = oAuthUserId;
        IsEmailVerified = true;
    }

    /// <summary>V4-26: trả token gốc (chỉ để gửi email, hạn 24 giờ); DB chỉ giữ SHA-256 của nó.</summary>
    public string GenerateEmailVerificationToken()
    {
        var raw = TokenHash.NewRaw();
        EmailVerificationToken = TokenHash.Sha256Hex(raw);
        EmailVerificationTokenExpiresAt = DateTime.UtcNow.AddHours(24);
        return raw;
    }

    public bool VerifyEmail(string token)
    {
        if (IsEmailVerified)
            return false;

        if (!TokenHash.Matches(token, EmailVerificationToken))
            return false;

        if (EmailVerificationTokenExpiresAt == null || DateTime.UtcNow > EmailVerificationTokenExpiresAt)
            return false;

        MarkEmailVerified();
        return true;
    }

    /// <summary>
    /// Đánh dấu user đã xác thực email mà không cần kiểm tra token.
    /// Dùng khi admin kích hoạt hộ người dùng qua endpoint admin.
    /// </summary>
    public void MarkEmailVerified()
    {
        IsEmailVerified = true;
        EmailVerificationToken = null;
        EmailVerificationTokenExpiresAt = null;
    }

    /// <summary>V4-26: trả token gốc (chỉ để gửi email, hạn 2 giờ); DB chỉ giữ SHA-256 của nó.</summary>
    public string GeneratePasswordResetToken()
    {
        var raw = TokenHash.NewRaw();
        PasswordResetToken = TokenHash.Sha256Hex(raw);
        PasswordResetTokenExpiresAt = DateTime.UtcNow.AddHours(2);
        return raw;
    }

    public bool ResetPassword(string token, string newPasswordHash)
    {
        if (!TokenHash.Matches(token, PasswordResetToken))
            return false;

        if (PasswordResetTokenExpiresAt == null || DateTime.UtcNow > PasswordResetTokenExpiresAt)
            return false;

        PasswordHash = newPasswordHash;
        PasswordResetToken = null;
        PasswordResetTokenExpiresAt = null;
        return true;
    }

    public void UpdateFullName(string fullName)
    {
        FullName = fullName;
    }

    public void ChangePassword(string newPasswordHash)
    {
        PasswordHash = newPasswordHash;
    }

    public void UpdateLastLogin()
    {
        LastLoginAt = DateTime.UtcNow;
    }

    public void Lock()
    {
        IsLocked = true;
        LockedAt ??= DateTime.UtcNow;
    }

    public void Unlock()
    {
        IsLocked = false;
        LockReason = null;
        LockedAt = null;
    }

    public bool IsDeleted => DeletedAt.HasValue;

    /// <summary>V15: khoá với lý do 1–300 (B.12).</summary>
    public void LockWithReason(string reason, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reason is required.", nameof(reason));
        var r = reason.Trim();
        if (r.Length is < 1 or > 300) throw new ArgumentException("Reason must be 1-300 characters.", nameof(reason));
        IsLocked = true;
        LockReason = r;
        LockedAt = nowUtc;
    }

    public void UnlockAccount()
    {
        if (IsDeleted) throw new InvalidOperationException("Account is deleted.");
        Unlock();
    }

    public void SoftDelete(DateTime nowUtc)
    {
        DeletedAt = nowUtc;
        IsLocked = true;
        LockReason ??= "deleted";
        LockedAt ??= nowUtc;
    }

    public void Restore()
    {
        if (AnonymizedAt.HasValue) throw new InvalidOperationException("Cannot restore an anonymized account.");
        DeletedAt = null;
        IsLocked = false;
        LockReason = null;
        LockedAt = null;
    }

    /// <summary>Đặt (hoặc xoá khi null) ảnh đại diện; trả khoá cũ để caller xoá file trên R2.</summary>
    public string? SetAvatar(string? key)
    {
        var old = AvatarKey;
        AvatarKey = key;
        return old;
    }

    public void Anonymize(DateTime nowUtc)
    {
        if (!IsDeleted) throw new InvalidOperationException("Must soft-delete before anonymize.");
        FullName = null;
        AvatarKey = null;
        PasswordHash = null;
        OAuthProvider = null;
        OAuthUserId = null;
        EmailVerificationToken = null;
        EmailVerificationTokenExpiresAt = null;
        PasswordResetToken = null;
        PasswordResetTokenExpiresAt = null;
        Email = $"deleted-{Id:N}@anonymized.invalid";
        AnonymizedAt = nowUtc;
    }

    /// <summary>Trả token xác minh gốc cho email mới (V4-26).</summary>
    public string ChangeEmailByAdmin(string newEmail)
    {
        var e = (newEmail ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(e) || e.Length > 254 || !e.Contains('@'))
            throw new ArgumentException("Invalid email.", nameof(newEmail));
        Email = e;
        IsEmailVerified = false;
        return GenerateEmailVerificationToken();
    }

    /// <summary>V15: tạo user mới qua admin — không đặt password, sinh link đặt lại hạn 72 h (V4-26: token gốc qua <paramref name="rawResetToken"/>).</summary>
    public static PassportAccount CreateByAdmin(string email, string? fullName, out string rawResetToken)
    {
        var e = (email ?? string.Empty).Trim().ToLowerInvariant();
        if (e.Length is 0 or > 254 || !e.Contains('@'))
            throw new ArgumentException("Invalid email.", nameof(email));
        var a = new PassportAccount
        {
            Id = Guid.CreateVersion7(),
            Email = e,
            FullName = string.IsNullOrWhiteSpace(fullName) ? null : fullName.Trim(),
            IsEmailVerified = false,
            CreatedAt = DateTime.UtcNow,
            IsLocked = false,
        };
        rawResetToken = TokenHash.NewRaw();
        a.PasswordResetToken = TokenHash.Sha256Hex(rawResetToken);
        a.PasswordResetTokenExpiresAt = DateTime.UtcNow.AddHours(72);
        return a;
    }
}

