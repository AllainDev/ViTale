namespace Application.DTOs;

// V07 — DTO admin cho búp bê / model 3D / mã QR (01-CONTRACTS C.3).

public sealed record CreateModelRequest(string Name, string? Description, Guid? RegionId);

public sealed record UpdateModelRequest(string Name, string? Description, Guid? RegionId, double ModelScale, double ModelPositionY);

public sealed record LinkedDollRef(Guid ProductId, string Name);

public sealed record ModelDto(
    Guid Id, string Name, string? Description, Guid? RegionId, string? ModelUrl, bool HasFile,
    long? ModelSizeBytes, DateTime? ModelUploadedAt, double ModelScale, double ModelPositionY,
    LinkedDollRef? LinkedDoll, DateTime UpdatedAt);

public sealed record DollModelRef(Guid Id, string Name, bool HasFile);

public sealed record DollTokenCounts(int Available, int Claimed, int Revoked, int Expired);

public sealed record DollAdminSummary(
    Guid ProductId, string Name, string? NameVi, string? Slug, string? CoverImageUrl, bool IsDeleted,
    DollModelRef? Model, DollTokenCounts Tokens);

/// <summary>GET dolls/{productId}: summary + model đầy đủ.</summary>
public sealed record DollAdminDetail(
    Guid ProductId, string Name, string? NameVi, string? Slug, string? CoverImageUrl, bool IsDeleted,
    ModelDto? Model, DollTokenCounts Tokens);

public sealed record TokenDto(
    Guid Id, string Token, string QrUrl, string Status, string? BatchLabel, DateTime GeneratedAt,
    DateTime? ExpiresAt, DateTime? ClaimedAt, string? OwnerEmailMasked, DateTime? RevokedAt, string? RevokeReason);

public sealed record GenerateTokensRequest(int Count, string? BatchLabel);

public sealed record RevokeTokenRequest(string Reason);

public sealed record LinkModelRequest(Guid? ModelId);

// V08 — upload file .glb thẳng lên R2 bằng URL ký sẵn.
public sealed record ModelUploadUrlRequest(string FileName, long SizeBytes);

public sealed record ModelUploadUrlResponse(string UploadUrl, string Key, string ContentType, DateTime ExpiresAt);

public sealed record ConfirmModelUploadRequest(string Key);
