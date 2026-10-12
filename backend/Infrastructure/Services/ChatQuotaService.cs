using Application.DTOs.Chat;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// Giới hạn chat — hợp nhất V3-08 với freemium của Dương (bảng chat_quota_usage + premium_subscriptions).
/// Lượt tính theo TOKEN: hạn mức = số câu × <c>CHAT_TOKENS_PER_QUESTION</c>, câu dài/nhiều ý tốn nhiều lượt hơn.
/// Khách chưa đăng nhập: CHAT_GUEST_DAILY_LIMIT câu / cửa sổ, đếm theo IP (bảng guest_chat_usages).
/// Env: CHAT_GUEST_DAILY_LIMIT (3) · CHAT_MEMBER_DAILY_LIMIT (10) · CHAT_PREMIUM_DAILY_LIMIT (30) · CHAT_TOKENS_PER_QUESTION (5000) ·
/// CHAT_QUOTA_WINDOW_HOURS (24) · CHAT_FREE_ACCOUNTS_PER_IP (3) · CHAT_GLOBAL_DAILY_TOKENS (400000).
/// </summary>
public class ChatQuotaService : IChatQuotaService
{
    public const string GuestDemo = "guest_demo";
    public const string MemberTrial = "member_trial";
    public const string Premium = "premium";

    private static readonly TimeZoneInfo VnZone = FindVnZone();

    private readonly IChatQuotaUsageRepository _quota;
    private readonly IGuestChatUsageRepository _guest;
    private readonly IChatDailyUsageRepository _global;
    private readonly IPremiumSubscriptionRepository _subs;
    private readonly IDollOwnershipService _dolls;
    private readonly ApplicationDbContext _db;
    private readonly ILogger<ChatQuotaService> _logger;
    private readonly int _guestLimit;
    private readonly int _memberLimit;
    private readonly int _premiumLimit;
    private readonly int _tokensPerQuestion;
    private readonly TimeSpan _window;
    private readonly int _accountsPerIp;
    private readonly int _globalTokens;

    public ChatQuotaService(
        IChatQuotaUsageRepository quota,
        IGuestChatUsageRepository guest,
        IChatDailyUsageRepository global,
        IPremiumSubscriptionRepository subs,
        IDollOwnershipService dolls,
        ApplicationDbContext db,
        IConfiguration config,
        ILogger<ChatQuotaService> logger)
    {
        _quota = quota;
        _guest = guest;
        _global = global;
        _subs = subs;
        _dolls = dolls;
        _db = db;
        _logger = logger;
        _guestLimit = config.GetValue<int?>("CHAT_GUEST_DAILY_LIMIT") ?? 3;
        _memberLimit = config.GetValue<int?>("CHAT_MEMBER_DAILY_LIMIT") ?? 10;
        _premiumLimit = config.GetValue<int?>("CHAT_PREMIUM_DAILY_LIMIT") ?? 30;
        _tokensPerQuestion = Math.Max(1, config.GetValue<int?>("CHAT_TOKENS_PER_QUESTION") ?? 5000);
        _window = TimeSpan.FromHours(config.GetValue<int?>("CHAT_QUOTA_WINDOW_HOURS") ?? 24);
        _accountsPerIp = config.GetValue<int?>("CHAT_FREE_ACCOUNTS_PER_IP") ?? 3;
        _globalTokens = config.GetValue<int?>("CHAT_GLOBAL_DAILY_TOKENS") ?? 400000;
    }

