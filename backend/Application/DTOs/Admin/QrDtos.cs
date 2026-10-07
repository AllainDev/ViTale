namespace Application.DTOs.Admin;

public record QrBatchSummaryDto(
    Guid Id, string Label, Guid ProductId, string ProductName,
    int TotalCount, int Available, int Claimed, int Revoked,
    DateTime CreatedAt, string? CreatedByStaffName, string? Note, DateTime? LastExportedAt, DateTime? LastPrintedAt);

public record QrBatchListDto(IReadOnlyList<QrBatchSummaryDto> Items, int Total, int Page, int PageSize);

/// <summary>V3-02: thêm Token/QrUrl (Manager in/đối chiếu), OwnerEmail đầy đủ (E8), ClaimedAt.</summary>
public record QrTokenSummaryDto(
    Guid Id, string TokenLast6, Guid ProductId, string ProductName,
    Guid? BatchId, string? BatchLabel, string Status,
    bool IsPrinted, bool IsExported,
    string? OwnerEmailMasked, DateTime GeneratedAt, DateTime? ExpiresAt, Guid? ClaimedByTravelerId,
    string Token, string QrUrl, string? OwnerEmail, DateTime? ClaimedAt);

public record QrTokenDetailDto(
    QrTokenSummaryDto Token, IReadOnlyList<QrTokenEventDto> Events);

/// <summary>Số mã theo trạng thái trong cùng bộ lọc (bỏ qua lọc trạng thái) — thẻ đếm nhanh.</summary>
public record QrStatusCounts(int Total, int Available, int Claimed, int Revoked, int Expired);

public record QrTokenListDto(IReadOnlyList<QrTokenSummaryDto> Items, int Total, int Page, int PageSize, QrStatusCounts Counts);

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