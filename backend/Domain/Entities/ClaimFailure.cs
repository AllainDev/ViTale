namespace Domain.Entities;

/// <summary>
/// V27: theo dõi claim thất bại (mã sai định dạng, mã đã claim, mã không có,…).
/// Dùng để rate-limit theo IP: ≥ 10 lần/giờ/IP ⇒ khoá.
/// </summary>
public class ClaimFailure
{
    public Guid Id { get; private set; }
    public string IpHash { get; private set; } = string.Empty;
    public string ReasonCode { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    protected ClaimFailure() { }

    public static ClaimFailure Create(string ipHash, string reasonCode)
    {
        if (string.IsNullOrEmpty(ipHash)) throw new ArgumentException("IpHash required.", nameof(ipHash));
        if (string.IsNullOrWhiteSpace(reasonCode)) throw new ArgumentException("ReasonCode required.", nameof(reasonCode));
        return new ClaimFailure
        {
            Id = Guid.CreateVersion7(),
            IpHash = ipHash,
            ReasonCode = reasonCode,
            CreatedAt = DateTime.UtcNow,
        };
    }
}