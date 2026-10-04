using Microsoft.AspNetCore.Authorization;
using Infrastructure.Services;
using WebApi.Security;
using Application.DTOs.Admin;
using Application.Interfaces.Persistence;
using Application.Interfaces.Services;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Infrastructure.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace WebApi.Controllers.Admin;

/// <summary>V15: quản lý nhân viên — chỉ role Admin (01-CONTRACTS C.1).</summary>
[Route("api/v1/admin/staff")]
[Authorize(Policy = StaffPolicies.Admin)]
public class StaffController : StaffControllerBase
{
    private const string UsernamePattern = "^[a-z0-9._-]{3,32}$";
    private static readonly System.Text.RegularExpressions.Regex UsernameRegex =
        new(UsernamePattern, System.Text.RegularExpressions.RegexOptions.Compiled);

    private readonly ApplicationDbContext _db;
    private readonly IStaffAudit _audit;
    private readonly IStaffAuthService _staffAuth;

    public StaffController(ApplicationDbContext db, IStaffAudit audit, IStaffAuthService staffAuth)
    {
        _db = db;
        _audit = audit;
        _staffAuth = staffAuth;
    }

    private static AppException Invalid(string field) => new("VALIDATION_ERROR", 400, "Invalid request.", new { field });
    private static AppException NotFound() => new("NOT_FOUND", 404, "Staff not found.");
    private static AppException Self() => new("CANNOT_MODIFY_SELF", 409, "Use your own account page.");

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var rows = await _db.AdminUsers.OrderBy(s => s.Role).ThenBy(s => s.Username)
            .Select(s => new StaffListItem(s.Id, s.Username, s.DisplayName, s.Email, s.Role.ToString(), s.IsActive, s.IsLockedOut(now), s.CreatedAt, s.LastLoginAt, s.TotpEnabledAt != null, s.MustChangePassword))
            .ToListAsync(ct);
        return Ok(new { items = rows, total = rows.Count });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateStaffBody body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body.Username) || !UsernameRegex.IsMatch(body.Username.Trim().ToLowerInvariant()))
            throw Invalid("username");
        if (string.IsNullOrWhiteSpace(body.Role) || !Enum.TryParse<StaffRole>(body.Role, true, out var role) || !Enum.IsDefined(role))
            throw Invalid("role");
        var username = body.Username.Trim().ToLowerInvariant();
        if (await _db.AdminUsers.AnyAsync(s => s.Username == username, ct))
            throw new AppException("STAFF_USERNAME_TAKEN", 409, "Username already in use.");
        var email = string.IsNullOrWhiteSpace(body.Email) ? null : body.Email!.Trim().ToLowerInvariant();
        if (email is not null && await _db.AdminUsers.AnyAsync(s => s.Email == email, ct))
            throw new AppException("STAFF_USERNAME_TAKEN", 409, "Email already in use.");
        var tempPassword = StaffTokens.NewTemporaryPassword();
        var staff = AdminUser.Create(username, body.DisplayName?.Trim() ?? username, email, role, PasswordHasher.Hash(tempPassword), mustChangePassword: true);
        _db.AdminUsers.Add(staff);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.StaffCreated, "staff", staff.Id.ToString(), $"role={role}", ct: ct);
        return StatusCode(201, new StaffCreatedResponse(staff.Id, staff.Username, tempPassword));
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateStaffBody body, CancellationToken ct)
    {
        if (id == CurrentStaffId && (body.Role is not null || body.IsActive == false)) throw Self();
        var s = await _db.AdminUsers.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw NotFound();
        var newRole = body.Role == null ? s.Role : (Enum.TryParse<StaffRole>(body.Role, true, out var r) && Enum.IsDefined(r) ? r : s.Role);
        var willDemote = body.Role is not null && newRole != s.Role;
        var willDeactivate = body.IsActive == false && s.IsActive;
        if ((willDemote || willDeactivate) && s.Role == StaffRole.Admin)
        {
            var remaining = await _db.AdminUsers.CountAsync(x => x.Id != id && x.Role == StaffRole.Admin && x.IsActive, ct);
            if (remaining == 0) throw new AppException("LAST_ADMIN", 409, "Cannot remove the last active Admin.");
        }
        var newEmail = body.Email is null ? s.Email : (string.IsNullOrWhiteSpace(body.Email) ? null : body.Email!.Trim().ToLowerInvariant());
        if (newEmail is not null && newEmail != s.Email && await _db.AdminUsers.AnyAsync(x => x.Id != id && x.Email == newEmail, ct))
            throw Invalid("email");
        var displayName = body.DisplayName?.Trim() ?? s.DisplayName;
        s.UpdateProfile(displayName, newEmail);
        if (willDemote) s.SetRole(newRole);
        if (body.IsActive is { } act && act != s.IsActive)
        {
            s.SetActive(act);
            if (!act) await _staffAuth.RevokeAllSessionsAsync(s.Id, "deactivated", exceptSessionId: null, ct);
        }
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.StaffUpdated, "staff", s.Id.ToString(),
            string.Join(",", new[] {
                body.DisplayName is null ? null : "displayName",
                body.Email is null ? null : "email",
                willDemote ? "role" : null,
                body.IsActive is null ? null : "isActive",
            }.Where(x => x != null)!), ct: ct);
        return Ok(new { id = s.Id });
    }

    [HttpPost("{id:guid}/reset-password")]
    public async Task<IActionResult> ResetPassword(Guid id, CancellationToken ct)
    {
        if (id == CurrentStaffId) throw Self();
        var s = await _db.AdminUsers.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw NotFound();
        var tempPassword = StaffTokens.NewTemporaryPassword();
        s.SetTemporaryPassword(PasswordHasher.Hash(tempPassword), DateTime.UtcNow);
        await _db.SaveChangesAsync(ct);
        await _staffAuth.RevokeAllSessionsAsync(s.Id, "password_reset", exceptSessionId: null, ct);
        await _audit.LogAsync(StaffAuditActions.StaffPasswordReset, "staff", s.Id.ToString(), string.Empty, ct: ct);
        return Ok(new { id = s.Id, temporaryPassword = tempPassword });
    }

    [HttpPost("{id:guid}/reset-2fa")]
    public async Task<IActionResult> ResetTotp(Guid id, CancellationToken ct)
    {
        if (id == CurrentStaffId) throw Self();
        var s = await _db.AdminUsers.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw NotFound();
        s.ResetTotp();
        await _db.StaffRecoveryCodes.Where(r => r.StaffId == s.Id).ExecuteDeleteAsync(ct);
        await _db.SaveChangesAsync(ct);
        await _staffAuth.RevokeAllSessionsAsync(s.Id, "2fa_reset", exceptSessionId: null, ct);
        await _audit.LogAsync(StaffAuditActions.StaffTwoFactorReset, "staff", s.Id.ToString(), string.Empty, ct: ct);
        return Ok(new { id = s.Id });
    }

    [HttpGet("{id:guid}/sessions")]
    public async Task<IActionResult> Sessions(Guid id, CancellationToken ct)
    {
        if (!await _db.AdminUsers.AnyAsync(x => x.Id == id, ct)) throw NotFound();
        var now = DateTime.UtcNow;
        var items = await _db.StaffSessions.Where(x => x.StaffId == id && x.RevokedAt == null && x.ExpiresAt > now)
            .OrderByDescending(x => x.LastSeenAt)
            .Select(x => new StaffSessionItem(x.Id, x.CreatedAt, x.LastSeenAt, x.ExpiresAt, x.Ip, x.UserAgent))
            .ToListAsync(ct);
        return Ok(new { items, total = items.Count });
    }

    [HttpPost("{id:guid}/revoke-sessions")]
    public async Task<IActionResult> RevokeSessions(Guid id, CancellationToken ct)
    {
        if (id == CurrentStaffId) throw Self();
        if (!await _db.AdminUsers.AnyAsync(x => x.Id == id, ct)) throw NotFound();
        var revoked = await _staffAuth.RevokeAllSessionsAsync(id, "admin_revoked", exceptSessionId: null, ct);
        await _audit.LogAsync(StaffAuditActions.SessionRevoked, "staff", id.ToString(), $"revoked={revoked}", ct: ct);
        return Ok(new { id, revoked });
    }

    [HttpPost("{id:guid}/unlock")]
    public async Task<IActionResult> Unlock(Guid id, CancellationToken ct)
    {
        var s = await _db.AdminUsers.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw NotFound();
        s.ClearLockout();
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.StaffUpdated, "staff", s.Id.ToString(), "unlock", ct: ct);
        return Ok(new { id = s.Id });
    }
}