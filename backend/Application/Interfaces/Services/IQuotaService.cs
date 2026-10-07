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
}