namespace Domain.Entities;

/// <summary>
/// V27: lô sinh mã QR — gom các mã theo lô để truy vết, in ấn, đối chiếu.
/// Mã không có BatchId rơi vào lô ảo "legacy" của mỗi Doll.
/// </summary>
public class DollTokenBatch
{
    public Guid Id { get; private set; }
    public Guid DollId { get; private set; }
    public string Label { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public Guid? CreatedByStaffId { get; private set; }
    public int TotalCount { get; private set; }
    public string? Note { get; private set; }
    public DateTime? ArchivedAt { get; private set; }

    protected DollTokenBatch() { }

    public static DollTokenBatch Create(Guid dollId, string label, Guid? staffId, string? note = null)
    {
        if (dollId == Guid.Empty) throw new ArgumentException("DollId required.", nameof(dollId));
        if (string.IsNullOrWhiteSpace(label)) throw new ArgumentException("Label required.", nameof(label));
        return new DollTokenBatch
        {
            Id = Guid.CreateVersion7(),
            DollId = dollId,
            Label = label.Trim()[..Math.Min(label.Trim().Length, 64)],
            CreatedAt = DateTime.UtcNow,
            CreatedByStaffId = staffId,
            TotalCount = 0,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()[..Math.Min(note.Trim().Length, 500)],
        };
    }

    public void IncrementTotal(int delta) => TotalCount = Math.Max(0, TotalCount + delta);
    public void Archive() => ArchivedAt = DateTime.UtcNow;
}