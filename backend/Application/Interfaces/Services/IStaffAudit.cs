namespace Application.Interfaces.Services;

/// <summary>Ghi thao tác nhân viên vào staff_audit_logs (V04). Các task V05+ gọi từ controller.</summary>
public interface IStaffAudit
{
    Task LogAsync(string action, string? entityType = null, string? entityId = null,
        string? summary = null, bool success = true, CancellationToken ct = default);
}