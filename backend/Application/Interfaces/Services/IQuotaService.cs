using Application.DTOs.Quota;

namespace Application.Interfaces.Services;

public interface IQuotaService
{
    Task<QuotaStatusDto> GetStatusAsync(Guid travelerId, CancellationToken ct);

    /// <summary>Throws QuotaExceededException if exhausted. Does NOT consume.</summary>
    Task CheckAsync(Guid travelerId, CancellationToken ct);

    /// <summary>Increments quota by 1. Call AFTER successful LLM response.</summary>
    Task ConsumeAsync(Guid travelerId, CancellationToken ct);

    /// <summary>Rollback a previous consume. Used when downstream save fails.</summary>
    Task RollbackAsync(Guid travelerId, CancellationToken ct);

    /// <summary>
    /// Calls the chat LLM to write a single upsell sentence (≤50 token) when the
    /// user has exhausted their quota. Does NOT check quota, does NOT persist
    /// to DB, does NOT count against any limit. Returns a fallback greeting if the
    /// LLM returns empty content (graceful degradation).
    /// </summary>
    Task<GreetingResponse> GenerateGreetingAsync(
        Guid travelerId, string language, CancellationToken ct);
}