using Application.DTOs.Chat;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Exceptions;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Services;

/// <summary>
/// V26: khoá chat theo IP — chủ búp bê được miễn trừ.
/// Đọc <c>GUEST_CHAT_LIMIT</c> (mặc định 2) và <c>GUEST_CHAT_WINDOW_HOURS</c> (mặc định 720)
/// từ <see cref="IConfiguration"/>; fallback khi thiếu key.
/// </summary>
public class ChatQuotaService : IChatQuotaService
{
    private readonly IGuestChatUsageRepository _repo;
    private readonly IDollOwnershipService _dolls;
    private readonly int _limit;
    private readonly int _windowHours;

    public ChatQuotaService(
        IGuestChatUsageRepository repo,
        IDollOwnershipService dolls,
        IConfiguration config)
    {
        _repo = repo;
        _dolls = dolls;
        _limit = config.GetValue<int?>("GUEST_CHAT_LIMIT") ?? 2;
        _windowHours = config.GetValue<int?>("GUEST_CHAT_WINDOW_HOURS") ?? 720;
    }

    public async Task<bool> IsOwnerAsync(Guid travelerId, CancellationToken ct)
    {
        var mine = await _dolls.GetMineAsync(travelerId, ct);
        return mine.Dolls.Count > 0;
    }

    public async Task<ChatQuotaDto> GetRemainingAsync(string ipHash, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var row = await _repo.GetOrCreateAsync(ipHash, now, ct);
        var cutoff = now.AddHours(-_windowHours);
        if (row.FirstAt < cutoff) return new ChatQuotaDto(_limit, 0, _limit, _windowHours);
        var remaining = Math.Max(0, _limit - row.Count);
        return new ChatQuotaDto(_limit, row.Count, remaining, _windowHours);
    }

    public async Task<ChatQuotaDto> TryConsumeAsync(string ipHash, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var (ok, row) = await _repo.TryIncrementAsync(ipHash, _limit, now, _windowHours, ct);
        if (!ok)
        {
            throw new AppException(
                "GUEST_LIMIT_REACHED",
                403,
                $"Bạn đã dùng hết {_limit} câu hỏi miễn phí. Hãy quét QR búp bê để tiếp tục trò chuyện.",
                new Dictionary<string, object> { ["limit"] = _limit, ["windowHours"] = _windowHours });
        }
        var remaining = Math.Max(0, _limit - row.Count);
        return new ChatQuotaDto(_limit, row.Count, remaining, _windowHours);
    }

    public Task RefundAsync(string ipHash, CancellationToken ct) =>
        _repo.RefundAsync(ipHash, DateTime.UtcNow, ct);
}