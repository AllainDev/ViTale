using Domain.Entities;

namespace Application.Interfaces.Repositories;

/// <summary>
/// Outbound port cho phần lưu trữ dữ liệu gamification.
/// Trả về kiểu thuần — tầng Application không biết gì về EF Core.
/// </summary>
public interface IGamificationProfileRepository
{
    /// <summary>Lấy profile (có theo dõi thay đổi) — KHÔNG kèm Stamps.</summary>
    Task<UserGamificationProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Lấy profile (có theo dõi thay đổi) KÈM danh sách Stamps.</summary>
    Task<UserGamificationProfile?> GetByUserIdWithStampsAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Lấy profile CHỈ ĐỌC kèm Stamps — dùng cho màn hình hiển thị.</summary>
    Task<UserGamificationProfile?> GetByUserIdWithStampsReadOnlyAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Đưa profile mới vào theo dõi. Chưa ghi DB cho tới khi gọi SaveChangesAsync.</summary>
    void Add(UserGamificationProfile profile);

    /// <summary>Lấy một tem cụ thể (có theo dõi thay đổi).</summary>
    Task<UserStamp?> GetStampAsync(Guid userId, Guid checkpointId, CancellationToken ct = default);

    /// <summary>
    /// Các tem của user thuộc checkpoint nằm trong <paramref name="region"/>.
    /// Trả về entity CÓ theo dõi thay đổi để caller đánh dấu thưởng doll.
    /// </summary>
    Task<IReadOnlyList<UserStamp>> GetStampsInRegionAsync(
        Guid userId, string region, CancellationToken ct = default);

    /// <summary>Ghi mọi thay đổi đang theo dõi xuống DB.</summary>
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
