using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Domain.Common;
using WebApi.Middleware;
using WebApi.Security;
using Application.Interfaces.Persistence;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Domain.Constants;

namespace WebApi.Controllers.Admin;

[Route("api/v1/admin/users")]
[Authorize(Policy = StaffPolicies.Admin)]
public class UsersController : StaffControllerBase
{
    private readonly ILogger<UsersController> _logger;
    private readonly IUnitOfWork _uow;
    private readonly IStaffAudit _audit;

    public UsersController(
        ILogger<UsersController> logger,
        IUnitOfWork uow,
        IStaffAudit audit)
    {
        _logger = logger;
        _uow = uow;
        _audit = audit;
    }

    // ── Account CRUD ───────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> GetAccounts(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        var query = _uow.PassportAccounts.Query();

        if (!string.IsNullOrEmpty(search))
        {
            var s = search.ToLower();
            query = query.Where(x => x.Email.ToLower().Contains(s) || (x.OAuthProvider != null && x.OAuthProvider.ToString()!.ToLower().Contains(s)));
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt)
                               .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        return Ok(new { data = items.Select(MapAccount).ToList(), total, page, pageSize });
    }

    [HttpPut("{id}/toggle-lock")]
    public async Task<IActionResult> ToggleAccountLock(Guid id, CancellationToken ct)
    {
        var account = await _uow.PassportAccounts.Query().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (account == null) return NotFound();
        
        if (account.IsLocked)
            account.Unlock();
        else
            account.Lock();
            
        await _uow.SaveChangesAsync(ct);
        await _audit.LogAsync(account.IsLocked ? StaffAuditActions.UserLocked : StaffAuditActions.UserUnlocked,
            "user", account.Id.ToString(), account.Email, ct: ct);
        return Ok(MapAccount(account));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAccount(Guid id, CancellationToken ct)
    {
        var account = await _uow.PassportAccounts.Query().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (account == null) return NotFound();

        account.Lock(); // Soft delete for accounts is Lock
        await _uow.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.UserDeleted, "user", account.Id.ToString(), account.Email, ct: ct);
        return NoContent();
    }

    /// <summary>
    /// PATCH /api/v1/admin/accounts/{id}/verify-email — admin kích hoạt tài khoản
    /// (xác thực email) hộ người dùng. Không gửi email, không tạo phiên.
    /// </summary>
    [HttpPatch("{id:guid}/verify-email")]
    public async Task<IActionResult> VerifyUserEmail(Guid id, CancellationToken ct)
    {
        if (id == Guid.Empty)
            return BadRequest(new { message = "Invalid user id." });

        var account = await _uow.PassportAccounts.Query().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (account == null)
            return NotFound(new { message = "Không tìm thấy người dùng" });

        if (account.IsEmailVerified)
            return Conflict(new { message = "Tài khoản đã được xác thực trước đó" });

        var adminId = User.FindFirst(StaffClaims.StaffId)?.Value
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? "unknown";
        _logger.LogInformation(
            "Admin {AdminId} force-verified user {UserId} at {Time}",
            adminId, id, DateTime.UtcNow);

        account.MarkEmailVerified();
        await _uow.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.UserVerified, "user", account.Id.ToString(), account.Email, ct: ct);

        return Ok(MapAccount(account));
    }

    private static object MapAccount(PassportAccount a) => new
    {
        a.Id, a.Email, a.FullName,
        a.OAuthProvider,
        OAuthProviderName = a.OAuthProvider?.ToString(),
        a.IsEmailVerified, a.IsLocked,
        a.CreatedAt, a.LastLoginAt
    };
}
