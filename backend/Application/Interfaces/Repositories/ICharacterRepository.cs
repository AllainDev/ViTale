using Domain.Entities;

namespace Application.Interfaces.Repositories;

public interface ICharacterRepository
{
    Task<Character?> GetByRegionAsync(string region, CancellationToken ct = default);

    /// <summary>P03a — lấy Character theo id (kèm check IsDeleted), dùng cho join từ Product.ModelId.</summary>
    Task<Character?> GetByIdAsync(Guid id, CancellationToken ct = default);
}
