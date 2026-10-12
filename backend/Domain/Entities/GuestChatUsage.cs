namespace Domain.Entities;

/// <summary>
/// Số câu chat khách chưa đăng nhập đã dùng trong cửa sổ hiện tại (theo IP hash, không lưu IP thô).
/// Ghi bằng upsert SQL nguyên tử trong <c>GuestChatUsageRepository</c>.
/// </summary>
public class GuestChatUsage
{
    public Guid Id { get; private set; }
    public string IpHash { get; private set; } = string.Empty;
    public int Count { get; private set; }
    public DateTime FirstAt { get; private set; }
    public DateTime LastAt { get; private set; }

    protected GuestChatUsage() { }
}
