namespace Domain.Entities;

public class Checkpoint
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;

    /// <summary>P10: bản tiếng Việt của tên (nullable; thiếu dùng bản EN).</summary>
    public string? NameVi { get; private set; }

    public decimal Latitude { get; private set; }
    public decimal Longitude { get; private set; }
    public int Radius { get; private set; } // metres
    public Guid? StoryChapterId { get; private set; }

    /// <summary>FK to the canonical Region entity. Nullable to allow legacy data.</summary>
    public Guid? RegionId { get; private set; }

    /// <summary>
    /// Legacy string region — kept for backward compatibility.
    /// For new records prefer <see cref="RegionId"/> + navigation property.
    /// </summary>
    public string Region { get; private set; } = string.Empty;

    public string? StoryAssetUrl { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    // ── V3-10 (E5) — nội dung điểm đến mở rộng ────────────────────────────
    /// <summary>Mã tỉnh: vd "HN", "KH", "LCAI" — lấy từ <see cref="RegionEntity"/>.ProvinceCode.</summary>
    public string ProvinceCode => RegionEntity?.ProvinceCode ?? string.Empty;

    /// <summary>Loại điểm đến: quyết định bán kính mặc định + hiển thị.</summary>
    public Enums.PlaceType PlaceType { get; private set; } = Enums.PlaceType.Spot;

    /// <summary>Tóm tắt ngắn EN.</summary>
    public string? SummaryEn { get; private set; }
    public string? SummaryVi { get; private set; }

    /// <summary>Câu chuyện dài EN/VI — cần cho <see cref="Publish"/>.</summary>
    public string? StoryEn { get; private set; }
    public string? StoryVi { get; private set; }

    /// <summary>Nguồn tham khảo: mỗi dòng 1 URL.</summary>
    public string? Sources { get; private set; }

    /// <summary>Thứ tự hiển thị trong cùng tỉnh.</summary>
    public int SortOrder { get; private set; }

    /// <summary>Chỉ điểm <c>true</c> mới hiện ở API công khai.</summary>
    public bool IsPublished { get; private set; }

    /// <summary>V3-11: khoá nhập nội dung (tên file JSON) — nhập lại cùng slug không tạo trùng.</summary>
    public string? Slug { get; private set; }

    // ── Navigation properties ────────────────────────────────────────────────
    public virtual StoryChapter? StoryChapter { get; private set; }
    public virtual Region? RegionEntity { get; private set; }
    public virtual ICollection<CheckpointImage> Images { get; private set; } = new List<CheckpointImage>();

    protected Checkpoint() { }

    public static Checkpoint Create(
        string name, decimal latitude, decimal longitude, int radius,
        string region, Guid? storyChapterId = null, string? storyAssetUrl = null,
        Guid? regionId = null, string? nameVi = null,
        Enums.PlaceType? placeType = null, string? summaryEn = null, string? summaryVi = null,
        string? storyEn = null, string? storyVi = null, string? sources = null,
        int sortOrder = 0)
    {
        ValidateRadius(radius);
        ValidateCoordinates(latitude, longitude);

        return new Checkpoint
        {
            Id = Guid.CreateVersion7(),
            Name = name,
            NameVi = string.IsNullOrWhiteSpace(nameVi) ? null : nameVi.Trim(),
            Latitude = latitude,
            Longitude = longitude,
            Radius = radius,
            Region = region,
            RegionId = regionId,
            StoryChapterId = storyChapterId,
            StoryAssetUrl = storyAssetUrl,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            PlaceType = placeType ?? Enums.PlaceType.Spot,
            SummaryEn = summaryEn?.Trim(),
            SummaryVi = summaryVi?.Trim(),
            StoryEn = storyEn?.Trim(),
            StoryVi = storyVi?.Trim(),
            Sources = sources?.Trim(),
            SortOrder = sortOrder,
        };
    }

    /// <summary>V3-10: bán kính cho phép 50–5000 m (CHECK constraint tương ứng ở DB).</summary>
    public const int MinRadiusMeters = 50;
    public const int MaxRadiusMeters = 5000;

    public static void ValidateRadius(int radius)
    {
        if (radius < MinRadiusMeters || radius > MaxRadiusMeters)
            throw new Domain.Exceptions.AppException(Exceptions.AppErrors.RadiusOutOfRange, 400,
                $"Bán kính phải từ {MinRadiusMeters} đến {MaxRadiusMeters} m.");
    }

    /// <summary>V3-10: tọa độ VN bounding box 8–24, 102–118 (theo hợp đồng).</summary>
    public static void ValidateCoordinates(decimal lat, decimal lon)
    {
        if (lat < 8 || lat > 24 || lon < 102 || lon > 118)
            throw new Domain.Exceptions.AppException(Exceptions.AppErrors.CoordinatesOutOfRange, 400,
                "Tọa độ ngoài phạm Vi Việt Nam (lat 8–24, lon 102–118).");
    }

    /// <summary>
    /// Updates mutable fields. Pass null to leave a field unchanged; pass "" to clear NameVi.
    /// </summary>
    public void Update(string? name = null, string? region = null,
                       string? storyAssetUrl = null, bool? isActive = null,
                       Guid? regionId = null, string? nameVi = null)
    {
        if (name          != null) Name          = name;
        if (region        != null) Region        = region;
        if (storyAssetUrl != null) StoryAssetUrl = storyAssetUrl;
        if (isActive.HasValue)    IsActive       = isActive.Value;
        if (regionId.HasValue)    RegionId       = regionId.Value;
        if (nameVi != null)
        {
            // null ⇒ giữ nguyên; "" ⇒ xoá
            NameVi = nameVi.Length == 0 ? null : nameVi.Trim();
        }
    }

    /// <summary>
    /// Clears the RegionId FK (unlink from managed region).
    /// </summary>
    public void ClearRegion() => RegionId = null;

    /// <summary>
    /// Updates the GPS check-in radius. V3-10: 50–5000 m.
    /// </summary>
    public void UpdateRadius(int newRadius)
    {
        ValidateRadius(newRadius);
        Radius = newRadius;
    }

    /// <summary>V3-10: cập nhật nội dung điểm đến.</summary>
    public void UpdateContent(
        Enums.PlaceType? placeType = null, string? summaryEn = null, string? summaryVi = null,
        string? storyEn = null, string? storyVi = null, string? sources = null,
        int? sortOrder = null)
    {
        if (placeType.HasValue) PlaceType = placeType.Value;
        if (summaryEn != null) SummaryEn = string.IsNullOrWhiteSpace(summaryEn) ? null : summaryEn.Trim();
        if (summaryVi != null) SummaryVi = string.IsNullOrWhiteSpace(summaryVi) ? null : summaryVi.Trim();
        if (storyEn != null) StoryEn = string.IsNullOrWhiteSpace(storyEn) ? null : storyEn.Trim();
        if (storyVi != null) StoryVi = string.IsNullOrWhiteSpace(storyVi) ? null : storyVi.Trim();
        if (sources != null) Sources = string.IsNullOrWhiteSpace(sources) ? null : sources.Trim();
        if (sortOrder.HasValue) SortOrder = sortOrder.Value;
    }

    /// <summary>V3-10: xuất bản điểm đến — phải có tỉnh (ProvinceCode) + câu chuyện EN/VI + ≥ 1 ảnh.</summary>
    /// <param name="provinceCode">Mã tỉnh khi vừa đổi RegionId trong cùng request (navigation chưa nạp lại).</param>
    public void Publish(string? provinceCode = null)
    {
        if (string.IsNullOrEmpty(provinceCode ?? ProvinceCode))
            throw new Domain.Exceptions.AppException(Exceptions.AppErrors.DestinationIncomplete, 400,
                "Điểm đến chưa gắn tỉnh (RegionId).");
        if (string.IsNullOrWhiteSpace(StoryEn) || string.IsNullOrWhiteSpace(StoryVi))
            throw new Domain.Exceptions.AppException(Exceptions.AppErrors.DestinationIncomplete, 400,
                "Cần có câu chuyện bằng cả tiếng Anh và tiếng Việt.");
        if (Images.Count == 0)
            throw new Domain.Exceptions.AppException(Exceptions.AppErrors.DestinationIncomplete, 400,
                "Cần ít nhất 1 ảnh trước khi xuất bản.");
        IsPublished = true;
    }

    public void Unpublish() => IsPublished = false;

    /// <summary>V3-18: đổi tọa độ (trong khung VN).</summary>
    public void UpdateCoordinates(decimal latitude, decimal longitude)
    {
        ValidateCoordinates(latitude, longitude);
        Latitude = latitude;
        Longitude = longitude;
    }

    public void SetSlug(string? slug) => Slug = string.IsNullOrWhiteSpace(slug) ? null : slug.Trim().ToLowerInvariant();
}
