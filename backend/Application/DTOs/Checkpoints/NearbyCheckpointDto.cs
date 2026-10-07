namespace Application.DTOs;

public record NearbyCheckpointDto(
    Guid CheckpointId,
    string Name,
    string? NameVi,
    decimal Latitude,
    decimal Longitude,
    double DistanceMeters,
    bool IsVisited,
    string? StoryChapterTitle,
    string? StoryChapterTitleVi,
    string Region);