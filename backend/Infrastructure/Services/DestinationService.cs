using Application.DTOs.Destinations;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;

namespace Infrastructure.Services;

/// <summary>V3-10: điểm đến công khai. Thiếu bản VI ⇒ dùng EN (như P10).</summary>
public class DestinationService : IDestinationService
{
    private readonly ICheckpointRepository _repo;
    private readonly IStorageService _storage;

    public DestinationService(ICheckpointRepository repo, IStorageService storage)
    {
        _repo = repo;
        _storage = storage;
    }

    private static string? Pick(string? en, string? vi, string lang) =>
        lang == "vi" && !string.IsNullOrWhiteSpace(vi) ? vi : en;

    private static IEnumerable<CheckpointImage> Ordered(Checkpoint c) =>
        c.Images.OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedAt);

    private string? Url(string? key) => string.IsNullOrEmpty(key) ? null : _storage.GetPublicUrl(key);

    public async Task<IReadOnlyList<ProvinceSummary>> GetProvincesAsync(string lang, CancellationToken ct = default)
    {
        var rows = await _repo.GetPublishedWithDetailsAsync(ct);
        return rows
            .Where(c => c.ProvinceCode.Length > 0)
            .GroupBy(c => c.ProvinceCode)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var cover = g.SelectMany(Ordered).FirstOrDefault(); // rows đã sắp sort_order rồi tên
                return new ProvinceSummary(g.Key, g.First().RegionEntity!.Name, g.Count(),
                    Url(cover?.ThumbR2Key ?? cover?.R2Key),
                    g.Select(c => new DestinationPin(c.Id, Pick(c.Name, c.NameVi, lang)!, c.Latitude, c.Longitude)).ToList());
            })
            .ToList();
    }

    public async Task<ProvinceDetail?> GetProvinceAsync(string provinceCode, string lang, CancellationToken ct = default)
    {
        var code = provinceCode.Trim().ToUpperInvariant();
        var rows = (await _repo.GetPublishedWithDetailsAsync(ct)).Where(c => c.ProvinceCode == code).ToList();
        if (rows.Count == 0) return null;

        var destinations = rows.Select(c => new DestinationDto(
            c.Id, Pick(c.Name, c.NameVi, lang)!, c.PlaceType.ToDb(),
            c.Latitude, c.Longitude, c.Radius,
            Pick(c.SummaryEn, c.SummaryVi, lang), Pick(c.StoryEn, c.StoryVi, lang),
            Ordered(c).Select(i => new DestinationImageDto(
                Url(i.R2Key)!, Url(i.ThumbR2Key), i.Width, i.Height,
                Pick(i.AltEn, i.AltVi, lang), i.Credit, i.License, i.SourceUrl)).ToList(), c.Slug))
            .ToList();
        return new ProvinceDetail(code, rows[0].RegionEntity!.Name, destinations);
    }
}
