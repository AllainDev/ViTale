using Application.DTOs.Quota;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace Application.Services;

/// <summary>
/// Freemium (Dương): trạng thái lượt cho QuotaIndicator + lời chào upsell khi hết lượt.
/// Đếm/giữ chỗ lượt nằm ở <see cref="IChatQuotaService"/> (một nguồn sự thật, dùng cho cả ChatController).
/// </summary>
public class QuotaService : IQuotaService
{
    private const string GreetingSystemPromptVi = """
        Bạn là Nàng Tấm — trợ lý ảo của ViTale, chuyên về văn hoá Việt Nam.
        Người dùng vừa hết lượt câu hỏi ({used}/{limit} câu trong 24 giờ).

        Hãy viết MỘT câu ngắn (tối đa 50 token) để:
        - Chào họ một cách ấm áp, mang đậm chất Việt (có thể dùng hình ảnh như lá sen, ngói đỏ, tiếng đàn bầu)
        - Gợi ý nâng cấp Premium hoặc quét mã QR trên búp bê ViTale để có thêm lượt, một cách tự nhiên, không quảng cáo thô
        - Không ép buộc; user có thể đợi lượt mới

        Trả lời trực tiếp, KHÔNG có thẻ [ACTION], KHÔNG có HTML.
        """;

    public const string GreetingFallbackVi =
        "Bạn đã dùng hết lượt câu hỏi hôm nay. Mai mình lại kể chuyện nhé! " +
        "Nếu muốn trò chuyện nhiều hơn, bạn có thể nâng cấp Premium hoặc quét mã QR trên búp bê ViTale.";

    private readonly IChatQuotaService _chatQuota;
    private readonly ITravelerRepository _travelerRepo;
    private readonly IChatProvider? _provider;
    private readonly ILogger<QuotaService>? _logger;

    public QuotaService(
        IChatQuotaService chatQuota,
        ITravelerRepository travelerRepo,
        IChatProvider? provider = null,
        ILogger<QuotaService>? logger = null)
    {
        _chatQuota = chatQuota;
        _travelerRepo = travelerRepo;
        _provider = provider;
        _logger = logger;
    }

    public async Task<QuotaStatusDto> GetStatusAsync(Guid travelerId, CancellationToken ct)
    {
        var traveler = await _travelerRepo.GetByIdAsync(travelerId, ct);
        var q = await _chatQuota.GetStatusAsync(traveler, null, ct);
        var registered = traveler is { IsRegistered: true };
        return new QuotaStatusDto(
            Used: q.Used ?? 0,
            Limit: q.Limit ?? 0,
            Remaining: q.Remaining ?? 0,
            WindowStartedAt: null,
            WindowResetsAt: q.ResetAt,
            IsPremium: q.IsPremium,
            IsRegistered: registered,
            IsAnonymous: !registered);
    }

    public async Task<GreetingResponse> GenerateGreetingAsync(Guid travelerId, string language, CancellationToken ct)
    {
        // Không tốn lượt, không lưu lịch sử. Chống đốt token: chỉ gọi LLM khi tài khoản đã đăng nhập
        // VÀ đã hết lượt; còn lại trả câu cố định. (Giới hạn số lần bấm ở QuotaController.)
        var status = await GetStatusAsync(travelerId, ct);
        // Limit 0 = không giới hạn (CHAT_UNLIMITED_MEMBERS) ⇒ không bao giờ "hết lượt".
        if (_provider is null || status.IsAnonymous || status.Limit == 0 || status.Remaining > 0)
            return new GreetingResponse(GreetingFallbackVi, null);

        var request = new ChatCompletionRequest(
            SystemPrompt: GreetingSystemPromptVi
                .Replace("{used}", status.Used.ToString())
                .Replace("{limit}", status.Limit.ToString()),
            Messages: new List<ChatMessage> { new("user", "Xin chào.") },
            Tools: null,
            Model: string.Empty,
            MaxTokens: 100,
            Temperature: 0.7);

        string message;
        try
        {
            message = ((await _provider.CompleteAsync(request, ct)).Content ?? string.Empty).Trim();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Greeting LLM call failed for traveler {TravelerId}", travelerId);
            message = string.Empty;
        }

        return new GreetingResponse(string.IsNullOrWhiteSpace(message) ? GreetingFallbackVi : message, null);
    }
}
