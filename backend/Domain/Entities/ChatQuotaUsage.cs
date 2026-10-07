namespace Domain.Entities;

/// <summary>
/// Tracks a traveler's daily chat quota with a rolling 24h window.
/// One row per traveler. Created lazily by QuotaService on first chat.
/// </summary>
public class ChatQuotaUsage
{
    public Guid TravelerId { get; private set; }
    public int DailyCount { get; private set; }

    /// <summary>Hợp nhất V3-08: token (prompt + trả lời) đã dùng trong cửa sổ 24 h — lượt được quy ra token.
    /// Ghi bằng SQL nguyên tử trong <c>ChatQuotaUsageRepository</c>, không qua các hàm bên dưới.</summary>
    public int TokensUsed { get; private set; }
    public DateTime? WindowStartedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // EF constructor
    private ChatQuotaUsage() { }

    public static ChatQuotaUsage CreateEmpty(Guid travelerId, DateTime utcNow)
    {
        return new ChatQuotaUsage
        {
            TravelerId = travelerId,
            DailyCount = 0,
            WindowStartedAt = null,
            UpdatedAt = utcNow,
        };
    }

    /// <summary>
    /// Rolls the window forward if it has elapsed past <paramref name="windowLength"/>.
    /// Idempotent — safe to call on every check.
    /// </summary>
    public void EnsureWindow(DateTime utcNow, TimeSpan windowLength)
    {
        if (WindowStartedAt.HasValue && (utcNow - WindowStartedAt.Value) >= windowLength)
        {
            DailyCount = 0;
            WindowStartedAt = utcNow;
            UpdatedAt = utcNow;
        }
    }

    /// <summary>True if there is room for one more message.</summary>
    public bool CanConsume(int limit)
    {
        return DailyCount < limit;
    }

    /// <summary>Increments the daily count. Caller must have checked CanConsume first.</summary>
    public void Consume(DateTime utcNow)
    {
        DailyCount += 1;
        if (WindowStartedAt is null)
        {
            WindowStartedAt = utcNow;
        }
        UpdatedAt = utcNow;
    }

    /// <summary>Rollback a previous Consume (used when downstream save fails).</summary>
    public void Rollback(DateTime utcNow)
    {
        if (DailyCount > 0)
        {
            DailyCount -= 1;
            UpdatedAt = utcNow;
        }
    }
}