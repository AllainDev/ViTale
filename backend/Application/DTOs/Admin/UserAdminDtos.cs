namespace Application.DTOs.Admin;

/// <summary>V15: DTO cho admin người dùng (01-CONTRACTS C.2). Tuyệt đối KHÔNG chứa passwordHash/token.</summary>
public sealed record UserListItem(
    Guid Id, string Email, string? FullName, string? Provider,
    bool IsEmailVerified, bool IsLocked, bool IsDeleted, string? LockReason,
    int DollCount, DateTime CreatedAt, DateTime? LastLoginAt);

public sealed record UserDetail(
    Guid Id, string Email, string? FullName, string? Provider,
    bool IsEmailVerified, bool IsLocked, string? LockReason, DateTime? LockedAt,
    bool IsDeleted, DateTime? DeletedAt, DateTime? AnonymizedAt,
    int DollCount, DateTime CreatedAt, DateTime? LastLoginAt,
    Guid? TravelerId, int Xp, int Level, int StampCount, int CheckinCount, int ActiveSessionCount,
    IReadOnlyList<UserDollSummary> Dolls,
    IReadOnlyList<UserRequestSummary> Requests);

public sealed record UserDollSummary(Guid TokenId, Guid ProductId, string Name, DateTime ClaimedAt);

public sealed record UserRequestSummary(Guid Id, string Code, string Type, string Status, DateTime CreatedAt);

public sealed record CreateUserBody(string? Email, string? FullName, bool SendInvite = true);

public sealed record UpdateUserBody(string? FullName, string? Email);

public sealed record LockUserBody(string? Reason);

public sealed record DetachDollBody(string? Reason);

public sealed record AnonymizeUserBody(string? Confirm);

public sealed record CreateStaffBody(string? Username, string? DisplayName, string? Email, string? Role);

public sealed record StaffCreatedResponse(Guid Id, string Username, string TemporaryPassword);

public sealed record UpdateStaffBody(string? DisplayName, string? Email, string? Role, bool? IsActive);

public sealed record StaffListItem(Guid Id, string Username, string DisplayName, string? Email, string Role, bool IsActive, bool IsLockedOut, DateTime CreatedAt, DateTime? LastLoginAt,
    bool TotpEnabled, bool MustChangePassword);

public sealed record StaffSessionItem(Guid Id, DateTime CreatedAt, DateTime LastSeenAt, DateTime ExpiresAt, string? Ip, string? UserAgent);
