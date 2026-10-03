using Domain.Entities;

namespace Application.Interfaces.Repositories;

public interface IGuestChatUsageRepository
{
    /// <summary>Tìm bản ghi cho IP trong cửa sổ hiện tại; tạo mới nếu chưa có.</summary>
    Task<GuestChatUsage> GetOrCreateAsync(string ipHash, DateTime now, CancellationToken ct = default);

    /// <summary>Atomic: tăng Count nếu Count &lt; limit, trả về (ok, quota); ngược lại (false, quota).</summary>
    Task<(bool Ok, GuestChatUsage Row)> TryIncrementAsync(string ipHash, int limit, DateTime now, int windowHours, CancellationToken ct = default);

    /// <summary>Hoàn 1 lượt nếu Count > 0.</summary>
    Task RefundAsync(string ipHash, DateTime now, CancellationToken ct = default);
}