    /// <summary>Windows: "SE Asia Standard Time"; Linux: "Asia/Ho_Chi_Minh"; thiếu cả hai ⇒ UTC+7 cố định.</summary>
    private static TimeZoneInfo FindVnZone()
    {
        foreach (var id in new[] { "Asia/Ho_Chi_Minh", "SE Asia Standard Time" })
            if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var tz)) return tz;
        return TimeZoneInfo.CreateCustomTimeZone("VN", TimeSpan.FromHours(7), "VN", "VN");
    }

    /// <summary>Ngày VN hiện tại + thời điểm reset ngân sách hệ thống (00:00 VN hôm sau, UTC).</summary>
    public static (DateOnly Day, DateTime ResetAtUtc) VnToday(DateTime utcNow)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(utcNow, VnZone);
        var nextMidnight = DateTime.SpecifyKind(local.Date.AddDays(1), DateTimeKind.Unspecified);
        return (DateOnly.FromDateTime(local), TimeZoneInfo.ConvertTimeToUtc(nextMidnight, VnZone));
    }

    /// <summary>Premium = gói đang hiệu lực HOẶC sở hữu ít nhất 1 búp bê (đã quét QR).</summary>
    private async Task<bool> IsPremiumAsync(Guid travelerId, CancellationToken ct) =>
        await _subs.GetActiveByTravelerAsync(travelerId, DateTime.UtcNow, ct) is not null
        || (await _dolls.GetMineAsync(travelerId, ct)).Dolls.Count > 0;

    /// <summary>(còn, đã dùng) theo câu quy đổi; cửa sổ hết hạn ⇒ coi như mới.</summary>
    private (int Remaining, int Used, DateTime? ResetAt) Compute(ChatQuotaUsage? usage, int limit, DateTime now)
    {
        if (usage?.WindowStartedAt is not { } start || start <= now - _window) return (limit, 0, null);
        var limitTokens = limit * _tokensPerQuestion;
        var remaining = usage.TokensUsed >= limitTokens
            ? 0
            : (int)Math.Ceiling((limitTokens - usage.TokensUsed) / (double)_tokensPerQuestion);
        remaining = Math.Min(limit, remaining);
        return (remaining, limit - remaining, DateTime.SpecifyKind(start, DateTimeKind.Utc) + _window);
    }

    public async Task<ChatQuotaDto> GetStatusAsync(Traveler? traveler, string? ipHash, CancellationToken ct)
    {
        if (traveler is not { IsRegistered: true })
        {
            var usage = ipHash is null ? null : await _guest.GetAsync(ipHash, DateTime.UtcNow, _window, ct);
            var guestUsed = Math.Min(_guestLimit, usage?.Count ?? 0);
            return new ChatQuotaDto(GuestDemo, _guestLimit, _guestLimit - guestUsed,
                usage is { } u ? u.FirstAt + _window : null, guestUsed);
        }
        var premium = await IsPremiumAsync(traveler.Id, ct);
        var limit = premium ? _premiumLimit : _memberLimit;
        var (remaining, used, resetAt) = Compute(await _quota.GetAsync(traveler.Id, ct), limit, DateTime.UtcNow);
        return new ChatQuotaDto(premium ? Premium : MemberTrial, limit, remaining, resetAt, used, premium);
    }

    public async Task<ChatTicket> BeginAsync(Traveler? traveler, string? ipHash, CancellationToken ct)
    {
        // Khách không có IP thì không đếm được lượt ⇒ buộc đăng nhập.
        if (traveler is not { IsRegistered: true } && ipHash is null)
            throw new AppException("CHAT_LOGIN_REQUIRED", 401, "Đăng nhập để trò chuyện với Nàng Tấm.");

        var now = DateTime.UtcNow;
        var (day, globalResetAt) = VnToday(now);
        var globalUsed = await _global.GetGlobalTokensAsync(day, ct);
        if (globalUsed >= _globalTokens)
        {
            _logger.LogWarning("CHAT_BUDGET_EXHAUSTED: globalTokens={Global}/{GlobalMax}", globalUsed, _globalTokens);
            throw new AppException("CHAT_BUDGET_EXHAUSTED", 503, "Nàng Tấm đang nghỉ một chút. Bạn quay lại sau nhé.",
                new Dictionary<string, object> { ["resetAt"] = globalResetAt });
        }

        if (traveler is not { IsRegistered: true })
        {
            var firstAt = await _guest.TryIncrementAsync(ipHash!, _guestLimit, now, _window, ct);
            if (firstAt is null)
            {
                var usage = await _guest.GetAsync(ipHash!, now, _window, ct);
                throw new AppException("GUEST_LIMIT_REACHED", 403,
                    $"Bạn đã dùng hết {_guestLimit} câu hỏi miễn phí. Đăng nhập để có {_memberLimit} câu mỗi ngày.",
                    new Dictionary<string, object?> { ["limit"] = _guestLimit, ["memberLimit"] = _memberLimit,
                        ["resetAt"] = usage is { } u ? u.FirstAt + _window : null });
            }
            return new ChatTicket(traveler?.Id ?? Guid.Empty, day, _tokensPerQuestion) { GuestIpHash = ipHash };
        }

        var premium = await IsPremiumAsync(traveler.Id, ct);
        if (!premium)
        {
            // Chống farm tài khoản miễn phí: email đã xác minh + giới hạn số tài khoản / IP.
            var verified = traveler.LinkedAccountId is { } accountId && await _db.PassportAccounts.AsNoTracking()
                .AnyAsync(a => a.Id == accountId && a.IsEmailVerified && a.DeletedAt == null, ct);
            if (!verified)
                throw new AppException("CHAT_EMAIL_UNVERIFIED", 403, "Xác minh email để trò chuyện với Nàng Tấm.");

            if (ipHash is not null && !await _quota.TryTouchIpAsync(ipHash, traveler.Id, _accountsPerIp, now, _window, ct))
            {
                _logger.LogWarning("CHAT_IP_LIMIT_REACHED traveler={Traveler}", traveler.Id);
                throw new AppException("CHAT_IP_LIMIT_REACHED", 429,
                    "Mạng này đã có nhiều tài khoản miễn phí trò chuyện hôm nay. Nâng cấp Premium hoặc quét QR búp bê để tiếp tục.",
                    new Dictionary<string, object> { ["maxAccounts"] = _accountsPerIp });
            }
        }

        var limit = premium ? _premiumLimit : _memberLimit;
        if (await _quota.TryReserveAsync(traveler.Id, _tokensPerQuestion, limit * _tokensPerQuestion, now, _window, ct) is null)
        {
            var (_, _, resetAt) = Compute(await _quota.GetAsync(traveler.Id, ct), limit, now);
            throw new AppException("CHAT_DAILY_LIMIT_REACHED", 403,
                premium
                    ? $"Bạn đã dùng hết {limit} lượt trong 24 giờ. Hẹn bạn lát nữa nhé."
                    : $"Bạn đã dùng hết {limit} lượt miễn phí trong 24 giờ. Nâng cấp Premium hoặc quét QR búp bê để có {_premiumLimit} lượt.",
                new Dictionary<string, object?> { ["limit"] = limit, ["resetAt"] = resetAt, ["isPremium"] = premium });
        }

        return new ChatTicket(traveler.Id, day, _tokensPerQuestion);
    }

    public async Task RecordTokensAsync(ChatTicket ticket, int tokens, CancellationToken ct)
    {
        if (ticket.Settled) return;
        ticket.Settled = true;
        // Provider không trả usage (0) ⇒ giữ nguyên mức giữ chỗ làm chi phí ước lượng.
        if (tokens > 0 && ticket.GuestIpHash is null) await _quota.AdjustAsync(ticket.TravelerId, tokens - ticket.ReservedTokens, 0, ct);
        await _global.AddGlobalTokensAsync(ticket.Day, tokens > 0 ? tokens : ticket.ReservedTokens, ct);
    }

    public async Task RefundAsync(ChatTicket ticket, int spentTokens, CancellationToken ct)
    {
        if (ticket.Settled) return;
        ticket.Settled = true;
        if (ticket.GuestIpHash is { } ipHash) await _guest.RefundAsync(ipHash, ct);
        else await _quota.AdjustAsync(ticket.TravelerId, -ticket.ReservedTokens, -1, ct);
        await _global.AddGlobalTokensAsync(ticket.Day, spentTokens, ct);
    }
}
