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
    string? OpeningHours = null
);
