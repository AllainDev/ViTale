using Domain.Entities;

namespace Application.Interfaces.Repositories;

public interface ICheckinRecordRepository
{
    Task<bool> ExistsAsync(Guid travelerId, Guid checkpointId, Guid clientGeneratedId, CancellationToken ct = default);
    Task<CheckinRecord> CreateAsync(CheckinRecord record, CancellationToken ct = default);
    Task<IReadOnlyList<CheckinRecord>> GetByTravelerIdAsync(Guid travelerId, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> GetVisitedCheckpointIdsAsync(Guid travelerId, CancellationToken ct = default);

    /// <summary>
    /// Đưa bản ghi vào theo dõi nhưng KHÔNG ghi DB ngay.
    /// Dùng khi cần gộp nhiều thay đổi vào một lần SaveChanges duy nhất.
    /// </summary>
    void Add(CheckinRecord record);

    /// <summary>
    /// Bản ghi check-in GPS gần nhất của traveler có toạ độ khác 0 (dùng để
    /// phát hiện di chuyển bất khả thi).
    /// </summary>
    Task<CheckinRecord?> GetLastGpsCheckinAsync(Guid travelerId, CancellationToken ct = default);
}
