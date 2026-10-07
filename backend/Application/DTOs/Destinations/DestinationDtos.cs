namespace Application.DTOs.Destinations;

// V3-10 — hình dạng theo docs/v3/01-CONTRACTS.md (camelCase khi serialize).

public sealed record ProvinceSummary(string ProvinceCode, string Name, int DestinationCount, string? CoverThumbUrl);

public sealed record ProvinceDetail(string ProvinceCode, string Name, IReadOnlyList<DestinationDto> Destinations);

public sealed record DestinationDto(
    Guid Id, string Name, string PlaceType,
    decimal Latitude, decimal Longitude, int RadiusMeters,
    string? Summary, string? Story, IReadOnlyList<DestinationImageDto> Images);

public sealed record DestinationImageDto(
    string Url, string? ThumbUrl, int Width, int Height,
    string? Alt, string Credit, string License, string? SourceUrl);
