using System.Security.Claims;
using Application.Interfaces.Services;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;

namespace WebApi.Security;

/// <summary>Scoped: lấy staffId/username/ip/ua từ HttpContext và ghi staff_audit_logs.</summary>
public sealed class StaffAudit : IStaffAudit
{
    private readonly ApplicationDbContext _db;
    private readonly IHttpContextAccessor _http;

    public StaffAudit(ApplicationDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    public async Task LogAsync(string action, string? entityType = null, string? entityId = null,
        string? summary = null, bool success = true, CancellationToken ct = default)
    {
        var http = _http.HttpContext;
        var staffId = http?.User.FindFirst(StaffClaims.StaffId)?.Value;
        var username = http?.User.Identity?.Name;
        var ip = http?.Connection.RemoteIpAddress?.ToString();
        var ua = http?.Request?.Headers.UserAgent.ToString();

        Guid? staffGuid = Guid.TryParse(staffId, out var s) ? s : null;

        _db.StaffAuditLogs.Add(StaffAuditLog.Create(
            staffGuid, username ?? "system", action, success,
            entityType, entityId, summary, ip, ua));
        await _db.SaveChangesAsync(ct);
    }
}