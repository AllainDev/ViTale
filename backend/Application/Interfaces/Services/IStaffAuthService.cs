using Application.DTOs.Staff;

namespace Application.Interfaces.Services;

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