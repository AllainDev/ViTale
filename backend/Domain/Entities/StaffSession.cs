namespace Domain.Entities;

/// <summary>Phiên đăng nhập nhân viên (D2 + 01-CONTRACTS B.4). Cookie HttpOnly chỉ lưu SHA-256 hex.</summary>
public class StaffSession
{
    public const int MaxUserAgentLength = 512;
    public const int MaxIpLength = 64;

    public Guid Id { get; private set; }
    public Guid StaffId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime LastSeenAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public string? Ip { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? RevokeReason { get; private set; }

    // Navigation
    public AdminUser? Staff { get; private set; }

    protected StaffSession() { }

    public static StaffSession Create(Guid staffId, string tokenHash, DateTime nowUtc,
        TimeSpan absoluteLifetime, string? ip, string? userAgent)
    {
        if (staffId == Guid.Empty) throw new ArgumentException("StaffId is required.", nameof(staffId));
        if (string.IsNullOrWhiteSpace(tokenHash)) throw new ArgumentException("Token hash is required.", nameof(tokenHash));
        if (absoluteLifetime <= TimeSpan.Zero) throw new ArgumentException("Lifetime must be positive.", nameof(absoluteLifetime));

        return new StaffSession
        {
            Id = Guid.CreateVersion7(),
            StaffId = staffId,
            TokenHash = tokenHash,
            CreatedAt = nowUtc,
            LastSeenAt = nowUtc,
            ExpiresAt = nowUtc.Add(absoluteLifetime),
            Ip = Cut(ip, MaxIpLength),
            UserAgent = Cut(userAgent, MaxUserAgentLength),
        };
    }

    /// <summary>Phiên còn hiệu lực: chưa thu hồi, chưa hết hạn tuyệt đối, chưa rỗi quá idleTimeout.</summary>
    public bool IsActive(DateTime nowUtc, TimeSpan idleTimeout) =>
        RevokedAt == null
        && ExpiresAt > nowUtc
        && LastSeenAt.Add(idleTimeout) > nowUtc;

    /// <summary>Cập nhật LastSeenAt; chỉ ghi DB khi lệch &gt;= 60 giây để giảm tải. Trả true nếu có cập nhật.</summary>
    public bool Touch(DateTime nowUtc)
    {
        if ((nowUtc - LastSeenAt).TotalSeconds < 60) return false;
        LastSeenAt = nowUtc;
        return true;
    }

    public void Revoke(string reason, DateTime nowUtc)
    {
        if (RevokedAt != null) return;
        RevokedAt = nowUtc;
        RevokeReason = reason;
    }

    private static string? Cut(string? s, int max) =>
        s is null ? null : s.Length <= max ? s : s[..max];
}