using Application.DTOs.Chat;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Exceptions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// V3-08 (E3): giới hạn chat theo tài khoản, đếm theo ngày giờ VN (reset 00:00 VN).
/// Env: <c>CHAT_MEMBER_DAILY_LIMIT</c> (5), <c>CHAT_USER_DAILY_TOKENS</c> (20000), <c>CHAT_GLOBAL_DAILY_TOKENS</c> (400000).
/// </summary>
public class ChatQuotaService : IChatQuotaService
{
    public const string GuestDemo = "guest_demo";
    public const string MemberTrial = "member_trial";
    public const string Owner = "owner";

    private static readonly TimeZoneInfo VnZone = FindVnZone();

    private readonly IChatDailyUsageRepository _usage;
    private readonly IDollOwnershipService _dolls;
    private readonly ILogger<ChatQuotaService> _logger;
    private readonly int _memberLimit;
    private readonly int _userTokens;
    private readonly int _globalTokens;

    public ChatQuotaService(
        IChatDailyUsageRepository usage,
        IDollOwnershipService dolls,
        IConfiguration config,
        ILogger<ChatQuotaService> logger)
    {
        _usage = usage;
        _dolls = dolls;
        _logger = logger;
        _memberLimit = config.GetValue<int?>("CHAT_MEMBER_DAILY_LIMIT") ?? 5;
        _userTokens = config.GetValue<int?>("CHAT_USER_DAILY_TOKENS") ?? 20000;
        _globalTokens = config.GetValue<int?>("CHAT_GLOBAL_DAILY_TOKENS") ?? 400000;
    }

    /// <summary>Windows: "SE Asia Standard Time"; Linux: "Asia/Ho_Chi_Minh"; thiếu cả hai ⇒ UTC+7 cố định (VN không đổi giờ).</summary>
    private static TimeZoneInfo FindVnZone()
    {
        foreach (var id in new[] { "Asia/Ho_Chi_Minh", "SE Asia Standard Time" })
            if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var tz)) return tz;
        return TimeZoneInfo.CreateCustomTimeZone("VN", TimeSpan.FromHours(7), "VN", "VN");
    }

    /// <summary>Ngày VN hiện tại + thời điểm reset (00:00 VN hôm sau, UTC).</summary>
    public static (DateOnly Day, DateTime ResetAtUtc) VnToday(DateTime utcNow)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(utcNow, VnZone);
        var day = DateOnly.FromDateTime(local);
        var nextMidnight = DateTime.SpecifyKind(local.Date.AddDays(1), DateTimeKind.Unspecified);
        return (day, TimeZoneInfo.ConvertTimeToUtc(nextMidnight, VnZone));
    }

    private async Task<bool> IsOwnerAsync(Guid travelerId, CancellationToken ct) =>
        (await _dolls.GetMineAsync(travelerId, ct)).Dolls.Count > 0;

    public async Task<ChatQuotaDto> GetStatusAsync(Traveler? traveler, CancellationToken ct)
    {
        var (day, resetAt) = VnToday(DateTime.UtcNow);
        if (traveler is not { IsRegistered: true }) return new ChatQuotaDto(GuestDemo, null, null, resetAt);
        if (await IsOwnerAsync(traveler.Id, ct)) return new ChatQuotaDto(Owner, null, null, resetAt);
        var (questions, _) = await _usage.GetAsync(traveler.Id, day, ct);
        return new ChatQuotaDto(MemberTrial, _memberLimit, Math.Max(0, _memberLimit - questions), resetAt);
    }

    public async Task<ChatTicket> BeginAsync(Traveler? traveler, CancellationToken ct)
    {
        if (traveler is not { IsRegistered: true })
            throw new AppException("CHAT_LOGIN_REQUIRED", 401, "Đăng nhập để trò chuyện với Nàng Tấm.");

        var (day, resetAt) = VnToday(DateTime.UtcNow);

        var (_, globalTokens) = await _usage.GetAsync(ChatDailyUsage.GlobalTravelerId, day, ct);
        var (_, userTokens) = await _usage.GetAsync(traveler.Id, day, ct);
        if (globalTokens >= _globalTokens || userTokens >= _userTokens)
        {
            _logger.LogWarning("CHAT_BUDGET_EXHAUSTED: traveler={Traveler} userTokens={User}/{UserMax} globalTokens={Global}/{GlobalMax}",
                traveler.Id, userTokens, _userTokens, globalTokens, _globalTokens);
            throw new AppException("CHAT_BUDGET_EXHAUSTED", 503, "Nàng Tấm đang nghỉ một chút. Bạn quay lại sau nhé.",
                new Dictionary<string, object> { ["resetAt"] = resetAt });
        }

        if (await IsOwnerAsync(traveler.Id, ct)) return new ChatTicket(traveler.Id, day, false);

        if (await _usage.TryConsumeQuestionAsync(traveler.Id, day, _memberLimit, ct) is null)
            throw new AppException("CHAT_DAILY_LIMIT_REACHED", 403,
                $"Bạn đã dùng hết {_memberLimit} câu hỏi hôm nay. Quét QR búp bê để trò chuyện không giới hạn.",
                new Dictionary<string, object> { ["limit"] = _memberLimit, ["resetAt"] = resetAt });

        return new ChatTicket(traveler.Id, day, true);
    }

    public Task RefundAsync(ChatTicket ticket, CancellationToken ct) =>
        ticket.QuestionConsumed ? _usage.RefundQuestionAsync(ticket.TravelerId, ticket.Day, ct) : Task.CompletedTask;

    public Task RecordTokensAsync(ChatTicket ticket, int tokens, CancellationToken ct) =>
        _usage.AddTokensAsync(ticket.TravelerId, ticket.Day, tokens, ct);
}
