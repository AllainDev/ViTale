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
}
