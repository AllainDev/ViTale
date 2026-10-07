using Application.DTOs.Admin;

namespace Application.Interfaces.Services;

/// <summary>V27: CRUD + thao tác hàng loạt mã QR theo lô (Manager).</summary>
public interface IQrTokenAdminService
{
    Task<QrBatchSummaryDto> CreateBatchAsync(Guid productId, int count, string? label, string? note, Guid staffId, CancellationToken ct);
    Task<QrBatchSummaryDto> UpdateBatchAsync(Guid batchId, string? label, string? note, CancellationToken ct);
    Task<QrBatchListDto> ListBatchesAsync(Guid? productId, int page, int pageSize, CancellationToken ct);

    Task<QrTokenListDto> ListTokensAsync(QrTokenFilter filter, int page, int pageSize, CancellationToken ct);
    Task<QrTokenDetailDto?> GetTokenAsync(Guid tokenId, CancellationToken ct);

    Task<QrTokenDetailDto> UpdateTokenAsync(Guid tokenId, string? note, DateTime? expiresAt, CancellationToken ct);
    Task<QrTokenDetailDto> RevokeAsync(Guid tokenId, string reason, Guid staffId, CancellationToken ct);
    Task<QrTokenDetailDto> RestoreAsync(Guid tokenId, Guid staffId, CancellationToken ct);
    Task DeleteAsync(Guid tokenId, Guid staffId, CancellationToken ct);

    Task<QrBulkResultDto> BulkRevokeAsync(IReadOnlyList<Guid> tokenIds, string reason, Guid staffId, CancellationToken ct);
    Task<QrBulkResultDto> BulkMarkPrintedAsync(IReadOnlyList<Guid> tokenIds, Guid staffId, CancellationToken ct);

    /// <summary>V27 §4: chuyển mã đã claim sang tài khoản khác (theo email).</summary>
    Task<QrTokenDetailDto> TransferAsync(Guid tokenId, string email, string reason, Guid staffId, CancellationToken ct);
}