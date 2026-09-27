namespace Domain.Entities;

/// <summary>
/// Một ảnh trong bộ ảnh (gallery) của sản phẩm. Chỉ được tạo/xoá/sắp xếp thông qua <see cref="Product"/>.
/// </summary>
public class ProductImage
{
    public const int MaxAltLength = 200;
    public const int MaxCaptionLength = 120;

    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public string Url { get; private set; } = string.Empty;
    public string AltEn { get; private set; } = string.Empty;
    public string AltVi { get; private set; } = string.Empty;
    public string? CaptionEn { get; private set; }
    public string? CaptionVi { get; private set; }
    public int SortOrder { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public virtual Product? Product { get; private set; }

    protected ProductImage() { }

    internal static ProductImage Create(
        Guid productId, string url, string altEn, string altVi,
        string? captionEn, string? captionVi, int sortOrder)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new ArgumentException("Image url is required.", nameof(url));
        RequireText(altEn, MaxAltLength, nameof(altEn));
        RequireText(altVi, MaxAltLength, nameof(altVi));
        var capEn = OptionalText(captionEn, MaxCaptionLength, nameof(captionEn));
        var capVi = OptionalText(captionVi, MaxCaptionLength, nameof(captionVi));

        return new ProductImage
        {
            Id = Guid.CreateVersion7(),
            ProductId = productId,
            Url = url.Trim(),
            AltEn = altEn.Trim(),
            AltVi = altVi.Trim(),
            CaptionEn = capEn,
            CaptionVi = capVi,
            SortOrder = sortOrder,
            CreatedAt = DateTime.UtcNow,
        };
    }

    internal void SetSortOrder(int sortOrder) => SortOrder = sortOrder;

    private static void RequireText(string? value, int max, string param)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Alt text is required.", param);
        if (value.Trim().Length > max)
            throw new ArgumentException($"Must be {max} characters or fewer.", param);
    }

    private static string? OptionalText(string? value, int max, string param)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var v = value.Trim();
        if (v.Length > max)
            throw new ArgumentException($"Must be {max} characters or fewer.", param);
        return v;
    }
}
