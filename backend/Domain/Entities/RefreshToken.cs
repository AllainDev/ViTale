namespace Domain.Entities;

/// <summary>
/// Refresh token lưu trong DB dưới dạng HASH (SHA-256 hex), không bao giờ lưu bản thô.
/// Mỗi lần dùng sẽ bị thu hồi và thay bằng token mới (rotation).
/// Nếu một token ĐÃ bị thu hồi lại được gửi lên → dấu hiệu bị trộm → thu hồi cả chuỗi.
/// </summary>
public class RefreshToken
{
    public Guid Id { get; private set; }

    /// <summary>Traveler sở hữu token này.</summary>
    public Guid TravelerId { get; private set; }

    /// <summary>SHA-256 hex (64 ký tự) của token thô. KHÔNG BAO GIỜ lưu bản thô.</summary>
    public string TokenHash { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    /// <summary>Id của token đã thay thế token này (chuỗi rotation).</summary>
    public Guid? ReplacedByTokenId { get; private set; }

    /// <summary>IP lúc cấp token — phục vụ điều tra sự cố.</summary>
    public string? CreatedByIp { get; private set; }

    public bool IsRevoked => RevokedAt != null;
    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsActive => !IsRevoked && !IsExpired;

    // EF constructor
    protected RefreshToken() { }

    public static RefreshToken Issue(Guid travelerId, string tokenHash, DateTime expiresAtUtc, string? createdByIp)
    {
        if (travelerId == Guid.Empty)
            throw new ArgumentException("TravelerId is required", nameof(travelerId));
        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new ArgumentException("TokenHash is required", nameof(tokenHash));

        return new RefreshToken
        {
            Id = Guid.CreateVersion7(),
            TravelerId = travelerId,
            TokenHash = tokenHash,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = expiresAtUtc,
            CreatedByIp = createdByIp
        };
    }

    /// <summary>Thu hồi token. Gọi lần thứ hai là no-op (idempotent).</summary>
    public void Revoke(Guid? replacedByTokenId = null)
    {
        if (IsRevoked) return;
        RevokedAt = DateTime.UtcNow;
        ReplacedByTokenId = replacedByTokenId;
    }
}
