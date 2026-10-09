namespace Application.Interfaces.Services;

/// <summary>
/// Abstracts Cloudflare R2 (S3-compatible) object storage.
/// </summary>
public interface IStorageService
{
    /// <summary>True khi cấu hình R2 đủ để gọi S3 (access key, secret, endpoint). Cho phép
    /// API khởi động khi thiếu R2 — gọi method mới ném AppException STORAGE_NOT_CONFIGURED.</summary>
    bool IsConfigured { get; }

    /// <summary>Uploads raw bytes and returns the public URL, or null if not configured.</summary>
    Task<string?> UploadAsync(byte[] data, string key, string contentType, CancellationToken ct = default);

    /// <summary>Deletes an object by key. Returns false if the operation fails.</summary>
    Task<bool> DeleteAsync(string key, CancellationToken ct = default);

    /// <summary>Returns the public URL for a given key.</summary>
    string GetPublicUrl(string key);

    /// <summary>Generates a pre-signed URL for direct client uploads.</summary>
    string GeneratePreSignedUrl(string key, string contentType, TimeSpan expiresIn);

    /// <summary>Metadata object; null nếu không tồn tại.</summary>
    Task<StorageObjectInfo?> GetObjectInfoAsync(string key, CancellationToken ct = default);

    /// <summary>Đọc tối đa <paramref name="length"/> byte đầu của object.</summary>
    Task<byte[]> ReadHeadAsync(string key, int length, CancellationToken ct = default);

    /// <summary>V3-21: tổng dung lượng + số object của bucket (liệt kê toàn bộ — job gọi tối đa 1 lần/giờ).</summary>
    Task<(long Bytes, long Objects)> GetUsageAsync(CancellationToken ct = default);
}

public sealed record StorageObjectInfo(long SizeBytes, string? ContentType);
