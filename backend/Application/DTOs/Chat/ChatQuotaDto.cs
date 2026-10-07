namespace Application.DTOs.Chat;

/// <summary>V3-08 — GET /chat/quota. <c>Mode</c>: guest_demo | member_trial | owner. Limit/Remaining null khi không đếm.</summary>
public record ChatQuotaDto(string Mode, int? Limit, int? Remaining, DateTime ResetAt);

/// <summary>Một lượt chat đã được cho phép — dùng để hoàn lượt / cộng token sau khi gọi AI.</summary>
public record ChatTicket(Guid TravelerId, DateOnly Day, bool QuestionConsumed);
