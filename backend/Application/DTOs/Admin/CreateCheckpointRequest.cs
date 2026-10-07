namespace Application.DTOs;

public class CreateCheckpointRequest
{
    public string Name { get; set; } = string.Empty;
    public string? NameVi { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }

    /// <summary>V3-10: null ⇒ mặc định theo <see cref="PlaceType"/> (150/400/1500/3000 m).</summary>
    public int? Radius { get; set; }
    public string Region { get; set; } = string.Empty;
    public string? StoryAssetUrl { get; set; }

    /// <summary>Optional FK to the canonical Region entity. When provided,
    /// the Region string is auto-populated from the entity if left blank.</summary>
    public Guid? RegionId { get; set; }

    // V3-10 — nội dung điểm đến
    /// <summary>spot | complex | town | vast (mặc định spot).</summary>
    public string? PlaceType { get; set; }
    public string? SummaryEn { get; set; }
    public string? SummaryVi { get; set; }
    public string? StoryEn { get; set; }
    public string? StoryVi { get; set; }
    public string? Sources { get; set; }
    public int SortOrder { get; set; }
}
