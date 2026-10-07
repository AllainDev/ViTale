using Domain.Enums;

namespace Application.DTOs.Subscription;

public record SubscriptionStatusDto(
    bool IsActive,
    SubscriptionPlan? Plan,
    SubscriptionStatus Status,
    DateTime? StartedAt,
    DateTime? ExpiresAt,
    DateTime? CancelledAt,
    bool CreatedByAdmin);