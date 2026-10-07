namespace Domain.Entities;

/// <summary>Nhật ký thao tác của nhân viên (01-CONTRACTS B.5) — không FK vào staff để giữ log khi xoá.</summary>
public class StaffAuditLog
{
    public const int MaxSummaryLength = 2000;
    public const int MaxIpLength = 64;
    public const int MaxUserAgentLength = 512;

    public Guid Id { get; private set; }
    public Guid? StaffId { get; private set; }
    public string? StaffUsername { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string? EntityType { get; private set; }
    public string? EntityId { get; private set; }
    public string? Summary { get; private set; }
    public bool Success { get; private set; }
    public string? Ip { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTime CreatedAt { get; private set; }

    protected StaffAuditLog() { }

    public static StaffAuditLog Create(
        Guid? staffId, string? username, string action, bool success,
        string? entityType = null, string? entityId = null, string? summary = null,
        string? ip = null, string? userAgent = null)
    {
        if (string.IsNullOrWhiteSpace(action)) throw new ArgumentException("Action is required.", nameof(action));
        return new StaffAuditLog
        {
            Id = Guid.CreateVersion7(),
            StaffId = staffId,
            StaffUsername = username,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Summary = Cut(summary, MaxSummaryLength),
            Success = success,
            Ip = Cut(ip, MaxIpLength),
            UserAgent = Cut(userAgent, MaxUserAgentLength),
            CreatedAt = DateTime.UtcNow,
        };
    }

    private static string? Cut(string? s, int max) =>
        s is null ? null : s.Length <= max ? s : s[..max];
}