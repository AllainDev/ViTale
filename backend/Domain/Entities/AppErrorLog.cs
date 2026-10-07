namespace Domain.Entities;

/// <summary>Nhật ký lỗi server (5xx, 5xx-class warnings) và client gửi về `POST /api/v1/client-logs`.</summary>
public class AppErrorLog
{
    public Guid Id { get; private set; }
    public string TraceId { get; private set; } = string.Empty;
    public string Source { get; private set; } = string.Empty;     // "server" | "client"
    public string Level { get; private set; } = string.Empty;      // "Error" | "Warning" | "Fatal"
    public string? Method { get; private set; }
    public string? Path { get; private set; }                      // không kèm query string, không kèm hash
    public int? StatusCode { get; private set; }
    public string? ErrorCode { get; private set; }
    public string? ExceptionType { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public string? Stack { get; private set; }
    public string? Actor { get; private set; }                     // "traveler:{guid}" | "staff:{guid}" | null
    public string? UserAgent { get; private set; }
    public DateTime CreatedAt { get; private set; }

    // EF constructor
    protected AppErrorLog() { }

    public static AppErrorLog Create(string traceId, string source, string level, string message,
        string? method = null, string? path = null, int? statusCode = null, string? errorCode = null,
        string? exceptionType = null, string? stack = null, string? actor = null, string? userAgent = null)
    {
        return new AppErrorLog
        {
            Id = Guid.CreateVersion7(),
            TraceId = traceId,
            Source = source,
            Level = level,
            Method = method,
            Path = Cut(path, 512),
            StatusCode = statusCode,
            ErrorCode = errorCode,
            ExceptionType = exceptionType,
            Message = Cut(message, 2000) ?? string.Empty,
            Stack = Cut(stack, 8000),
            Actor = actor,
            UserAgent = Cut(userAgent, 512),
            CreatedAt = DateTime.UtcNow
        };
    }

    private static string? Cut(string? s, int max) =>
        s is null ? null : s.Length <= max ? s : s[..max];
}