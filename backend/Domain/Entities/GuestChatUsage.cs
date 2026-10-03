namespace Domain.Entities;

/// <summary>
/// V26: đếm số câu chat đã dùng của khách (theo IP hash, không lưu IP thô).
/// Atomic update trên 1 hàng/IP. Reset sau <c>WindowHours</c> nếu quá cũ.
/// </summary>
public class GuestChatUsage
{
    public Guid Id { get; private set; }
    public string IpHash { get; private set; } = string.Empty;
    public int Count { get; private set; }
    public DateTime FirstAt { get; private set; }
    public DateTime LastAt { get; private set; }

    protected GuestChatUsage() { }

    public static GuestChatUsage Create(string ipHash, DateTime now)
    {
        return new GuestChatUsage
        {
            Id = Guid.CreateVersion7(),
            IpHash = ipHash,
            Count = 0,
            FirstAt = now,
            LastAt = now,
        };
    }

    public void Increment(DateTime now)
    {
        Count++;
        LastAt = now;
    }

    /// <summary>Reset cửa sổ — giữ Id, đặt Count=0, đẩy FirstAt/LastAt về now.</summary>
    public void ResetWindow(DateTime now)
    {
        Count = 0;
        FirstAt = now;
        LastAt = now;
    }
}