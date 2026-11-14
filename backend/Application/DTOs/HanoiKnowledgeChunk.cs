namespace Application.DTOs;

/// <summary>
/// A single retrieved KB chunk used to ground the LLM's response.
/// Aliases / toạ độ chỉ có ở bài quán ăn (category food).
/// </summary>
public record HanoiKnowledgeChunk(
    string Topic,
    string Question,
    string Answer,
    string? Source,
    string Category,
    string? Aliases = null,
    double? Latitude = null,
    double? Longitude = null,
    string? OpeningHours = null,
    string? Dishes = null,
    DateOnly? StartsOn = null,
    DateOnly? EndsOn = null
)
{
    /// <summary>Ghi công dữ liệu quán từ danh bạ OSM (ODbL) — PlaceLinks in kèm link bản đồ.</summary>
    public const string OsmSource = "© OpenStreetMap contributors";

    /// <summary>Quán trong danh bạ OSM (không phải bài KB đã soát).</summary>
    public bool IsDirectory => Source == OsmSource;
}
