using Application.DTOs.Chat;
using Domain.Entities;

namespace Application.Interfaces.Services;

/// <summary>
/// V3-08 (E3, thay D14): khách chưa đăng nhập không gọi AI; tài khoản chưa có búp bê N câu/ngày (giờ VN);
/// chủ búp bê không giới hạn câu nhưng mọi tài khoản + toàn hệ thống chịu ngân sách token/ngày.
/// </summary>
public interface IChatQuotaService
{
    /// <summary>Trạng thái để UI hiển thị. <paramref name="traveler"/> null / chưa đăng ký ⇒ guest_demo.</summary>
    Task<ChatQuotaDto> GetStatusAsync(Traveler? traveler, CancellationToken ct);

    /// <summary>
    /// Cho phép một câu hỏi: ném AppException CHAT_LOGIN_REQUIRED (401) / CHAT_BUDGET_EXHAUSTED (503) /
    /// CHAT_DAILY_LIMIT_REACHED (403). Tiêu lượt TRƯỚC khi gọi AI.
    /// </summary>
    Task<ChatTicket> BeginAsync(Traveler? traveler, CancellationToken ct);

    /// <summary>Hoàn lượt đã tiêu (AI lỗi).</summary>
    Task RefundAsync(ChatTicket ticket, CancellationToken ct);

    /// <summary>Cộng prompt+completion token vào ngân sách ngày của tài khoản và hệ thống.</summary>
    Task RecordTokensAsync(ChatTicket ticket, int tokens, CancellationToken ct);
}
