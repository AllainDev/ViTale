using Application.DTOs.Destinations;

namespace Application.Interfaces.Services;

/// <summary>V3-10: điểm đến công khai (chỉ <c>is_published</c>), nhóm theo mã tỉnh.</summary>
public interface IDestinationService
{
    Task<IReadOnlyList<ProvinceSummary>> GetProvincesAsync(string lang, CancellationToken ct = default);

    /// <summary>null ⇒ tỉnh không có điểm công khai (controller trả 404).</summary>
    Task<ProvinceDetail?> GetProvinceAsync(string provinceCode, string lang, CancellationToken ct = default);
}
