using Application.DTOs.Dolls;

namespace Application.Interfaces.Services;

/// <summary>
/// V10: nơi DUY NHẤT chứa logic mở khoá búp bê bằng mã QR, danh sách búp bê của khách
/// và búp bê đang chọn. Lỗi nghiệp vụ ném <c>Domain.Exceptions.AppException</c> (01-CONTRACTS A.1).
/// </summary>
public interface IDollOwnershipService
{
    Task<ClaimDollResponse> ClaimAsync(Guid travelerId, string rawToken, string? clientIp, CancellationToken ct);
    Task<MyDollsResponse> GetMineAsync(Guid travelerId, CancellationToken ct);
    Task SetActiveAsync(Guid travelerId, Guid productId, CancellationToken ct);
}
