using Infrastructure.Persistence;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace WebApi.Controllers.Admin;

/// <summary>V15: thu hồi refresh token của mọi traveler có <c>LinkedAccountId == accountId</c>.</summary>
public sealed class AccountSessionRevoker
{
    private readonly ApplicationDbContext _db;
    private readonly IRefreshTokenRepository _refreshTokens;

    public AccountSessionRevoker(ApplicationDbContext db, IRefreshTokenRepository refreshTokens)
    {
        _db = db;
        _refreshTokens = refreshTokens;
    }

    /// <summary>Thu hồi mọi phiên còn hiệu lực của tất cả traveler liên kết với tài khoản. Trả tổng số đã thu hồi.</summary>
    public async Task<int> RevokeAllAsync(Guid accountId, CancellationToken ct)
    {
        var travelerIds = await _db.Travelers.Where(t => t.LinkedAccountId == accountId).Select(t => t.Id).ToListAsync(ct);
        if (travelerIds.Count == 0) return 0;
        var total = await _db.RefreshTokens
            .Where(t => travelerIds.Contains(t.TravelerId) && t.RevokedAt == null)
            .CountAsync(ct);
        foreach (var id in travelerIds) await _refreshTokens.RevokeAllForTravelerAsync(id, ct);
        return total;
    }
}