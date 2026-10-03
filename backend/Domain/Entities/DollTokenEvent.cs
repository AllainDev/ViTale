namespace Domain.Entities;

/// <summary>
/// V27: nhật ký thay đổi trạng thái mã QR (created/claimed/revoked/printed/exported/deleted/restored/reassigned).
/// Ghi ở MỘT chỗ trong domain/service, không rải rác.
/// </summary>
public class DollTokenEvent
{
    public Guid Id { get; private set; }
    public Guid TokenId { get; private set; }
    public string Kind { get; private set; } = string.Empty;
    public Guid? ActorStaffId { get; private set; }
    public Guid? ActorTravelerId { get; private set; }
    public string? Note { get; private set; }
    public DateTime CreatedAt { get; private set; }

    protected DollTokenEvent() { }

    public static DollTokenEvent Create(
        Guid tokenId, string kind,
        Guid? actorStaffId = null, Guid? actorTravelerId = null,
        string? note = null)
    {
        return new DollTokenEvent
        {
            Id = Guid.CreateVersion7(),
            TokenId = tokenId,
            Kind = kind,
            ActorStaffId = actorStaffId,
            ActorTravelerId = actorTravelerId,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()[..Math.Min(note.Trim().Length, 500)],
            CreatedAt = DateTime.UtcNow,
        };
    }
}