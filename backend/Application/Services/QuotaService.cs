using Application.DTOs.Quota;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.Services;

public class QuotaServiceOptions
{
    public bool Enabled { get; set; } = true;
    public int AnonymousDaily { get; set; } = 3;
    public int RegisteredDaily { get; set; } = 10;
    public int PremiumDaily { get; set; } = 50;
    public int WindowHours { get; set; } = 24;
}

public class QuotaService : IQuotaService
{
    private const string GreetingSystemPromptVi = """
        Bạn là Nàng Tấm — trợ lý ảo của ViTale, chuyên về văn hoá Việt Nam.
        Người dùng vừa hết lượt câu hỏi hôm nay ({used}/{limit} câu).

        Hãy viết MỘT câu ngắn (tối đa 50 token) để:
        - Chào họ một cách ấm áp, mang đậm chất Việt (có thể dùng hình ảnh như lá sen, ngói đỏ, tiếng đàn bầu)
        - Gợi ý gói Premium ($3/tháng, 50 câu/ngày) một cách tự nhiên, không quảng cáo thô
        - Không ép buộc; user có thể đợi đến ngày mai

        VÍ DỤ (tiếng Việt):
        "Hôm nay mình đã kể chuyện cùng bạn 10 câu rồi — cảm ơn bạn nhé! Mai mình lại kể tiếp. Nếu muốn trò chuyện nhiều hơn, bạn có thể ghé qua gói Premium nhé, chỉ 3 đô mỗi tháng thôi."

        Trả lời trực tiếp, KHÔNG có thẻ [ACTION], KHÔNG có HTML.
        """;

    private const string GreetingFallbackVi =
        "Bạn đã dùng hết lượt câu hỏi hôm nay. Mai mình lại kể chuyện nhé! " +
        "Nếu muốn trò chuyện nhiều hơn, bạn có thể nâng cấp Premium.";

    private readonly IChatQuotaUsageRepository _quotaRepo;
    private readonly IPremiumSubscriptionRepository _subRepo;
    private readonly ITravelerRepository _travelerRepo;
    private readonly TimeProvider _time;
    private readonly QuotaServiceOptions _options;
    private readonly IChatProvider? _provider;
    private readonly ILogger<QuotaService>? _logger;

    public QuotaService(
        IChatQuotaUsageRepository quotaRepo,
        IPremiumSubscriptionRepository subRepo,
        ITravelerRepository travelerRepo,
        TimeProvider time,
        IOptions<QuotaServiceOptions> options,
        IChatProvider? provider = null,
        ILogger<QuotaService>? logger = null)
    {
        _quotaRepo = quotaRepo;
        _subRepo = subRepo;
        _travelerRepo = travelerRepo;
        _time = time;
        _options = options.Value;
        _provider = provider;
        _logger = logger;
    }

    public async Task<QuotaStatusDto> GetStatusAsync(Guid travelerId, CancellationToken ct)
    {
        var (tier, limit) = await ResolveTierAsync(travelerId, ct);
        var usage = await _quotaRepo.GetOrCreateAsync(travelerId, _time.GetUtcNow().UtcDateTime, ct);
        var windowEnd = usage.WindowStartedAt?.AddHours(_options.WindowHours);
        return new QuotaStatusDto(
            Used: usage.DailyCount,
            Limit: limit,
            Remaining: Math.Max(0, limit - usage.DailyCount),
            WindowStartedAt: usage.WindowStartedAt,
            WindowResetsAt: windowEnd,
            IsPremium: tier == SubscriptionPlan.Monthly || tier == SubscriptionPlan.Yearly,
            IsRegistered: await IsRegisteredAsync(travelerId, ct),
            IsAnonymous: await IsAnonymousAsync(travelerId, ct));
    }

