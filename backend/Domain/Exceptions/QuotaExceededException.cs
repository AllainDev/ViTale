namespace Domain.Exceptions;

/// <summary>
/// Thrown when a traveler's chat quota for the current 24h rolling window is
/// exhausted. Maps to HTTP 429 at the middleware layer. Body data lets the
/// frontend show upgrade options without an extra round-trip.
/// </summary>
public class QuotaExceededException : Exception
{
    public int Used { get; }
    public int Limit { get; }
    public DateTime? WindowResetsAt { get; }
    public bool IsPremiumEligible { get; }

    public QuotaExceededException(
        int used, int limit, DateTime? windowResetsAt, bool isPremiumEligible)
        : base($"Chat quota exceeded: used {used}/{limit}.")
    {
        Used = used;
        Limit = limit;
        WindowResetsAt = windowResetsAt;
        IsPremiumEligible = isPremiumEligible;
    }
}