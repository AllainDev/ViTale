namespace Application.DTOs.Admin;

public record QrExportRequest(IReadOnlyList<Guid>? TokenIds, Guid? BatchId, bool IncludeRevoked = false);