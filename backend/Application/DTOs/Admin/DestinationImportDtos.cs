namespace Application.DTOs;

/// <summary>V3-11: 1 file <c>content/destinations/&lt;tỉnh&gt;/&lt;slug&gt;.json</c> — nhập qua admin, mặc định chưa công khai.</summary>
public sealed record DestinationImportItem(
    string ProvinceCode, string Slug, string? PlaceType,
    string NameVi, string NameEn, decimal Latitude, decimal Longitude, int? RadiusMeters,
    string? SummaryVi, string? SummaryEn, string? StoryVi, string? StoryEn,
    IReadOnlyList<string>? Sources, IReadOnlyList<DestinationImportImage>? Images);

/// <summary>Ảnh: chỉ tự tải được từ Wikimedia Commons (<c>sourceUrl</c> dạng …/wiki/File:…).</summary>
public sealed record DestinationImportImage(
    string? AltVi, string? AltEn, string Credit, string License, string SourceUrl);

public sealed record DestinationImportError(string Slug, string Message);

public sealed record DestinationImportResult(
    IReadOnlyList<string> Created, IReadOnlyList<string> Skipped, IReadOnlyList<DestinationImportError> Errors);
