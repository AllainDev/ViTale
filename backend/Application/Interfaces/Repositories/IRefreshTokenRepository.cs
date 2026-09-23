using Domain.Entities;

namespace Application.Interfaces.Repositories;

public interface IRefreshTokenRepository
{
    /// <summary>Tìm theo hash, KHÔNG lọc trạng thái — cần bản ghi đã thu hồi để phát hiện token reuse.</summary>
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default);

    Task AddAsync(RefreshToken token, CancellationToken ct = default);

    /// <summary>Lưu các thay đổi đang được EF theo dõi (revoke, rotation).</summary>
    Task SaveChangesAsync(CancellationToken ct = default);

    /// <summary>Thu hồi MỌI token còn hiệu lực của một traveler (logout-all, đổi mật khẩu, phát hiện token reuse).</summary>
    Task RevokeAllForTravelerAsync(Guid travelerId, CancellationToken ct = default);

    /// <summary>Xoá vĩnh viễn các token đã hết hạn trước mốc thời gian. Trả về số bản ghi đã xoá.</summary>
    Task<int> DeleteExpiredBeforeAsync(DateTime cutoffUtc, CancellationToken ct = default);
}
