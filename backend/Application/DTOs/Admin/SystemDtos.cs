namespace Application.DTOs.Admin;

public sealed record HealthResponse(string Status, ComponentHealth Database, ComponentHealth Storage, ComponentHealth Email, ComponentHealth Ai,
    string Version, long UptimeSeconds, int ErrorsLast24h);

public sealed record ComponentHealth { public string Status { get; init; } = "ok"; public string? Detail { get; init; } }

public sealed record ErrorLogItem(Guid Id, string TraceId, string Source, string Level, string? Method, string? Path, int? StatusCode,
    string? ErrorCode, string? Message, string? Actor, DateTime CreatedAt);

public sealed record ErrorLogDetail(ErrorLogItem Item, string? Stack, string? UserAgent, ExceptionTypeSummary? ExceptionType);

public sealed record ExceptionTypeSummary(string FullName, string? Module);

public sealed record AuditLogItem(Guid Id, Guid? StaffId, string? StaffUsername, string Action, string? EntityType, string? EntityId,
    string? Summary, bool Success, string? Ip, string? UserAgent, DateTime CreatedAt);

public sealed record ErrorLogListResponse(IReadOnlyList<ErrorLogItem> Items, int Total);

public sealed record AuditLogListResponse(IReadOnlyList<AuditLogItem> Items, int Total);