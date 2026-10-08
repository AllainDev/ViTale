namespace Application.DTOs;

public class PatchCheckpointRequest
{
    public string? Name { get; set; }
    public string? NameVi { get; set; }
    public string? Region { get; set; }
    public string? StoryAssetUrl { get; set; }
    public bool? IsActive { get; set; }
    public Guid? RegionId { get; set; }

    // V3-10
    public int? Radius { get; set; }

    /// <summary>V3-18: đổi tọa độ — phải gửi cả hai.</summary>
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? PlaceType { get; set; }
    public string? SummaryEn { get; set; }
    public string? SummaryVi { get; set; }
    public string? StoryEn { get; set; }
    public string? StoryVi { get; set; }
    public string? Sources { get; set; }
    public int? SortOrder { get; set; }

    /// <summary>true ⇒ Publish() (kiểm đủ tỉnh/câu chuyện/ảnh), false ⇒ Unpublish().</summary>
    public bool? IsPublished { get; set; }
}

/// <summary>V3-10: phần tử body của PATCH …/checkpoints/reorder và …/images/reorder (body là mảng).</summary>
public sealed record SortOrderItem(Guid Id, int SortOrder);

/// <summary>V3-10: xin URL ký sẵn để PUT ảnh điểm đến lên R2.</summary>
public sealed record CheckpointImageUploadUrlRequest(string ContentType, long SizeBytes);

public sealed record CheckpointImageUploadUrlResponse(string UploadUrl, string Key, string ContentType, DateTime ExpiresAt);

/// <summary>V3-10: xác nhận ảnh đã PUT. Width/Height do client đọc (canvas); ThumbKey là bản 480 px client tự resize.</summary>
public sealed record AddCheckpointImageRequest(
    string Key, string? ThumbKey, int Width, int Height,
    string Credit, string License, string? AltEn, string? AltVi, string? SourceUrl);
