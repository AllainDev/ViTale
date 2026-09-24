using Application.Interfaces.Repositories;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class GamificationProfileRepository : IGamificationProfileRepository
{
    private readonly ApplicationDbContext _db;

    public GamificationProfileRepository(ApplicationDbContext db) => _db = db;

    // F-024: các truy vấn có theo dõi phải xem Local TRƯỚC. Profile vừa Add trong
    // cùng request chưa có trong DB → nếu chỉ query DB, caller sẽ tạo profile thứ hai
    // (vi phạm unique user_id) hoặc bỏ sót cập nhật (CheckinsCount).
    public async Task<UserGamificationProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default) =>
        FindLocalProfile(userId)
        ?? await _db.UserGamificationProfiles.FirstOrDefaultAsync(p => p.UserId == userId, ct);

    public async Task<UserGamificationProfile?> GetByUserIdWithStampsAsync(Guid userId, CancellationToken ct = default)
    {
        var local = FindLocalProfile(userId);
        if (local is null)
        {
            return await _db.UserGamificationProfiles
                .Include(p => p.Stamps)
                .FirstOrDefaultAsync(p => p.UserId == userId, ct);
        }

        // Profile đã theo dõi nhưng có thể được nạp KHÔNG kèm Stamps → nạp bổ sung.
        // Profile mới (Added) chưa có tem nào trong DB nên không cần nạp.
        var entry = _db.Entry(local);
        if (entry.State != EntityState.Added)
        {
            var stamps = entry.Collection(p => p.Stamps);
            if (!stamps.IsLoaded) await stamps.LoadAsync(ct);
        }
        return local;
    }

    public Task<UserGamificationProfile?> GetByUserIdWithStampsReadOnlyAsync(Guid userId, CancellationToken ct = default) =>
        _db.UserGamificationProfiles
            .AsNoTracking()
            .Include(p => p.Stamps)
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

    public void Add(UserGamificationProfile profile) => _db.UserGamificationProfiles.Add(profile);

    public async Task<UserStamp?> GetStampAsync(Guid userId, Guid checkpointId, CancellationToken ct = default) =>
        _db.UserStamps.Local.FirstOrDefault(s => s.UserId == userId && s.CheckpointId == checkpointId)
        ?? await _db.UserStamps.FirstOrDefaultAsync(s => s.UserId == userId && s.CheckpointId == checkpointId, ct);

    public async Task<IReadOnlyList<UserStamp>> GetStampsInRegionAsync(
        Guid userId, string region, CancellationToken ct = default) =>
        await _db.UserStamps
            .Where(s => s.UserId == userId)
            .Join(_db.Checkpoints, s => s.CheckpointId, c => c.Id, (s, c) => new { Stamp = s, c.Region })
            .Where(x => x.Region == region)
            .Select(x => x.Stamp)
            .ToListAsync(ct);

    private UserGamificationProfile? FindLocalProfile(Guid userId) =>
        _db.UserGamificationProfiles.Local.FirstOrDefault(p => p.UserId == userId);

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // Dịch lỗi hạ tầng thành exception của Domain để tầng Application
            // không phải biết gì về EF Core hay Npgsql.
            throw new Domain.Exceptions.ConflictException(
                "A record with the same unique key already exists.");
        }
    }

    /// <summary>
    /// Nhận diện vi phạm ràng buộc unique bằng SQLSTATE 23505 của PostgreSQL,
    /// thay vì so khớp chuỗi trong message (vốn đổi theo locale và phiên bản).
    /// </summary>
    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is Npgsql.PostgresException { SqlState: "23505" };
}
