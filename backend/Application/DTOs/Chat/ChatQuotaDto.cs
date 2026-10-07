namespace Application.DTOs.Chat;

public record ChatQuotaDto(int Limit, int Used, int Remaining, int WindowHours);