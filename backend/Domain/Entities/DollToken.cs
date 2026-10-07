using Domain.Enums;

namespace Domain.Entities;

public class DollToken
{
    public Guid Id { get; private set; }
    public string Token { get; private set; } = string.Empty; // VID-XXXXX-XXXXX-XXXXX-XXXXX-XXXXX-XXXXX
    public Guid DollId { get; private set; }
    public Guid? UserId { get; private set; } // Null until claimed
    public DateTime GeneratedAt { get; private set; }
    public DateTime? ClaimedAt { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public bool IsUsed { get; private set; }
    public DateTime? UsedAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? RevokeReason { get; private set; }
    public string? BatchLabel { get; private set; }
    public Guid? BatchId { get; private set; }
    public string? Note { get; private set; }
    public DateTime? PrintedAt { get; private set; }
    public DateTime? ExportedAt { get; private set; }
    public Guid? CreatedByStaffId { get; private set; }
    [System.ComponentModel.DataAnnotations.Timestamp]
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>(); // For optimistic concurrency

    // ── Navigation properties ────────────────────────────────────────
    public virtual Product? Doll { get; private set; }
    public virtual ICollection<CheckinRecord> CheckinRecords { get; private set; } = new List<CheckinRecord>();

    // EF Core
    protected DollToken() { }

    public DollToken(Guid dollId, string token, DateTime expiresAt)
    {
        Id = Guid.CreateVersion7();
        DollId = dollId;
        Token = token;
        GeneratedAt = DateTime.UtcNow;
        ExpiresAt = expiresAt;
        IsUsed = false;
    }

    public DollTokenStatus StatusAt(DateTime nowUtc) =>
        RevokedAt.HasValue ? DollTokenStatus.Revoked
        : UserId.HasValue ? DollTokenStatus.Claimed
        : ExpiresAt.HasValue && ExpiresAt.Value <= nowUtc ? DollTokenStatus.Expired
        : DollTokenStatus.Available;

    public void SetOrigin(string? batchLabel, Guid? staffId)
    {
        BatchLabel = string.IsNullOrWhiteSpace(batchLabel) ? null : batchLabel.Trim()[..Math.Min(batchLabel.Trim().Length, 64)];
        CreatedByStaffId = staffId;
    }

    /// <summary>V3-01: gắn mã vào lô (nhập mã đã in). Nhãn lô cũ được thay bằng nhãn của lô.</summary>
    public void AssignBatch(Guid batchId, string batchLabel)
    {
        BatchId = batchId;
        BatchLabel = batchLabel;
    }

    /// <summary>Thu hồi mã (in lỗi, mất, hỗ trợ gỡ khỏi user). Không đảo ngược được.</summary>
    public void Revoke(string reason, DateTime nowUtc)
    {
        if (RevokedAt.HasValue) throw new InvalidOperationException("Token already revoked");
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reason is required.", nameof(reason));
        RevokedAt = nowUtc;
        RevokeReason = reason.Trim()[..Math.Min(reason.Trim().Length, 300)];
    }

    /// <summary>
    /// Claims this token for the specified user and marks it used (V07: nhận búp bê = dùng mã).
    /// Throws InvalidOperationException if revoked or already claimed.
    /// </summary>
    public void Claim(Guid userId)
    {
        if (RevokedAt.HasValue)
            throw new InvalidOperationException("Token revoked");
        if (UserId.HasValue)
            throw new InvalidOperationException("Token already claimed");

        var now = DateTime.UtcNow;
        UserId = userId;
        ClaimedAt = now;
        IsUsed = true;
        UsedAt = now;
    }

    /// <summary>
    /// Marks this token as used. V07: <see cref="Claim"/> đã đánh dấu dùng nên gọi lại là no-op
    /// (giữ cho code cũ còn gọi Claim rồi MarkAsUsed — V10 viết lại luồng claim).
    /// </summary>
    public void MarkAsUsed()
    {
        if (IsUsed) return;

        IsUsed = true;
        UsedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Reassigns this token to a different user (migration only).
    /// Used when an anonymous traveler's data is merged into a persistent account on login.
    /// </summary>
    public void ReassignUser(Guid newUserId)
    {
        UserId = newUserId;
    }

    /// <summary>V27: mã in vật lý — Used cho in ZIP/PDF. Đánh dấu để sau không xoá.</summary>
    public void MarkPrinted(DateTime nowUtc)
    {
        PrintedAt = nowUtc;
    }

    /// <summary>V27: mã đã xuất ZIP — không thể xoá cứng (TOKEN_NOT_DELETABLE).</summary>
    public void MarkExported(DateTime nowUtc)
    {
        ExportedAt = nowUtc;
    }

    /// <summary>V27: đã có in/xuất hoặc chủ ⇒ KHÔNG thể xoá cứng.</summary>
    public bool CanHardDelete => !ExportedAt.HasValue && !PrintedAt.HasValue && !UserId.HasValue && !RevokedAt.HasValue;

    /// <summary>V27: gia hạn hạn dùng. Chỉ nhận ngày >= hiện tại.</summary>
    public void ExtendExpiry(DateTime newExpiresAtUtc)
    {
        if (ExpiresAt.HasValue && newExpiresAtUtc <= ExpiresAt.Value)
            throw new InvalidOperationException("New expiry must be later than current expiry.");
        ExpiresAt = newExpiresAtUtc;
    }

    /// <summary>V27: chuyển chủ. Ném nếu chưa từng có chủ (chỉ mã đã claim mới chuyển được).</summary>
    public void TransferTo(Guid newUserId)
    {
        if (!UserId.HasValue)
            throw new InvalidOperationException("Token has no owner yet.");
        if (RevokedAt.HasValue)
            throw new InvalidOperationException("Token revoked.");
        UserId = newUserId;
        ClaimedAt ??= DateTime.UtcNow;
    }

    /// <summary>V27: khôi phục mã đã thu hồi (chỉ khi chưa từng có chủ).</summary>
    public void Restore()
    {
        if (!RevokedAt.HasValue) throw new InvalidOperationException("Token not revoked.");
        if (UserId.HasValue)
            throw new InvalidOperationException("Cannot restore token that has been claimed.");
        RevokedAt = null;
        RevokeReason = null;
    }

    /// <summary>V27: ghi chú admin; truyền null để giữ nguyên, "" để xoá.</summary>
    public void SetNote(string? note) => Note = string.IsNullOrEmpty(note) ? null : note.Trim()[..Math.Min(note.Trim().Length, 500)];
}
