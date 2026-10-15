using Microsoft.AspNetCore.Authorization;
using Infrastructure.Persistence;
using WebApi.Security;
using Application.DTOs.Admin;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace WebApi.Controllers.Admin;

/// <summary>V15: admin người dùng — chỉ role Admin (01-CONTRACTS C.2). Tuyệt đối không trả passwordHash / token.</summary>
[Route("api/v1/admin/users")]
[Authorize(Policy = StaffPolicies.Admin)]
public class UsersController : StaffControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IEmailService _email;
    private readonly IStaffAudit _audit;
    private readonly AccountSessionRevoker _sessionRevoker;
    private readonly ISubscriptionService _subs;

    private readonly IStorageService _storage;
    private readonly AccountDataEraser _eraser;

    public UsersController(ApplicationDbContext db, IEmailService email, IStaffAudit audit, AccountSessionRevoker sessionRevoker,
        ISubscriptionService subs, IStorageService storage, AccountDataEraser eraser)
    {
        _storage = storage;
        _eraser = eraser;
        _db = db;
        _email = email;
        _audit = audit;
        _sessionRevoker = sessionRevoker;
        _subs = subs;
    }

    private static AppException Invalid(string field) => new("VALIDATION_ERROR", 400, "Invalid request.", new { field });
    private static AppException NotFound() => new("NOT_FOUND", 404, "User not found.");

    private IQueryable<PassportAccount> Filter(string? search, string? status, string? provider, bool? hasDoll, DateTime? from, DateTime? to)
    {
        var q = _db.PassportAccounts.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(a => a.Email.ToLower().Contains(s) || (a.FullName != null && a.FullName.ToLower().Contains(s)));
        }
        q = status switch
        {
            "active" => q.Where(a => !a.IsLocked && a.DeletedAt == null),
            "locked" => q.Where(a => a.IsLocked && a.DeletedAt == null),
            "deleted" => q.Where(a => a.DeletedAt != null),
            "unverified" => q.Where(a => !a.IsEmailVerified && a.DeletedAt == null),
            _ => q,
        };
        if (!string.IsNullOrWhiteSpace(provider))
        {
            q = provider.ToLowerInvariant() switch
            {
                "email" => q.Where(a => a.OAuthProvider == null),
                "google" => q.Where(a => a.OAuthProvider == OAuthProvider.Google),
                "facebook" => q.Where(a => a.OAuthProvider == OAuthProvider.Facebook),
                _ => q,
            };
        }
        if (from is { } f) q = q.Where(a => a.CreatedAt >= f);
        if (to is { } t) q = q.Where(a => a.CreatedAt < t.AddDays(1));

        // dollCount: chỉ áp dụng khi có filter hasDoll để tránh N+1; ngược lại giữ 0 (list view có thể bỏ qua).
        if (hasDoll is { } hd)
        {
            q = q.Where(a => _db.DollTokens.Any(t => t.RevokedAt == null &&
                _db.Travelers.Any(tr => tr.LinkedAccountId == a.Id && tr.Id == t.UserId)) == hd);
        }

        return q;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? search, [FromQuery] string? status, [FromQuery] string? provider, [FromQuery] bool? hasDoll,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] string? sort = "createdAt", [FromQuery] string? dir = "desc",
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var q = Filter(search, status, provider, hasDoll, from, to);
        q = (sort?.ToLowerInvariant(), dir?.ToLowerInvariant()) switch
        {
            ("email", "asc") => q.OrderBy(a => a.Email),
            ("email", "desc") => q.OrderByDescending(a => a.Email),
            ("lastloginat", "asc") => q.OrderBy(a => a.LastLoginAt),
            ("lastloginat", _) => q.OrderByDescending(a => a.LastLoginAt),
            _ => dir == "asc" ? q.OrderBy(a => a.CreatedAt) : q.OrderByDescending(a => a.CreatedAt),
        };

        var total = await q.CountAsync(ct);
        var page0 = await q.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(a => new { a.Id, a.Email, a.FullName, a.OAuthProvider, a.IsEmailVerified, a.IsLocked, a.DeletedAt, a.LastLoginAt, a.CreatedAt })
            .ToListAsync(ct);
        var ids = page0.Select(x => x.Id).ToList();
        // Lấy traveler map theo accountId ⇒ join doll token trong bộ nhớ (ít account trong 1 trang).
        var accountTravelers = await _db.Travelers.AsNoTracking()
            .Where(tr => tr.LinkedAccountId.HasValue && ids.Contains(tr.LinkedAccountId.Value) && tr.Id != Guid.Empty)
            .Select(tr => new { tr.LinkedAccountId, tr.Id })
            .ToListAsync(ct);
        var travelerIds = accountTravelers.Select(t => t.Id).ToList();
        var dollCounts = await _db.DollTokens.AsNoTracking()
            .Where(t => t.UserId != null && t.RevokedAt == null && travelerIds.Any(id => id == t.UserId))
            .GroupBy(t => t.UserId)
            .Select(g => new { TravelerId = g.Key!.Value, Count = g.Count() })
            .ToDictionaryAsync(x => x.TravelerId, x => x.Count, ct);
        var items = page0.Select(a => new UserListItem(
            a.Id, a.Email, a.FullName, a.OAuthProvider?.ToString(), a.IsEmailVerified, a.IsLocked, a.DeletedAt != null, null,
            accountTravelers.Where(t => t.LinkedAccountId == a.Id).Sum(t => dollCounts.GetValueOrDefault(t.Id)), a.CreatedAt, a.LastLoginAt)).ToList();
        return Ok(new { items, total, page, pageSize, data = items });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Detail(Guid id, CancellationToken ct) => Ok(await GetDetailAsync(id, ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserBody body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body.Email)) throw Invalid("email");
        var email = body.Email!.Trim().ToLowerInvariant();
        var taken = await _db.PassportAccounts.AnyAsync(a => a.Email == email, ct);
        if (taken) throw new AppException("USER_EMAIL_TAKEN", 409, "Email already in use.");
        PassportAccount acc;
        string inviteToken; // V4-26: token gốc chỉ đi trong thư, DB giữ SHA-256
        try { acc = PassportAccount.CreateByAdmin(email, body.FullName, out inviteToken); }
        catch (ArgumentException ex) { throw Invalid(ex.ParamName ?? "body"); }

        _db.PassportAccounts.Add(acc);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.UserCreated, "user", acc.Id.ToString(), acc.Email, ct: ct);

        if (body.SendInvite)
        {
            try { await _email.SendPasswordResetAsync(acc.Email, inviteToken, "en", ct); }
            catch (Exception ex) { /* ghi log warning qua healthcheck — không chặn tạo user */ _ = ex; }
        }
        return StatusCode(201, new { id = acc.Id, email = acc.Email });
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserBody body, CancellationToken ct)
    {
        var acc = await _db.PassportAccounts.FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw NotFound();
        if (acc.IsDeleted) throw new AppException("USER_DELETED", 409, "User is deleted.");
        var changes = new List<string>();
        if (body.FullName is { } fn && fn.Trim() != (acc.FullName ?? ""))
        {
            acc.UpdateFullName(fn.Trim());
            changes.Add("fullName");
        }
        if (body.Email is not null)
        {
            var newEmail = body.Email.Trim().ToLowerInvariant();
            if (newEmail != acc.Email)
            {
                var taken = await _db.PassportAccounts.AnyAsync(a => a.Id != acc.Id && a.Email == newEmail, ct);
                if (taken) throw new AppException("USER_EMAIL_TAKEN", 409, "Email already in use.");
                var verificationToken = acc.ChangeEmailByAdmin(newEmail);
                changes.Add("email");
                // đổi email ⇒ thu hồi phiên + gửi mail xác minh
                await _sessionRevoker.RevokeAllAsync(acc.Id, ct);
                await _email.SendEmailVerificationAsync(acc.Email, verificationToken, "en", ct);
            }
        }
        if (changes.Count == 0) return Ok(new { id = acc.Id });
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.UserUpdated, "user", acc.Id.ToString(), string.Join(",", changes), ct: ct);
        return Ok(new { id = acc.Id });
    }

    [HttpPost("{id:guid}/lock")]
    public async Task<IActionResult> Lock(Guid id, [FromBody] LockUserBody body, CancellationToken ct)
    {
        var acc = await _db.PassportAccounts.FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw NotFound();
        if (acc.IsDeleted) throw new AppException("USER_DELETED", 409, "User is deleted.");
        try { acc.LockWithReason(body.Reason ?? "locked", DateTime.UtcNow); }
        catch (ArgumentException ex) { throw Invalid(ex.ParamName ?? "reason"); }
        await _db.SaveChangesAsync(ct);
        var revoked = await _sessionRevoker.RevokeAllAsync(acc.Id, ct);
        await _audit.LogAsync(StaffAuditActions.UserLocked, "user", acc.Id.ToString(), $"reason={body.Reason}; revoked={revoked}", ct: ct);
        return Ok(new { id = acc.Id, revoked });
    }

    [HttpPost("{id:guid}/unlock")]
    public async Task<IActionResult> Unlock(Guid id, CancellationToken ct)
    {
        var acc = await _db.PassportAccounts.FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw NotFound();
        try { acc.UnlockAccount(); } catch (InvalidOperationException) { throw new AppException("USER_DELETED", 409, "Cannot unlock deleted user."); }
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.UserUnlocked, "user", acc.Id.ToString(), string.Empty, ct: ct);
        return Ok(new { id = acc.Id });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var acc = await _db.PassportAccounts.FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw NotFound();
        if (acc.IsDeleted) return Ok(new { id = acc.Id });
        acc.SoftDelete(DateTime.UtcNow);
        await _db.SaveChangesAsync(ct);
        var revoked = await _sessionRevoker.RevokeAllAsync(acc.Id, ct);
        await _audit.LogAsync(StaffAuditActions.UserDeleted, "user", acc.Id.ToString(), $"revoked={revoked}", ct: ct);
        return Ok(new { id = acc.Id, revoked });
    }

    [HttpPost("{id:guid}/restore")]
    public async Task<IActionResult> Restore(Guid id, CancellationToken ct)
    {
        var acc = await _db.PassportAccounts.FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw NotFound();
        try { acc.Restore(); } catch (InvalidOperationException ex) { throw new AppException("CONFLICT", 409, ex.Message); }
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.UserRestored, "user", acc.Id.ToString(), string.Empty, ct: ct);
        return Ok(new { id = acc.Id });
    }

    [HttpPost("{id:guid}/revoke-sessions")]
    public async Task<IActionResult> RevokeSessions(Guid id, CancellationToken ct)
    {
        var exists = await _db.PassportAccounts.AnyAsync(a => a.Id == id, ct);
        if (!exists) throw NotFound();
        var revoked = await _sessionRevoker.RevokeAllAsync(id, ct);
        await _audit.LogAsync(StaffAuditActions.UserSessionsRevoked, "user", id.ToString(), $"revoked={revoked}", ct: ct);
        return Ok(new { id, revoked });
    }

    [HttpPatch("{id:guid}/verify-email")]
    public async Task<IActionResult> VerifyEmail(Guid id, CancellationToken ct)
    {
        var acc = await _db.PassportAccounts.FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw NotFound();
        if (acc.IsEmailVerified) throw new AppException("USER_ALREADY_VERIFIED", 409, "Tài khoản đã được xác thực trước đó");
        acc.MarkEmailVerified();
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.UserVerified, "user", acc.Id.ToString(), string.Empty, ct: ct);
        return Ok(new
        {
            id = acc.Id,
            email = acc.Email,
            isEmailVerified = true,
        });
    }

    [HttpPost("{id:guid}/resend-verification")]
    public async Task<IActionResult> ResendVerification(Guid id, CancellationToken ct)
    {
        var acc = await _db.PassportAccounts.FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw NotFound();
        if (acc.IsEmailVerified) throw new AppException("USER_ALREADY_VERIFIED", 409, "Tài khoản đã được xác thực trước đó");
        var verificationToken = acc.GenerateEmailVerificationToken();
        await _db.SaveChangesAsync(ct);
        await _email.SendEmailVerificationAsync(acc.Email, verificationToken, "en", ct);
        await _audit.LogAsync(StaffAuditActions.UserVerificationSent, "user", acc.Id.ToString(), string.Empty, ct: ct);
        return Ok(new { id = acc.Id });
    }

    [HttpPost("{id:guid}/send-password-reset")]
    public async Task<IActionResult> SendReset(Guid id, CancellationToken ct)
    {
        var acc = await _db.PassportAccounts.FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw NotFound();
        var resetToken = acc.GeneratePasswordResetToken();
        await _db.SaveChangesAsync(ct);
        await _email.SendPasswordResetAsync(acc.Email, resetToken, "en", ct);
        await _audit.LogAsync(StaffAuditActions.UserResetSent, "user", acc.Id.ToString(), string.Empty, ct: ct);
        return Ok(new { id = acc.Id });
    }

    [HttpPost("{id:guid}/anonymize")]
    public async Task<IActionResult> Anonymize(Guid id, [FromBody] AnonymizeUserBody body, CancellationToken ct)
    {
        if (body.Confirm != "XOA VINH VIEN") throw Invalid("confirm");
        var acc = await _db.PassportAccounts.FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw NotFound();
        if (!acc.IsDeleted) throw new AppException("CONFLICT", 409, "Soft-delete the account before anonymizing.");
        if (acc.AnonymizedAt is not null) return Ok(new { id = acc.Id });
        var avatar = acc.AvatarKey;
        var erased = await _eraser.EraseAsync(acc, DateTime.UtcNow, ct); // V4-27: + chat / check-in / tem / XP, ẩn liên hệ trong phiếu
        if (avatar is not null) await _storage.DeleteAsync(avatar, ct); // ảnh đại diện là dữ liệu cá nhân
        await _sessionRevoker.RevokeAllAsync(acc.Id, ct);
        await _audit.LogAsync(StaffAuditActions.UserAnonymized, "user", acc.Id.ToString(), erased.ToString(), ct: ct);
        return Ok(new { id = acc.Id });
    }

    [HttpGet("export.csv")]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] string? search, [FromQuery] string? status, [FromQuery] string? provider, [FromQuery] bool? hasDoll,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
    {
        // ponytail: xuất tối đa 10.000 dòng một lần — đủ cho giai đoạn đầu; cần hơn thì stream theo trang.
        var rows = await Filter(search, status, provider, hasDoll, from, to).OrderByDescending(a => a.CreatedAt).Take(10_000)
            .Select(a => new { a.Email, a.FullName, a.OAuthProvider, a.IsEmailVerified, a.IsLocked, a.DeletedAt, a.CreatedAt, a.LastLoginAt })
            .ToListAsync(ct);
        var sb = new System.Text.StringBuilder("\uFEFFemail,fullName,provider,isEmailVerified,status,createdAt,lastLoginAt\n");
        foreach (var a in rows)
        {
            var st = a.DeletedAt != null ? "deleted" : a.IsLocked ? "locked" : "active";
            sb.Append(Csv(a.Email)).Append(',').Append(Csv(a.FullName)).Append(',')
              .Append(a.OAuthProvider?.ToString().ToLowerInvariant() ?? "email").Append(',')
              .Append(a.IsEmailVerified ? "true" : "false").Append(',').Append(st).Append(',')
              .Append(a.CreatedAt.ToString("o")).Append(',').Append(a.LastLoginAt?.ToString("o") ?? "").Append('\n');
        }
        return File(System.Text.Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"users-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    private static string Csv(string? v)
    {
        v ??= string.Empty;
        if (v.Length > 0 && "=+-@".Contains(v[0])) v = "'" + v;
        return v.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
    }

    /// <summary>
    /// POST /api/v1/admin/users/{id}/premium — body { plan: "monthly"|"yearly", action: "grant"|"revoke" }.
    /// Freemium (Dương): admin cấp Premium không qua thanh toán / huỷ ngay (không gia hạn).
    /// </summary>
    [HttpPost("{id:guid}/premium")]
    public async Task<IActionResult> SetPremium(Guid id, [FromBody] PremiumToggleBody body, CancellationToken ct)
    {
        var travelerId = await _db.Travelers.Where(t => t.LinkedAccountId == id).Select(t => (Guid?)t.Id).FirstOrDefaultAsync(ct)
            ?? throw NotFound();
        switch (body.Action?.ToLowerInvariant())
        {
            case "grant":
                if (!Enum.TryParse<SubscriptionPlan>(body.Plan, ignoreCase: true, out var plan)) throw Invalid("plan");
                if (await _subs.HasActiveAsync(travelerId, ct))
                    throw new AppException("USER_ALREADY_PREMIUM", 409, "Tài khoản đang có Premium.");
                var sub = await _subs.GrantAdminAsync(travelerId, plan, ct);
                await _audit.LogAsync(StaffAuditActions.UserPremiumGranted, "user", id.ToString(), $"plan={sub.Plan}", ct: ct);
                return Ok(new { id, isPremium = true, plan = sub.Plan.ToString().ToLowerInvariant(), expiresAt = sub.ExpiresAt });
            case "revoke":
                await _subs.CancelAsync(travelerId, ct);
                await _audit.LogAsync(StaffAuditActions.UserPremiumRevoked, "user", id.ToString(), string.Empty, ct: ct);
                return Ok(new { id, isPremium = false });
            default:
                throw Invalid("action");
        }
    }

    [HttpDelete("{id:guid}/dolls/{tokenId:guid}")]
    public async Task<IActionResult> DetachDoll(Guid id, Guid tokenId, [FromBody] DetachDollBody body, CancellationToken ct)
    {
        var acc = await _db.PassportAccounts.FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw NotFound();
        var travelerId = await _db.Travelers.Where(t => t.LinkedAccountId == acc.Id).Select(t => (Guid?)t.Id).FirstOrDefaultAsync(ct);
        if (travelerId is null) throw NotFound();

        var token = await _db.DollTokens.FirstOrDefaultAsync(t => t.Id == tokenId && t.UserId == travelerId && t.RevokedAt == null, ct);
        if (token is null) throw NotFound();

        try { token.Revoke(body.Reason ?? "admin detach", DateTime.UtcNow); }
        catch (ArgumentException ex) { throw Invalid(ex.ParamName ?? "reason"); }

        // nếu traveler đang chọn búp bê này & không còn token nào khác còn hiệu lực của búp bê đó ⇒ bỏ active.
        var traveler = await _db.Travelers.FirstAsync(t => t.Id == travelerId, ct);
        if (traveler.ActiveDollId == token.DollId)
        {
            var stillHas = await _db.DollTokens.AnyAsync(t => t.UserId == travelerId && t.DollId == token.DollId && t.RevokedAt == null, ct);
            if (!stillHas) traveler.SetActiveDoll(null);
        }
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.UserDollDetached, "user", id.ToString(), $"tokenId={tokenId}", ct: ct);
        return Ok(new { id, tokenId });
    }

    private async Task<UserDetail> GetDetailAsync(Guid id, CancellationToken ct)
    {
        var acc = await _db.PassportAccounts.FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw NotFound();
        var traveler = await _db.Travelers.FirstOrDefaultAsync(t => t.LinkedAccountId == acc.Id, ct);
        var profile = traveler is null ? null : await _db.UserGamificationProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == traveler.Id, ct);
        var stamps = traveler is null ? 0 : await _db.UserStamps.CountAsync(s => s.UserId == traveler.Id, ct);
        var checkins = traveler is null ? 0 : await _db.CheckinRecords.CountAsync(c => c.TravelerId == traveler.Id, ct);
        var sessions = traveler is null ? 0 : await _db.RefreshTokens.CountAsync(t => t.TravelerId == traveler.Id && t.RevokedAt == null, ct);

        var dolls = traveler is null
            ? new List<UserDollSummary>()
            : await _db.DollTokens.AsNoTracking()
                .Where(t => t.UserId == traveler.Id && t.RevokedAt == null && t.ClaimedAt != null)
                .Join(_db.Products.AsNoTracking(), t => t.DollId, p => p.Id, (t, p) => new UserDollSummary(t.Id, p.Id, p.Name, t.ClaimedAt!.Value))
                .ToListAsync(ct);

        IReadOnlyList<UserRequestSummary> requests1;
        if (traveler is not null)
        {
            requests1 = await _db.CustomerRequests.AsNoTracking()
                .Where(r => r.TravelerId == traveler.Id || r.Email == acc.Email)
                .OrderByDescending(r => r.CreatedAt).Take(20)
                .Select(r => new UserRequestSummary(r.Id, r.Code, r.Type.ToString(), r.Status.ToString(), r.CreatedAt))
                .ToListAsync(ct);
        }
        else
        {
            requests1 = await _db.CustomerRequests.AsNoTracking()
                .Where(r => r.Email == acc.Email)
                .OrderByDescending(r => r.CreatedAt).Take(20)
                .Select(r => new UserRequestSummary(r.Id, r.Code, r.Type.ToString(), r.Status.ToString(), r.CreatedAt))
                .ToListAsync(ct);
        }

        return new UserDetail(
            acc.Id, acc.Email, acc.FullName, acc.OAuthProvider?.ToString(),
            acc.IsEmailVerified, acc.IsLocked, acc.LockReason, acc.LockedAt,
            acc.IsDeleted, acc.DeletedAt, acc.AnonymizedAt,
            dolls.Count, acc.CreatedAt, acc.LastLoginAt,
            traveler?.Id, profile?.TotalXp ?? 0, profile?.CurrentLevel ?? 0, stamps, checkins, sessions,
            dolls, requests1);
    }
}

public sealed record PremiumToggleBody(string? Plan, string? Action);
