namespace Application.Interfaces.Repositories;

/// <summary>
/// V3-08: ngân sách token TOÀN HỆ THỐNG theo ngày giờ VN (hàng <c>ChatDailyUsage.GlobalTravelerId</c>).
/// Lượt theo tài khoản đã chuyển sang <see cref="IChatQuotaUsageRepository"/> (bảng chat_quota_usage).
/// </summary>
public interface IChatDailyUsageRepository
{
    /// <summary>Token toàn hệ thống đã dùng trong ngày; chưa có ⇒ 0.</summary>
    Task<int> GetGlobalTokensAsync(DateOnly day, CancellationToken ct = default);

    /// <summary>Cộng token vào hàng tổng hệ thống (nguyên tử).</summary>
    Task AddGlobalTokensAsync(DateOnly day, int tokens, CancellationToken ct = default);

    /// <summary>V4-07: cộng <paramref name="chars"/> ký tự giọng đọc nếu tổng sau cộng ≤ <paramref name="cap"/> (nguyên tử); vượt ⇒ false, không cộng.</summary>
    Task<bool> TryAddTtsCharsAsync(Guid travelerId, DateOnly day, int chars, int cap, CancellationToken ct = default);

    /// <summary>V4-07: hoàn ký tự giọng đọc (không xuống dưới 0).</summary>
    Task SubtractTtsCharsAsync(Guid travelerId, DateOnly day, int chars, CancellationToken ct = default);
}
