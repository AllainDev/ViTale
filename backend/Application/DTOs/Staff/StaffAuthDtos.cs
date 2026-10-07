namespace Application.DTOs.Staff;

public sealed record StaffLoginRequest(string Username, string Password);
public sealed record StaffCodeRequest(string ChallengeId, string Code);
public sealed record StaffChangePasswordRequest(string CurrentPassword, string NewPassword);
public sealed record StaffRecoveryRegenerateRequest(string Code);
public sealed record StaffLoginStep(string Step, string ChallengeId, string? OtpauthUri = null, string? Secret = null);
public sealed record StaffMe(
    Guid Id, string Username, string DisplayName, string? Email, string Role,
    bool MustChangePassword, bool TotpEnabled, DateTime SessionExpiresAt);
public sealed record StaffSessionDto(
    Guid Id, DateTime CreatedAt, DateTime LastSeenAt, DateTime ExpiresAt,
    string? Ip, string? UserAgent, bool IsCurrent);
/// <summary>Kết quả bước cuối: phiên mới (chuỗi thô để đặt cookie) + thông tin.</summary>
public sealed record StaffSessionIssued(string RawToken, DateTime ExpiresAt, StaffMe Me, IReadOnlyList<string>? RecoveryCodes);
/// <summary>Kết quả xác thực cookie.</summary>
public sealed record StaffPrincipalInfo(
    Guid StaffId, Guid SessionId, string Username, string Role,
    bool MustChangePassword, DateTime ExpiresAt);