namespace Application.DTOs;

/// <summary>
/// Một dòng trong danh mục sản phẩm cho khách hàng.
/// Giữ nguyên tên field như response cũ của GET /api/v1/collections
/// để frontend không phải sửa.
/// </summary>
public record CollectionItemDto(
    string Id,
    string Title,
    string VietnameseTitle,
    string? Price,
    string? LegacyPrice,
    string? Region,
    string? Material,
    string? Image,
    string? Desc,
    string Badge,
    string ProductType,
    // D10 — trang Búp bê (thêm vào cuối, không đổi các trường cũ)
    string? Slug = null,
    string? NameVi = null,
    string? SubtitleEn = null,
    string? SubtitleVi = null,
    string? StampText = null,
    string? SecondaryImage = null,
    bool IsHighlight = false);
