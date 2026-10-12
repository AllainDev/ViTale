namespace Application.DTOs.Chat;

/// <summary>
/// GET /chat/quota. <c>Mode</c>: guest_demo (khách chưa đăng nhập) | member_trial | premium (Premium hoặc đã quét QR búp bê).
/// Limit/Remaining/Used tính theo "câu quy đổi" (mỗi câu ≥ 1); khách ⇒ null (khách không chat thật).
/// ResetAt = hết cửa sổ 24 h tính từ câu đầu; null khi chưa có cửa sổ.
/// </summary>
public record ChatQuotaDto(string Mode, int? Limit, int? Remaining, DateTime? ResetAt, int? Used = null, bool IsPremium = false);

/// <summary>Một lượt chat đã giữ chỗ — dùng để chốt token thật hoặc hoàn lượt sau khi gọi AI.</summary>
public sealed class ChatTicket(Guid travelerId, DateOnly day, int reservedTokens)
{
    public Guid TravelerId { get; } = travelerId;
    /// <summary>Ngày giờ VN — cho ngân sách toàn hệ thống.</summary>
    public DateOnly Day { get; } = day;
    public int ReservedTokens { get; } = reservedTokens;
    /// <summary>Đã chốt (thành công) hoặc đã hoàn — lần gọi sau bị bỏ qua.</summary>
    public bool Settled { get; set; }
}
