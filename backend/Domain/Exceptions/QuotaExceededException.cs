namespace Domain.Exceptions;

/// <summary>
/// Thrown when a traveler's chat quota for the current 24h rolling window is
/// exhausted. Maps to HTTP 429 at the middleware layer. Body data lets the
/// frontend show upgrade options without an extra round-trip.
/// V-XXX fix-admin-baseline: giờ là AppException để middleware tự map sang 429 +
/// body có errorCode=QUOTA_EXCEEDED + Details (used/limit/upgradeUrl/windowResetsAt).
/// </summary>
public class QuotaExceededException : AppException
{
    public int Used { get; }
    public int Limit { get; }
    public DateTime? WindowResetsAt { get; }
    public bool IsPremiumEligible { get; }

    public QuotaExceededException(
        int used, int limit, DateTime? windowResetsAt, bool isPremiumEligible)
        : base(
            code: "QUOTA_EXCEEDED",
            status: 429,
            message: $"Chat quota exceeded: used {used}/{limit}.",
            details: new
            {
                used,
                limit,
                isPremiumEligible,
                upgradeUrl = "/subscription/upgrade",
                windowResetsAt
            })
    {
        Used = used;
        Limit = limit;
        WindowResetsAt = windowResetsAt;
        IsPremiumEligible = isPremiumEligible;
    }
}