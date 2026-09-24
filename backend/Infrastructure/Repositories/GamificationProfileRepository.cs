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

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}
