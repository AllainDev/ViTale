namespace Application.Interfaces.Repositories;

/// <summary>Đếm số câu chat của khách chưa đăng nhập theo IP đã băm (không lưu IP thô).</summary>
public interface IGuestChatUsageRepository
{
    /// <summary>
    /// Atomic: +1 câu nếu còn lượt (cửa sổ hết hạn ⇒ mở cửa sổ mới từ 1).
    /// Trả thời điểm bắt đầu cửa sổ; null ⇒ đã hết lượt.
    /// </summary>
    Task<DateTime?> TryIncrementAsync(string ipHash, int limit, DateTime utcNow, TimeSpan window, CancellationToken ct = default);

    /// <summary>(số câu đã dùng, bắt đầu cửa sổ) — chỉ đọc; null nếu chưa hỏi hoặc cửa sổ đã hết.</summary>
    Task<(int Count, DateTime FirstAt)?> GetAsync(string ipHash, DateTime utcNow, TimeSpan window, CancellationToken ct = default);

    /// <summary>Hoàn 1 câu (AI lỗi).</summary>
    Task RefundAsync(string ipHash, CancellationToken ct = default);
}
