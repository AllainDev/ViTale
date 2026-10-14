using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces.Services;

/// <summary>V4-02: danh tính provider trả về. <c>EmailVerified</c> null = provider không gửi (Facebook) ⇒ coi như đã xác minh.</summary>
public record OAuthIdentity(OAuthProvider Provider, string ProviderUserId, string? Email, bool? EmailVerified, string? Name);

/// <summary>V4-02: chọn/tạo tài khoản + traveler cho một lần đăng nhập Google/Facebook.</summary>
public interface IOAuthSignInService
{
    /// <summary>Ném <c>AppException</c> mã <c>OAUTH_EMAIL_REQUIRED</c> / <c>OAUTH_EMAIL_UNVERIFIED</c>.</summary>
    Task<(PassportAccount Account, Traveler Traveler)> ResolveAsync(OAuthIdentity id, Traveler current, CancellationToken ct);

    /// <summary>Chuyển búp bê + tem của traveler ẩn danh sang traveler của tài khoản (dùng cả cho đăng nhập email).</summary>
    Task MigrateAnonymousDataAsync(Guid fromTravelerId, Guid toTravelerId, CancellationToken ct);
}