    public async Task CheckAsync(Guid travelerId, CancellationToken ct)
    {
        if (!_options.Enabled) return;

        var now = _time.GetUtcNow().UtcDateTime;
        var (tier, limit) = await ResolveTierAsync(travelerId, ct);
        var usage = await _quotaRepo.GetOrCreateAsync(travelerId, now, ct);
        usage.EnsureWindow(now, TimeSpan.FromHours(_options.WindowHours));

        if (!usage.CanConsume(limit))
        {
            throw new QuotaExceededException(
                used: usage.DailyCount,
                limit: limit,
                windowResetsAt: usage.WindowStartedAt?.AddHours(_options.WindowHours),
                isPremiumEligible: await IsRegisteredAsync(travelerId, ct));
        }

        // Save if EnsureWindow triggered a reset
        if (usage.UpdatedAt == now) await _quotaRepo.SaveChangesAsync(ct);
    }

    public async Task ConsumeAsync(Guid travelerId, CancellationToken ct)
    {
        if (!_options.Enabled) return;

        var now = _time.GetUtcNow().UtcDateTime;
        var usage = await _quotaRepo.GetOrCreateAsync(travelerId, now, ct);
        usage.EnsureWindow(now, TimeSpan.FromHours(_options.WindowHours));
        usage.Consume(now);
        await _quotaRepo.SaveChangesAsync(ct);
    }

    public async Task RollbackAsync(Guid travelerId, CancellationToken ct)
    {
        if (!_options.Enabled) return;

        var now = _time.GetUtcNow().UtcDateTime;
        var usage = await _quotaRepo.GetOrCreateAsync(travelerId, now, ct);
        usage.Rollback(now);
        await _quotaRepo.SaveChangesAsync(ct);
    }

    public async Task<GreetingResponse> GenerateGreetingAsync(
        Guid travelerId, string language, CancellationToken ct)
    {
        // No quota check, no persist, no history write — this is ephemeral.
        if (_provider is null)
        {
            // Construction-time guard for callers that didn't inject a chat
            // provider (legacy DI wiring or unit tests that don't exercise
            // greeting). Return the deterministic copy rather than crash.
            return new GreetingResponse(Message: GreetingFallbackVi, SessionId: null);
        }

        var status = await GetStatusAsync(travelerId, ct);
        var systemPrompt = GreetingSystemPromptVi
            .Replace("{used}", status.Used.ToString())
            .Replace("{limit}", status.Limit.ToString());

        var request = new ChatCompletionRequest(
            SystemPrompt: systemPrompt,
            Messages: new List<Application.Interfaces.Services.ChatMessage> { new("user", "Xin chào.") },
            Tools: null,
            Model: string.Empty,
            MaxTokens: 100,
            Temperature: 0.7);

        string message;
        try
        {
            var response = await _provider.CompleteAsync(request, ct);
            message = (response.Content ?? string.Empty).Trim();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex,
                "Greeting LLM call failed for traveler {TravelerId}", travelerId);
            message = string.Empty;
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            message = GreetingFallbackVi;
        }

        return new GreetingResponse(Message: message, SessionId: null);
    }

    private async Task<(SubscriptionPlan? plan, int limit)> ResolveTierAsync(Guid travelerId, CancellationToken ct)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var activeSub = await _subRepo.GetActiveByTravelerAsync(travelerId, now, ct);
        if (activeSub is not null)
        {
            return (activeSub.Plan, _options.PremiumDaily);
        }
        var isRegistered = await IsRegisteredAsync(travelerId, ct);
        return (null, isRegistered ? _options.RegisteredDaily : _options.AnonymousDaily);
    }

    private async Task<bool> IsRegisteredAsync(Guid travelerId, CancellationToken ct)
    {
        var t = await _travelerRepo.GetByIdAsync(travelerId, ct);
        return t is not null && !t.IsAnonymous;
    }

    private async Task<bool> IsAnonymousAsync(Guid travelerId, CancellationToken ct)
    {
        var t = await _travelerRepo.GetByIdAsync(travelerId, ct);
        return t is null || t.IsAnonymous;
    }
}