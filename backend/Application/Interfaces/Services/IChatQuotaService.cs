using Application.DTOs.Chat;

namespace Application.Interfaces.Services;

/// <summary>
/// V26: khoá chat theo IP cho khách không đăng ký.
/// </summary>
public interface IChatQuotaService
{
    /// <summary>Khách có tài khoản đăng ký + ≥ 1 Doll token chưa thu hồi? (Miễn trừ quota.)</summary>
    Task<bool> IsOwnerAsync(Guid travelerId, CancellationToken ct);

    /// <summary>Còn lại bao nhiêu câu hỏi miễn phí trong cửa sổ hiện tại?</summary>
    Task<ChatQuotaDto> GetRemainingAsync(string ipHash, CancellationToken ct);

    /// <summary>
    /// Đếm 1 lượt; ném <see cref="Domain.Exceptions.AppException"/> GUEST_LIMIT_REACHED nếu hết.
    /// Trả về quota sau khi trừ.
    /// </summary>
    Task<ChatQuotaDto> TryConsumeAsync(string ipHash, CancellationToken ct);

    /// <summary>Hoàn 1 lượt (khi AI lỗi 503).</summary>
    Task RefundAsync(string ipHash, CancellationToken ct);
}