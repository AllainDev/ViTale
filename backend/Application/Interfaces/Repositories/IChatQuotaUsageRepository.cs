using Domain.Entities;

namespace Application.Interfaces.Repositories;

/// <summary>
/// Lượt chat theo tài khoản, cửa sổ cuốn chiếu (mặc định 24 h kể từ câu đầu) — bảng <c>chat_quota_usage</c>.
/// Mọi thao tác ghi là một câu SQL nguyên tử: bắn nhiều request cùng lúc không vượt được hạn mức.
/// </summary>
public interface IChatQuotaUsageRepository
{
    /// <summary>Đọc (không theo dõi); chưa chat lần nào ⇒ null.</summary>
    Task<ChatQuotaUsage?> GetAsync(Guid travelerId, CancellationToken ct);

    /// <summary>
    /// Giữ chỗ 1 câu (+ <paramref name="reserveTokens"/> token để thống kê) nếu cửa sổ đã hết hạn (mở cửa sổ mới) hoặc
    /// <c>daily_count &lt; limitQuestions</c> (V4-04: lượt = số câu, không quy đổi token). Trả thời điểm bắt đầu cửa sổ; hết lượt ⇒ null.
    /// </summary>
    Task<DateTime?> TryReserveAsync(Guid travelerId, int reserveTokens, int limitQuestions,
        DateTime utcNow, TimeSpan window, CancellationToken ct);

    /// <summary>Điều chỉnh sau khi gọi AI: token thật − token giữ chỗ (âm được, chỉ để thống kê); hoàn lượt ⇒ questionDelta = -1.</summary>
    Task AdjustAsync(Guid travelerId, int tokenDelta, int questionDelta, CancellationToken ct);

    /// <summary>
    /// Ghi nhận tài khoản thường chat từ IP (băm). Trả false nếu IP đã có ≥ <paramref name="maxAccounts"/>
    /// tài khoản KHÁC dùng trong <paramref name="window"/>.
    /// </summary>
    Task<bool> TryTouchIpAsync(string ipHash, Guid travelerId, int maxAccounts,
        DateTime utcNow, TimeSpan window, CancellationToken ct);
}
