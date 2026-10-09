using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Application.Interfaces.Services;
using Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// Cloudflare R2 object storage service (S3-compatible).
/// Client S3 khởi tạo lười — khi thiếu cấu hình R2 thì <see cref="IsConfigured"/>
/// trả false và mọi method gọi S3 sẽ ném <see cref="AppException"/> 503
/// STORAGE_NOT_CONFIGURED (F-037).
/// </summary>
public class R2StorageService : IStorageService
{
    private readonly string _accessKey;
    private readonly string _secretKey;
    private readonly string _endpoint;
    private readonly Lazy<IAmazonS3> _s3;
    private readonly string _bucket;
    private readonly string _publicUrl;
    private readonly ILogger<R2StorageService> _logger;

    public R2StorageService(ILogger<R2StorageService> logger)
    {
        _logger = logger;
        _bucket = Environment.GetEnvironmentVariable("CLOUDFLARE_R2_BUCKET_ASSETS") ?? "vitale-assets";
        _publicUrl = Environment.GetEnvironmentVariable("CLOUDFLARE_R2_PUBLIC_URL") ?? string.Empty;

        _accessKey = Environment.GetEnvironmentVariable("CLOUDFLARE_R2_ACCESS_KEY") ?? string.Empty;
        _secretKey = Environment.GetEnvironmentVariable("CLOUDFLARE_R2_SECRET_KEY") ?? string.Empty;
        _endpoint  = Environment.GetEnvironmentVariable("CLOUDFLARE_R2_ENDPOINT")   ?? string.Empty;

        _s3 = new Lazy<IAmazonS3>(() =>
        {
            var credentials = new BasicAWSCredentials(_accessKey, _secretKey);
            var config = new AmazonS3Config
            {
                ServiceURL            = _endpoint,
                ForcePathStyle        = true,   // R2 requires path-style access
                AuthenticationRegion  = "auto", // R2 uses "auto" region
            };
            return new AmazonS3Client(credentials, config);
        });
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_accessKey)
        && !string.IsNullOrWhiteSpace(_secretKey)
        && !string.IsNullOrWhiteSpace(_endpoint);

    private IAmazonS3 S3 => IsConfigured
        ? _s3.Value
        : throw new AppException(
            "STORAGE_NOT_CONFIGURED", 503,
            "File storage is not configured.");

    /// <inheritdoc />
    public async Task<string?> UploadAsync(
        byte[] data,
        string key,
        string contentType,
        CancellationToken ct = default)
    {
        ValidateKey(key);
        var s3 = S3; // ném STORAGE_NOT_CONFIGURED sớm nếu thiếu config

        if (string.IsNullOrEmpty(_publicUrl))
        {
            _logger.LogWarning("R2 not configured (CLOUDFLARE_R2_PUBLIC_URL empty) — upload skipped");
            return null;
        }

        try
        {
            using var ms = new MemoryStream(data);
            var request = new PutObjectRequest
            {
                BucketName  = _bucket,
                Key         = key,
                InputStream = ms,
                ContentType = contentType,
                DisablePayloadSigning = true
            };

            await s3.PutObjectAsync(request, ct);

            var publicUrl = $"{_publicUrl.TrimEnd('/')}/{key}";
            _logger.LogInformation("Uploaded to R2: {Key} → {Url}", key, publicUrl);
            return publicUrl;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "R2 upload failed for key {Key}", key);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(string key, CancellationToken ct = default)
    {
        ValidateKey(key);
        var s3 = S3;
        try
        {
            await s3.DeleteObjectAsync(_bucket, key, ct);
            _logger.LogInformation("Deleted from R2: {Key}", key);
            return true;
        }
        catch (AppException) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "R2 delete failed for key {Key}", key);
            return false;
        }
    }

    /// <inheritdoc />
    public string GetPublicUrl(string key)
    {
        ValidateKey(key);
        return string.IsNullOrEmpty(_publicUrl) ? key : $"{_publicUrl.TrimEnd('/')}/{key}";
    }

    /// <inheritdoc />
    public string GeneratePreSignedUrl(string key, string contentType, TimeSpan expiresIn)
    {
        ValidateKey(key);
        var s3 = S3;

        var request = new GetPreSignedUrlRequest
        {
            BucketName = _bucket,
            Key = key,
            Verb = HttpVerb.PUT,
            Expires = DateTime.UtcNow.Add(expiresIn),
            ContentType = contentType
        };

        return s3.GetPreSignedURL(request);
    }

    /// <inheritdoc />
    public async Task<StorageObjectInfo?> GetObjectInfoAsync(string key, CancellationToken ct = default)
    {
        ValidateKey(key);
        try
        {
            var meta = await S3.GetObjectMetadataAsync(new GetObjectMetadataRequest { BucketName = _bucket, Key = key }, ct);
            return new StorageObjectInfo(meta.ContentLength, meta.Headers.ContentType);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound) { return null; }
    }

    /// <inheritdoc />
    public async Task<byte[]> ReadHeadAsync(string key, int length, CancellationToken ct = default)
    {
        ValidateKey(key);
        // ByteRange là inclusive ⇒ (0, length - 1) = length byte.
        using var res = await S3.GetObjectAsync(new GetObjectRequest { BucketName = _bucket, Key = key, ByteRange = new ByteRange(0, length - 1) }, ct);
        var buf = new byte[length];
        var read = 0;
        while (read < length)
        {
            var n = await res.ResponseStream.ReadAsync(buf.AsMemory(read, length - read), ct);
            if (n == 0) break;
            read += n;
        }
        return buf[..read];
    }

    private static void ValidateKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Key cannot be null or empty", nameof(key));

        if (key.Contains("../") || key.Contains("..\\"))
            throw new ArgumentException("Path traversal is not allowed in object key", nameof(key));
    }

    /// <inheritdoc />
    // ponytail: liệt kê cả bucket (1000 object/lượt) — ổn tới vài trăm nghìn object; lớn hơn thì đọc metric R2 qua Cloudflare GraphQL.
    public async Task<(long Bytes, long Objects)> GetUsageAsync(CancellationToken ct = default)
    {
        var s3 = S3;
        long bytes = 0, count = 0;
        var req = new ListObjectsV2Request { BucketName = _bucket };
        ListObjectsV2Response res;
        do
        {
            res = await s3.ListObjectsV2Async(req, ct);
            foreach (var o in res.S3Objects ?? []) { bytes += o.Size ?? 0; count++; }
            req.ContinuationToken = res.NextContinuationToken;
        } while (res.IsTruncated == true);
        return (bytes, count);
    }
}
