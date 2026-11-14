using Application.DTOs.Chat;
using Domain.Entities;

namespace Application.Interfaces.Services;

/// <summary>
/// Giới hạn chat (hợp nhất V3-08 + freemium của Dương):
/// khách chưa đăng nhập G câu / 24 h theo IP; tài khoản thường N câu quy đổi / 24 h, phải xác minh email,
/// tối đa M tài khoản thường / IP / 24 h; Premium hoặc đã quét QR búp bê ⇒ hạn mức cao hơn.
/// Mọi tài khoản cùng chịu ngân sách token toàn hệ thống / ngày.
/// </summary>
public interface IChatQuotaService
{
    /// <summary>V4-15: số câu/ngày của nhóm Premium (CHAT_PREMIUM_DAILY_LIMIT) — trang mua đọc từ đây, không có mặc định thứ hai.</summary>
    int PremiumDailyLimit { get; }

    /// <summary>Trạng thái để UI hiển thị (không tốn lượt). <paramref name="ipHash"/> chỉ dùng cho khách.</summary>
    Task<ChatQuotaDto> GetStatusAsync(Traveler? traveler, string? ipHash, CancellationToken ct);

    /// <summary>
    /// Giữ chỗ một lượt TRƯỚC khi gọi AI. Ném AppException: CHAT_LOGIN_REQUIRED 401 (khách không có IP) ·
    /// GUEST_LIMIT_REACHED 403 · CHAT_BUDGET_EXHAUSTED 503 ·
    /// CHAT_EMAIL_UNVERIFIED 403 · CHAT_IP_LIMIT_REACHED 429 · CHAT_DAILY_LIMIT_REACHED 403.
    /// </summary>
    /// <param name="ipHash">IP đã băm (ClientIpHasher); null ⇒ bỏ qua kiểm IP.</param>
    Task<ChatTicket> BeginAsync(Traveler? traveler, string? ipHash, CancellationToken ct);

    /// <summary>Thành công: thay token giữ chỗ bằng token thật (prompt + trả lời) và cộng ngân sách hệ thống.</summary>
    Task RecordTokensAsync(ChatTicket ticket, int tokens, CancellationToken ct);

    /// <summary>AI lỗi: hoàn lượt cho tài khoản (không tính lỗi hệ thống vào lượt); token đã tốn vẫn cộng ngân sách hệ thống.</summary>
    Task RefundAsync(ChatTicket ticket, int spentTokens, CancellationToken ct);
}
