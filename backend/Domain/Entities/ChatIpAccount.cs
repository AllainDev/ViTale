namespace Domain.Entities;

/// <summary>
/// Chống tạo nhiều tài khoản miễn phí: tài khoản thường nào đã chat từ IP (băm) nào, lần cuối lúc nào.
/// Một IP chỉ cho tối đa N tài khoản thường dùng lượt miễn phí trong 24 h. Ghi bằng SQL upsert.
/// </summary>
public class ChatIpAccount
{
    public string IpHash { get; private set; } = string.Empty;
    public Guid TravelerId { get; private set; }
    public DateTime LastSeenAt { get; private set; }

    private ChatIpAccount() { }
}
