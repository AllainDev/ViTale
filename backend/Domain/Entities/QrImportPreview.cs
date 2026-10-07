namespace Domain.Entities;

/// <summary>
/// V3-01: bản xem trước khi nhập mã QR đã in. Payload (jsonb) giữ danh sách mã hợp lệ đã phân loại;
/// hết hạn sau 15 phút, chỉ commit được một lần bởi chính nhân viên tạo.
/// </summary>
public class QrImportPreview
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    public Guid Id { get; private set; }
    public Guid StaffId { get; private set; }
    public Guid ProductId { get; private set; }
    public string Payload { get; private set; } = "{}";
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? CommittedAt { get; private set; }

    protected QrImportPreview() { }

    public static QrImportPreview Create(Guid staffId, Guid productId, string payload, DateTime nowUtc) => new()
    {
        Id = Guid.CreateVersion7(),
        StaffId = staffId,
        ProductId = productId,
        Payload = payload,
        CreatedAt = nowUtc,
        ExpiresAt = nowUtc.Add(Lifetime),
    };

    public bool IsUsableBy(Guid staffId, DateTime nowUtc) =>
        StaffId == staffId && CommittedAt == null && ExpiresAt > nowUtc;

    public void MarkCommitted(DateTime nowUtc) => CommittedAt = nowUtc;
}
