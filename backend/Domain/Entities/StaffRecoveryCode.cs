namespace Domain.Entities;

/// <summary>Mã khôi phục 2FA một lần — D2 (10 mã, dùng 1 lần). Lưu SHA-256 hex của mã đã chuẩn hoá.</summary>
public class StaffRecoveryCode
{
    public Guid Id { get; private set; }
    public Guid StaffId { get; private set; }
    public string CodeHash { get; private set; } = string.Empty;
    public DateTime? UsedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public AdminUser? Staff { get; private set; }

    protected StaffRecoveryCode() { }

    public static StaffRecoveryCode Create(Guid staffId, string codeHash)
    {
        if (staffId == Guid.Empty) throw new ArgumentException("StaffId is required.", nameof(staffId));
        if (string.IsNullOrWhiteSpace(codeHash)) throw new ArgumentException("Code hash is required.", nameof(codeHash));
        return new StaffRecoveryCode
        {
            Id = Guid.CreateVersion7(),
            StaffId = staffId,
            CodeHash = codeHash,
            CreatedAt = DateTime.UtcNow,
        };
    }

    public void MarkUsed(DateTime nowUtc)
    {
        if (UsedAt is null) UsedAt = nowUtc;
    }
}