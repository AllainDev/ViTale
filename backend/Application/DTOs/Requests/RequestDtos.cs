namespace Application.DTOs.Requests;

/// <summary>V13: body POST /api/v1/requests (01-CONTRACTS mục D). <c>Website</c> là bẫy bot (honeypot).</summary>
public sealed record CreateRequestBody(
    string? Type, string? Name, string? Email, string? Phone, string? ContactChannel, string? Language, string? Message,
    string? ProductSlug, int? Quantity, string? DeliveryPlace, DateOnly? DesiredDate, string? AccountEmail, string? Website);

public sealed record CreateRequestResponse(string Code);

/// <summary>Một dòng danh sách phiếu (01-CONTRACTS C.3).</summary>
public sealed record RequestListItem(
    Guid Id, string Code, string Type, string Status, string Name, string Email, string? ProductName, int? Quantity,
    string? AssigneeName, DateTime CreatedAt, DateTime UpdatedAt, double AgeHours);

public sealed record RequestListResponse(IReadOnlyList<RequestListItem> Items, int Total, IReadOnlyDictionary<string, int> Counts);

public sealed record RequestEventDto(string Kind, string? FromStatus, string? ToStatus, string? Body, string? StaffName, DateTime CreatedAt);

public sealed record RequestDetail(
    Guid Id, string Code, string Type, string Status, string Name, string Email, string? ProductName, int? Quantity,
    string? AssigneeName, Guid? AssigneeStaffId, DateTime CreatedAt, DateTime UpdatedAt, double AgeHours,
    string? Phone, string ContactChannel, string Language, string Message, string? DeliveryPlace, DateOnly? DesiredDate,
    string? AccountEmail, Guid? TravelerId, Guid? AccountUserId,
    IReadOnlyList<RequestEventDto> Events, IReadOnlyList<string> AllowedNextStatuses);

public sealed record AssignRequestBody(Guid? StaffId);

public sealed record ChangeRequestStatusBody(string? Status, string? Note);

public sealed record AddRequestNoteBody(string? Body);
