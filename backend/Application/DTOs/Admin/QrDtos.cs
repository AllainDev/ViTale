namespace Application.DTOs.Admin;

public record QrBatchSummaryDto(
    Guid Id, string Label, Guid ProductId, string ProductName,
    int TotalCount, int Available, int Claimed, int Revoked,
    DateTime CreatedAt, string? CreatedByStaffName, string? Note, DateTime? LastExportedAt, DateTime? LastPrintedAt);

public record QrBatchListDto(IReadOnlyList<QrBatchSummaryDto> Items, int Total, int Page, int PageSize);

public record QrTokenSummaryDto(
    Guid Id, string TokenLast6, Guid ProductId, string ProductName,
    Guid? BatchId, string? BatchLabel, string Status,
    bool IsPrinted, bool IsExported,
    string? OwnerEmailMasked, DateTime GeneratedAt, DateTime? ExpiresAt, Guid? ClaimedByTravelerId);

public record QrTokenDetailDto(
    QrTokenSummaryDto Token, IReadOnlyList<QrTokenEventDto> Events);

public record QrTokenListDto(IReadOnlyList<QrTokenSummaryDto> Items, int Total, int Page, int PageSize);

public record QrTokenEventDto(Guid Id, string Kind, string? ActorName, string? Note, DateTime CreatedAt);

public record QrTokenFilter(
    Guid? ProductId,
    Guid? BatchId,
    string? Status,
    string? Search,
    string? OwnerEmail,
    bool? Printed);

public record QrBulkSkipDto(Guid TokenId, string Reason);

public record QrBulkResultDto(int TotalRequested, int Succeeded, int Skipped, IReadOnlyList<QrBulkSkipDto> SkippedList);