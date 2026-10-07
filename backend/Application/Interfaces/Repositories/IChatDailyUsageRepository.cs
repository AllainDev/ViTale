namespace Application.Interfaces.Repositories;

/// <summary>V3-08: đếm câu hỏi / token chat theo (tài khoản, ngày giờ VN). Mọi thao tác ghi đều nguyên tử.</summary>
public interface IChatDailyUsageRepository
{
    /// <summary>(questions, tokens) của hàng; chưa có ⇒ (0, 0).</summary>
    Task<(int Questions, int Tokens)> GetAsync(Guid travelerId, DateOnly day, CancellationToken ct = default);

    /// <summary>+1 câu nếu còn dưới <paramref name="limit"/>. Trả số câu sau khi tăng, hoặc null nếu đã hết.</summary>
    Task<int?> TryConsumeQuestionAsync(Guid travelerId, DateOnly day, int limit, CancellationToken ct = default);

    /// <summary>-1 câu (không xuống dưới 0) — hoàn lượt khi AI lỗi.</summary>
    Task RefundQuestionAsync(Guid travelerId, DateOnly day, CancellationToken ct = default);

    /// <summary>Cộng token vào hàng của tài khoản và hàng tổng hệ thống.</summary>
    Task AddTokensAsync(Guid travelerId, DateOnly day, int tokens, CancellationToken ct = default);
}
