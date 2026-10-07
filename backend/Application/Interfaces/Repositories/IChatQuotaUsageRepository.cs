using Domain.Entities;

namespace Application.Interfaces.Repositories;

public interface IChatQuotaUsageRepository
{
    /// <summary>Get-or-create pattern. Creates an empty row if none exists.</summary>
    Task<ChatQuotaUsage> GetOrCreateAsync(Guid travelerId, DateTime utcNow, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);
}