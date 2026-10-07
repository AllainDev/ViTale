namespace Application.DTOs.Quota;

public record QuotaStatusDto(
    int Used,
    int Limit,
    int Remaining,
    DateTime? WindowStartedAt,
    DateTime? WindowResetsAt,
    bool IsPremium,
    bool IsRegistered,
    bool IsAnonymous);