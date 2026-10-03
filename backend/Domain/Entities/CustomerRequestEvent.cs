namespace Domain.Entities;

/// <summary>V13: nhật ký một phiếu yêu cầu (01-CONTRACTS B.11). kind: created | status | assigned | note | email.</summary>
public class CustomerRequestEvent
{
    public const int MaxBodyLength = 4000;

    public Guid Id { get; private set; }
    public Guid RequestId { get; private set; }
    public Guid? StaffId { get; private set; }
    public string Kind { get; private set; } = string.Empty;
    public string? FromStatus { get; private set; }
    public string? ToStatus { get; private set; }
    public string? Body { get; private set; }
    public DateTime CreatedAt { get; private set; }

    protected CustomerRequestEvent() { }

    public static CustomerRequestEvent Create(Guid requestId, Guid? staffId, string kind, string? from, string? to, string? body, DateTime? nowUtc = null) => new()
    {
        Id = Guid.CreateVersion7(),
        RequestId = requestId,
        StaffId = staffId,
        Kind = kind,
        FromStatus = from,
        ToStatus = to,
        Body = body is null ? null : body.Length > MaxBodyLength ? body[..MaxBodyLength] : body,
        CreatedAt = nowUtc ?? DateTime.UtcNow,
    };
}
