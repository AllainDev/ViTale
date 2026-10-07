namespace Application.DTOs.Quota;

public record GreetingRequest(
    Guid? SessionId,
    string Language);          // "vi" only in Phase 1

public record GreetingResponse(
    string Message,
    Guid? SessionId);