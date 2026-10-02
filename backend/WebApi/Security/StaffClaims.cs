namespace WebApi.Security;

/// <summary>Claim type name nhân viên (D2). Đặt tên giống nhau giữa V01 ResolveActor (đọc staffId) và V04 scheme.</summary>
public static class StaffClaims
{
    public const string StaffId = "sid_staff";
    public const string SessionId = "sid_session";
    public const string MustChangePassword = "sid_mcp";
}

public static class StaffPolicies
{
    public const string AnyStaff = "staff.any";
    public const string Admin = "staff.admin";
    public const string Manager = "staff.manager";
}