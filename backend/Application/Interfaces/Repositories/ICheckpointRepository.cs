using Domain.Entities;

namespace Application.Interfaces.Repositories;

public interface ICheckpointRepository
{
    Task<Checkpoint?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Checkpoint>> GetAllActiveAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Checkpoint>> GetActiveAsync(CancellationToken ct = default);
    Task<IReadOnlyList<(Checkpoint Checkpoint, double DistanceMeters)>> GetNearbyAsync(decimal lat, decimal lng, int radiusMeters, int maxResults = 20, CancellationToken ct = default);

    /// <summary>
    /// Tra tên của nhiều checkpoint trong MỘT truy vấn.
    /// Id không tồn tại sẽ không xuất hiện trong dictionary trả về.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, string>> GetNamesByIdsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    /// <summary>V3-10: tất cả điểm published, kèm <see cref="Region"/>.ProvinceCode + <see cref="Checkpoint.Images"/>.</summary>
    Task<IReadOnlyList<Checkpoint>> GetPublishedWithDetailsAsync(CancellationToken ct = default);
}
