namespace Application.Interfaces.Repositories;

public interface IDollTokenRepository
{
    /// <summary>
    /// True khi user sở hữu ít nhất một DollToken (chưa thu hồi) trỏ tới sản phẩm loại Doll
    /// cùng vùng: so <paramref name="regionId"/> trước, chuỗi <paramref name="region"/> chỉ là dự phòng (N-07).
    /// Chỉ tính ProductType.Doll — PassportCover và loại khác bị bỏ qua.
    /// </summary>
    Task<bool> OwnsDollInRegionAsync(Guid userId, Guid? regionId, string region, CancellationToken ct = default);
}
