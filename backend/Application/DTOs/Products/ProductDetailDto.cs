namespace Application.DTOs;

/// <summary>Một ảnh trong bộ ảnh sản phẩm (đã sắp theo sort_order).</summary>
public record ProductImageDto(
    string Url,
    string AltEn,
    string AltVi,
    string? CaptionEn,
    string? CaptionVi);

/// <summary>Một món trang phục: tên tiếng Việt + ghi chú theo ngôn ngữ của danh sách.</summary>
public record OutfitItemDto(string Name, string? Note);

/// <summary>Cặp chuỗi song ngữ.</summary>
public record LocalizedTextDto(string En, string Vi);

/// <summary>
/// Chi tiết một búp bê/sản phẩm cho trang GET /api/v1/collections/{slug} (D10).
/// Trường EN dùng các cột cũ (name, description, material); trường *Vi là bản tiếng Việt.
/// </summary>
public record ProductDetailDto(
    string Id,
    string Slug,
    string Name,
    string? NameVi,
    string? SubtitleEn,
    string? SubtitleVi,
    string? DescriptionEn,
    string? DescriptionVi,
    string? StoryEn,
    string? StoryVi,
    string? StampText,
    string? Price,
    string? Region,
    string? MaterialEn,
    string? MaterialVi,
    string? CareEn,
    string? CareVi,
    decimal? HeightCm,
    int? WeightGrams,
    string ProductType,
    bool IsHighlight,
    Guid? ModelId,
    string? ModelUrl,
    string? ModelName,
    IReadOnlyList<OutfitItemDto> OutfitEn,
    IReadOnlyList<OutfitItemDto> OutfitVi,
    IReadOnlyList<LocalizedTextDto> Accessories,
    IReadOnlyList<ProductImageDto> Images);
