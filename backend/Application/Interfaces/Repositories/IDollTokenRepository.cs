namespace Application.Interfaces.Repositories;

public interface IDollTokenRepository
{
    /// <summary>
    /// True khi user sở hữu ít nhất một DollToken trỏ tới sản phẩm loại Doll
    /// có Region trùng <paramref name="region"/>.
    /// Chỉ tính ProductType.Doll — PassportCover và loại khác bị bỏ qua.
    /// </summary>
    Task<bool> OwnsDollInRegionAsync(Guid userId, string region, CancellationToken ct = default);
}
