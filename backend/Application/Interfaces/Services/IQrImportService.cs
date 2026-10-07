using Application.DTOs.Admin;

namespace Application.Interfaces.Services;

/// <summary>V3-01: nhập mã QR đã in theo lô — xem trước (dry-run) rồi xác nhận.</summary>
public interface IQrImportService
{
    Task<QrImportPreviewDto> PreviewAsync(byte[] file, Guid productId, Guid staffId, CancellationToken ct);

    Task<QrImportCommitResultDto> CommitAsync(Guid previewId, string? batchLabel, string? note, Guid staffId, CancellationToken ct);
}
