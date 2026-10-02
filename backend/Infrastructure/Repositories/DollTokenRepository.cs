using Application.Interfaces.Repositories;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class DollTokenRepository : IDollTokenRepository
{
    private readonly ApplicationDbContext _db;

    public DollTokenRepository(ApplicationDbContext db) => _db = db;

    public Task<bool> OwnsDollInRegionAsync(Guid userId, Guid? regionId, string region, CancellationToken ct = default) =>
        _db.DollTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .Join(
                _db.Products.Where(p => p.ProductType == ProductType.Doll),
                t => t.DollId,
                p => p.Id,
                (t, p) => p)
            .AnyAsync(p => (regionId != null && p.RegionId == regionId) || p.Region == region, ct);
}
