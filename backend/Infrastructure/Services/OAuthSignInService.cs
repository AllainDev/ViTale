using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// V4-02: chọn/tạo tài khoản + traveler cho đăng nhập Google/Facebook (tách khỏi AuthController để test được).
/// Chọn traveler dùng 1 quy tắc chung như đăng nhập email: tài khoản đã có traveler ⇒ dùng nó
/// (traveler hiện tại ẩn danh thì chuyển dữ liệu sang); chưa có ⇒ gắn traveler hiện tại nếu ẩn danh,
/// không thì tạo traveler mới (không lấy traveler đang thuộc tài khoản khác — N3).
/// </summary>
public class OAuthSignInService : IOAuthSignInService
{
    private readonly ApplicationDbContext _db;
    private readonly IPassportAccountRepository _accounts;
    private readonly ITravelerRepository _travelers;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly ILogger<OAuthSignInService> _logger;

    public OAuthSignInService(
        ApplicationDbContext db,
        IPassportAccountRepository accounts,
        ITravelerRepository travelers,
        IRefreshTokenRepository refreshTokens,
        ILogger<OAuthSignInService> logger)
    {
        _db = db;
        _accounts = accounts;
        _travelers = travelers;
        _refreshTokens = refreshTokens;
        _logger = logger;
    }

    public async Task<(PassportAccount Account, Traveler Traveler)> ResolveAsync(OAuthIdentity id, Traveler current, CancellationToken ct)
    {
        var account = await _accounts.GetByProviderAsync(id.Provider.ToString(), id.ProviderUserId, ct);
        if (account == null)
        {
            if (string.IsNullOrWhiteSpace(id.Email))
                throw new AppException("OAUTH_EMAIL_REQUIRED", 400, "The provider did not share an email address.");
            if (id.EmailVerified == false)
                throw new AppException("OAUTH_EMAIL_UNVERIFIED", 400, "The provider email address is not verified.");

            account = await _accounts.GetByEmailAsync(id.Email, ct);
            if (account == null)
            {
                account = PassportAccount.CreateWithOAuth(id.Provider, id.ProviderUserId, id.Email, id.Name);
                await _accounts.CreateAsync(account, ct);
            }
            else
            {
                if (!account.IsEmailVerified)
                {
                    // S1: người đăng ký trước chưa chứng minh sở hữu email ⇒ chủ thật lấy lại tài khoản.
                    account.ClaimByOAuth(id.Provider, id.ProviderUserId);
                    await RevokeAndUnlinkTravelersAsync(account.Id, ct);
                    _logger.LogWarning("Unverified account {AccountId} claimed by OAuth {Provider}", account.Id, id.Provider);
                }
                else if (account.OAuthProvider == null)
                {
                    account.LinkOAuthProvider(id.Provider, id.ProviderUserId);
                }
                // Tài khoản đã có provider khác ⇒ cho vào vì email khớp (như cũ).

                if (string.IsNullOrEmpty(account.FullName) && !string.IsNullOrEmpty(id.Name))
                    account.UpdateFullName(id.Name);

                await _accounts.UpdateAsync(account, ct);
            }
        }

        return (account, await PickTravelerAsync(account.Id, current, ct));
    }

    private async Task<Traveler> PickTravelerAsync(Guid accountId, Traveler current, CancellationToken ct)
    {
        var linked = await _travelers.GetByLinkedAccountIdAsync(accountId, ct);
        if (linked != null)
        {
            if (current.IsAnonymous && current.Id != linked.Id)
                await MigrateAnonymousDataAsync(current.Id, linked.Id, ct);
            return linked;
        }

        var traveler = current;
        if (!traveler.IsAnonymous)
        {
            traveler = Traveler.CreateAnonymous(Guid.NewGuid().ToString("N")[..12]);
            await _travelers.CreateAsync(traveler, ct);
        }
        traveler.LinkAccount(accountId);
        await _travelers.UpdateAsync(traveler, ct);
        return traveler;
    }

    /// <summary>Thu hồi mọi phiên rồi gỡ mọi traveler khỏi tài khoản (cùng cách AccountSessionRevoker, lớp đó ở WebApi).</summary>
    private async Task RevokeAndUnlinkTravelersAsync(Guid accountId, CancellationToken ct)
    {
        var travelerIds = await _db.Travelers.Where(t => t.LinkedAccountId == accountId).Select(t => t.Id).ToListAsync(ct);
        foreach (var travelerId in travelerIds) await _refreshTokens.RevokeAllForTravelerAsync(travelerId, ct);
        await _db.Travelers
            .Where(t => t.LinkedAccountId == accountId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.LinkedAccountId, (Guid?)null)
                .SetProperty(t => t.IsAnonymous, true), ct);
    }

    /// <summary>
    /// Migrates DollTokens claimed by an anonymous traveler to the user's persistent traveler.
    /// Also re-parents the UserGamificationProfile rows if present.
    /// This prevents doll loss after logout → login.
    /// </summary>
    public async Task MigrateAnonymousDataAsync(Guid fromTravelerId, Guid toTravelerId, CancellationToken ct)
    {
        if (fromTravelerId == toTravelerId) return;

        // Migrate unclaimed / claimed-but-not-used doll tokens
        var orphanedDollTokens = await _db.DollTokens
            .Where(t => t.UserId == fromTravelerId && t.RevokedAt == null)
            .ToListAsync(ct);

        if (orphanedDollTokens.Count > 0)
        {
            foreach (var token in orphanedDollTokens)
            {
                token.ReassignUser(toTravelerId);
            }
            _logger.LogInformation(
                "Migrated {Count} doll token(s) from anonymous traveler {From} to persistent traveler {To}",
                orphanedDollTokens.Count, fromTravelerId, toTravelerId);
        }

        // Migrate UserStamps that belong to the anonymous traveler
        var orphanedStamps = await _db.UserStamps
            .Where(s => s.UserId == fromTravelerId)
            .ToListAsync(ct);

        if (orphanedStamps.Count > 0)
        {
            // F-026: user_stamps.user_id là FK tới user_gamification_profiles.user_id,
            // nên traveler đích PHẢI có profile trước khi nhận tem — nếu không,
            // SaveChanges vi phạm FK và cả lượt đăng nhập lỗi 500.
            var targetProfile = await _db.UserGamificationProfiles
                .FirstOrDefaultAsync(p => p.UserId == toTravelerId, ct);
            if (targetProfile == null)
            {
                targetProfile = UserGamificationProfile.Create(toTravelerId);
                _db.UserGamificationProfiles.Add(targetProfile);
            }

            // Only migrate stamps for checkpoints the persistent traveler hasn't visited yet
            var existingCheckpointIds = await _db.UserStamps
                .Where(s => s.UserId == toTravelerId)
                .Select(s => s.CheckpointId)
                .ToHashSetAsync(ct);

            var moved = 0;
            foreach (var stamp in orphanedStamps)
            {
                if (existingCheckpointIds.Contains(stamp.CheckpointId)) continue;
                stamp.ReassignUser(toTravelerId);
                targetProfile.IncrementStamps();
                moved++;
            }
            _logger.LogInformation(
                "Migrated {Count} stamp(s) from anonymous traveler {From} to persistent traveler {To}",
                moved, fromTravelerId, toTravelerId);
        }

        await _db.SaveChangesAsync(ct);
    }
}
