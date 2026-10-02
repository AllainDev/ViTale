using System.Text.RegularExpressions;
using Domain.Enums;
using Domain.ValueObjects;

namespace Domain.Entities;

/// <summary>
/// Represents a product (e.g., Búp bê Hà Nội, Vỏ hộ chiếu Hội An).
/// Products of type Doll can be linked to a 3D Character model and have DollTokens (QR codes).
/// All products appear in the customer-facing catalog.
/// </summary>
public class Product
{
    public Guid Id { get; private set; }

    // ── Display / Catalog Fields ─────────────────────────────────────────────
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Material { get; private set; } = string.Empty;
    public string Price { get; private set; } = string.Empty;
    public bool IsHighlight { get; private set; }
    public bool IsDeleted { get; private set; }

    // ── Product Classification ────────────────────────────────────────────────
    /// <summary>Internal SKU / product code. For admin reference only. Not a claim token.</summary>
    public string? Sku { get; private set; }

    public ProductType ProductType { get; private set; }
    public string? ImageUrl { get; private set; }
    public string Region { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    // ── Navigation properties ────────────────────────────────────────────────
    public virtual ICollection<DollToken> DollTokens { get; private set; } = new List<DollToken>();
    public virtual Region? RegionEntity { get; private set; }

    /// <summary>FK to the canonical Region entity. Nullable for backward compatibility.</summary>
    public Guid? RegionId { get; private set; }

    // ── Doll detail page (D10) ────────────────────────────────────────────────
    // Quy ước song ngữ: Name / Description / Material hiện có = bản EN (hoặc tên dùng chung),
    // các trường *Vi bên dưới = bản tiếng Việt. Tất cả tuỳ chọn.
    public const int MaxSlugLength = 80;
    public const int MaxStampTextLength = 24;
    private static readonly Regex SlugPattern = new("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.Compiled);

    public string? Slug { get; private set; }
    public string? NameVi { get; private set; }
    public string? SubtitleEn { get; private set; }
    public string? SubtitleVi { get; private set; }
    public string? DescriptionVi { get; private set; }
    public string? StoryEn { get; private set; }
    public string? StoryVi { get; private set; }
    public string? StampText { get; private set; }
    public string? MaterialVi { get; private set; }
    public string? CareEn { get; private set; }
    public string? CareVi { get; private set; }
    public decimal? HeightCm { get; private set; }
    public int? WeightGrams { get; private set; }
    public IReadOnlyList<OutfitItem> OutfitEn { get; private set; } = Array.Empty<OutfitItem>();
    public IReadOnlyList<OutfitItem> OutfitVi { get; private set; } = Array.Empty<OutfitItem>();
    public IReadOnlyList<LocalizedText> Accessories { get; private set; } = Array.Empty<LocalizedText>();

    public virtual ICollection<ProductImage> Images { get; private set; } = new List<ProductImage>();

    /// <summary>FK tới Character (model 3D). Mỗi sản phẩm tối đa 1 model (P03a — D10).</summary>
    public Guid? ModelId { get; private set; }
    public virtual Character? Model { get; private set; }

    /// <summary>V07: chỉ sinh mã QR khi búp bê chưa xoá và model đã có file (cần Include(Model)).</summary>
    public bool CanMintTokens => !IsDeleted && ProductType == ProductType.Doll && Model is { IsDeleted: false, HasFile: true };

    protected Product() { }

    public static Product Create(
        string name,
        string region,
        ProductType productType,
        string? sku = null,
        string? imageUrl = null,
        string? description = null,
        string? material = null,
        string? price = null,
        bool isHighlight = false)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.", nameof(name));

        if (string.IsNullOrWhiteSpace(region))
            throw new ArgumentException("Region is required.", nameof(region));

        if (sku != null && sku.Length > 64)
            throw new ArgumentException("Sku must be 64 characters or fewer.", nameof(sku));

        return new Product
        {
            Id = Guid.CreateVersion7(),
            Name = name.Trim(),
            Region = region.Trim(),
            RegionId = null, // set separately via LinkRegion()
            ProductType = productType,
            Sku = string.IsNullOrWhiteSpace(sku) ? null : sku.Trim(),
            ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim(),
            Description = description?.Trim() ?? string.Empty,
            Material = material?.Trim() ?? string.Empty,
            Price = price?.Trim() ?? string.Empty,
            IsHighlight = isHighlight,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Update(
        string? name = null,
        string? region = null,
        string? sku = null,
        string? description = null,
        string? material = null,
        string? price = null,
        string? imageUrl = null,
        bool? isHighlight = null)
    {
        if (name    != null) Name        = name.Trim();
        if (region  != null) Region      = region.Trim();
        if (sku     != null) Sku         = string.IsNullOrWhiteSpace(sku) ? null : sku.Trim();
        if (description != null) Description = description.Trim();
        if (material    != null) Material    = material.Trim();
        if (price       != null) Price       = price.Trim();
        if (imageUrl    != null) ImageUrl    = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
        if (isHighlight.HasValue) IsHighlight = isHighlight.Value;
    }

    /// <summary>Links this product to the canonical Region entity.</summary>
    public void LinkRegion(Guid? regionId) => RegionId = regionId;

    public void UpdateImageUrl(string? imageUrl)
    {
        ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
    }

    public void MarkAsDeleted() => IsDeleted = true;

    /// <summary>
    /// Gán / đổi / xoá model 3D cho sản phẩm. <c>null</c> = xoá link. Controller chịu trách nhiệm
    /// kiểm tra Character tồn tại và chưa bị Product khác dùng trước khi gọi (P03a — D10).
    /// </summary>
    public void SetModel(Guid? modelId) => ModelId = modelId;

    // ── Doll detail page (D10) ────────────────────────────────────────────────

    /// <summary>Kiểm tra slug hợp lệ: chữ thường, số, gạch nối; ≤ 80 ký tự.</summary>
    public static bool IsValidSlug(string? slug) =>
        !string.IsNullOrEmpty(slug) && slug.Length <= MaxSlugLength && SlugPattern.IsMatch(slug);

    /// <summary>
    /// Cập nhật thông tin trang chi tiết. Tham số <c>null</c> = giữ nguyên;
    /// chuỗi rỗng/khoảng trắng = xoá về null. Danh sách <c>null</c> = giữ nguyên, rỗng = xoá.
    /// Với số: <paramref name="clearHeight"/>/<paramref name="clearWeight"/> = true để xoá về null.
    /// </summary>
    public void UpdateDetails(
        string? slug = null,
        string? nameVi = null,
        string? subtitleEn = null,
        string? subtitleVi = null,
        string? descriptionVi = null,
        string? storyEn = null,
        string? storyVi = null,
        string? stampText = null,
        string? materialVi = null,
        string? careEn = null,
        string? careVi = null,
        decimal? heightCm = null,
        int? weightGrams = null,
        IReadOnlyList<OutfitItem>? outfitEn = null,
        IReadOnlyList<OutfitItem>? outfitVi = null,
        IReadOnlyList<LocalizedText>? accessories = null,
        bool clearHeight = false,
        bool clearWeight = false)
    {
        if (slug != null)
        {
            var s = slug.Trim();
            if (s.Length == 0) Slug = null;
            else if (!IsValidSlug(s))
                throw new ArgumentException("Slug must use lowercase letters, digits and single hyphens (max 80).", nameof(slug));
            else Slug = s;
        }

        if (stampText != null && stampText.Trim().Length > MaxStampTextLength)
            throw new ArgumentException($"Stamp text must be {MaxStampTextLength} characters or fewer.", nameof(stampText));

        if (heightCm.HasValue && (heightCm.Value < 1 || heightCm.Value > 200))
            throw new ArgumentException("Height must be between 1 and 200 cm.", nameof(heightCm));

        if (weightGrams.HasValue && (weightGrams.Value < 1 || weightGrams.Value > 5000))
            throw new ArgumentException("Weight must be between 1 and 5000 g.", nameof(weightGrams));

        NameVi        = Apply(NameVi, nameVi);
        SubtitleEn    = Apply(SubtitleEn, subtitleEn);
        SubtitleVi    = Apply(SubtitleVi, subtitleVi);
        DescriptionVi = Apply(DescriptionVi, descriptionVi);
        StoryEn       = Apply(StoryEn, storyEn);
        StoryVi       = Apply(StoryVi, storyVi);
        StampText     = Apply(StampText, stampText);
        MaterialVi    = Apply(MaterialVi, materialVi);
        CareEn        = Apply(CareEn, careEn);
        CareVi        = Apply(CareVi, careVi);

        if (clearHeight) HeightCm = null; else if (heightCm.HasValue) HeightCm = heightCm;
        if (clearWeight) WeightGrams = null; else if (weightGrams.HasValue) WeightGrams = weightGrams;

        if (outfitEn != null) OutfitEn = CleanOutfit(outfitEn);
        if (outfitVi != null) OutfitVi = CleanOutfit(outfitVi);
        if (accessories != null)
            Accessories = accessories
                .Where(a => !string.IsNullOrWhiteSpace(a.En) || !string.IsNullOrWhiteSpace(a.Vi))
                .Select(a => new LocalizedText((a.En ?? string.Empty).Trim(), (a.Vi ?? string.Empty).Trim()))
                .ToList();
    }

    /// <summary>Thêm ảnh vào cuối bộ ảnh.</summary>
    public ProductImage AddImage(string url, string altEn, string altVi, string? captionEn = null, string? captionVi = null)
    {
        var next = Images.Count == 0 ? 0 : Images.Max(i => i.SortOrder) + 1;
        var image = ProductImage.Create(Id, url, altEn, altVi, captionEn, captionVi, next);
        Images.Add(image);
        return image;
    }

    /// <summary>Xoá một ảnh và đánh lại thứ tự liên tục 0..n-1.</summary>
    public void RemoveImage(Guid imageId)
    {
        var image = Images.FirstOrDefault(i => i.Id == imageId)
            ?? throw new ArgumentException("Image does not belong to this product.", nameof(imageId));
        Images.Remove(image);
        var order = 0;
        foreach (var img in Images.OrderBy(i => i.SortOrder)) img.SetSortOrder(order++);
    }

    /// <summary>Sắp lại thứ tự ảnh. Danh sách phải chứa đúng và đủ các id ảnh hiện có.</summary>
    public void ReorderImages(IReadOnlyList<Guid> orderedIds)
    {
        ArgumentNullException.ThrowIfNull(orderedIds);
        var current = Images.Select(i => i.Id).ToHashSet();
        if (orderedIds.Count != current.Count || orderedIds.Distinct().Count() != orderedIds.Count || !orderedIds.All(current.Contains))
            throw new ArgumentException("orderedIds must contain exactly the product's image ids.", nameof(orderedIds));

        for (var i = 0; i < orderedIds.Count; i++)
            Images.First(x => x.Id == orderedIds[i]).SetSortOrder(i);
    }

    private static string? Apply(string? current, string? incoming)
    {
        if (incoming == null) return current;
        var t = incoming.Trim();
        return t.Length == 0 ? null : t;
    }

    private static List<OutfitItem> CleanOutfit(IReadOnlyList<OutfitItem> items) =>
        items
            .Where(o => !string.IsNullOrWhiteSpace(o.Name))
            .Select(o => new OutfitItem(o.Name.Trim(), string.IsNullOrWhiteSpace(o.Note) ? null : o.Note.Trim()))
            .ToList();
}
