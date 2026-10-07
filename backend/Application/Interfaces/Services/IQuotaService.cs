using Application.DTOs.Quota;

namespace Application.Interfaces.Services;

/// <summary>Freemium (Dương): trạng thái lượt + lời chào upsell. Giữ chỗ/đếm lượt: <see cref="IChatQuotaService"/>.</summary>
public interface IQuotaService
{
    Task<QuotaStatusDto> GetStatusAsync(Guid travelerId, CancellationToken ct);

    /// <summary>
    /// Một câu upsell (≤ 100 token) khi đã hết lượt. Không tốn lượt, không lưu lịch sử.
    /// Chỉ gọi LLM khi tài khoản đã đăng nhập và hết lượt; còn lại / LLM lỗi ⇒ câu cố định.
    /// </summary>
    Task<GreetingResponse> GenerateGreetingAsync(Guid travelerId, string language, CancellationToken ct);
}
