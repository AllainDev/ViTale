namespace Application.DTOs.Admin;

/// <summary>V3-01: phân loại từng dòng khi nhập mã đã in (01-CONTRACTS v3).</summary>
public static class QrImportResults
{
    public const string New = "new";
    public const string Attach = "attach";
    public const string ExistsSameBatch = "existsSameBatch";
    public const string Conflict = "conflict";
    public const string InvalidFormat = "invalidFormat";
    public const string InvalidSignature = "invalidSignature";
    public const string DuplicateInFile = "duplicateInFile";
}

public record QrImportCounts(
    int New, int Attach, int ExistsSameBatch, int Conflict,
    int InvalidFormat, int InvalidSignature, int DuplicateInFile);

/// <summary>Một dòng của file — chỉ 6 ký tự cuối, không bao giờ trả mã đầy đủ.</summary>
public record QrImportRowDto(int Line, string Last6, string Result);

public record QrImportPreviewDto(
    Guid PreviewId, DateTime ExpiresAt, Guid ProductId, string ProductName,
    QrImportCounts Counts, IReadOnlyList<QrImportRowDto> Rows, IReadOnlyList<string> Warnings);

public record QrImportCommitRequest(Guid PreviewId, string? BatchLabel, string? Note);

public record QrImportCommitResultDto(Guid BatchId, int Created, int Attached, int Skipped);
