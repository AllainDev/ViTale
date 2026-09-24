using Application.Interfaces.Repositories;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class GamificationProfileRepository : IGamificationProfileRepository
{
    private readonly ApplicationDbContext _db;

    public GamificationProfileRepository(ApplicationDbContext db) => _db = db;

    public Task<UserGamificationProfile?> GetByUserIdAsync(Guid userId, CancellationToken ct = default) =>
        _db.UserGamificationProfiles.FirstOrDefaultAsync(p => p.UserId == userId, ct);

    public Task<UserGamificationProfile?> GetByUserIdWithStampsAsync(Guid userId, CancellationToken ct = default) =>
        _db.UserGamificationProfiles
            .Include(p => p.Stamps)
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

    public Task<UserGamificationProfile?> GetByUserIdWithStampsReadOnlyAsync(Guid userId, CancellationToken ct = default) =>
        _db.UserGamificationProfiles
            .AsNoTracking()
            .Include(p => p.Stamps)
            .FirstOrDefaultAsync(p => p.UserId == userId, ct);

    public void Add(UserGamificationProfile profile) => _db.UserGamificationProfiles.Add(profile);

    public Task<UserStamp?> GetStampAsync(Guid userId, Guid checkpointId, CancellationToken ct = default) =>
        _db.UserStamps.FirstOrDefaultAsync(s => s.UserId == userId && s.CheckpointId == checkpointId, ct);

    public async Task<IReadOnlyList<UserStamp>> GetStampsInRegionAsync(
        Guid userId, string region, CancellationToken ct = default) =>
        await _db.UserStamps
            .Where(s => s.UserId == userId)
            .Join(_db.Checkpoints, s => s.CheckpointId, c => c.Id, (s, c) => new { Stamp = s, c.Region })
            .Where(x => x.Region == region)
            .Select(x => x.Stamp)
            .ToListAsync(ct);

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
