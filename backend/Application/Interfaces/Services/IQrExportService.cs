namespace Application.Interfaces.Services;

public interface IQrExportService
{
    Task<(byte[] Zip, string FileName)> ExportAsync(
        IReadOnlyList<Guid>? tokenIds,
        Guid? batchId,
        bool includeRevoked,
        Guid staffId,
        CancellationToken ct);
}