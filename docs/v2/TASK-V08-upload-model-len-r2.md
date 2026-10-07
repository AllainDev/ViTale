# TASK-V08 — Upload model `.glb` thẳng lên Cloudflare R2 (presigned PUT) + xác minh phía server

| Mục | Giá trị |
|---|---|
| Giai đoạn | 2 |
| Phụ thuộc | V07 |
| Effort | H |
| Xử lý | D4, N-19, N-21 |

## 0. Việc của chủ dự án TRƯỚC khi chạy
1. Cloudflare → R2 → bucket assets → **Settings → CORS Policy** → dán (thay domain thật khi deploy):
```json
[
  {
    "AllowedOrigins": ["http://localhost:3000", "https://vitale.vn", "https://www.vitale.vn"],
    "AllowedMethods": ["GET", "HEAD", "PUT"],
    "AllowedHeaders": ["content-type"],
    "ExposeHeaders": ["ETag"],
    "MaxAgeSeconds": 3600
  }
]
```
2. **Object lifecycle rules**: rule xoá tự động (TTS 7 ngày) PHẢI giới hạn prefix audio (vd `tts/`). Không được áp toàn bucket — nếu không model 3D tự mất (N-19).
3. Kết quả V00 mục R2 phải đã được xác nhận.

## 1. Mục tiêu (kiểm được)
1. `POST /api/v1/admin/models/{id}/upload-url` trả URL ký sẵn 15 phút, key `models/{id}/{unix}-{8hex}.glb`, chỉ nhận `.glb` và `sizeBytes` ≤ `R2_MODEL_MAX_BYTES` (mặc định 50 MB).
2. `POST /api/v1/admin/models/{id}/confirm-upload { key }`: key phải thuộc `models/{id}/`; server đọc metadata (tồn tại, kích thước ≤ max) và 4 byte đầu = `glTF`;
   sai ⇒ xoá object + `MODEL_FILE_INVALID`/`MODEL_FILE_TOO_LARGE`; đúng ⇒ `AttachFile`, xoá file cũ (nếu khác key), audit `model.file_uploaded`, trả `ModelDto`.
3. Bỏ đường upload cũ qua server (`upload-character-model`) và bỏ `.glb/.gltf` khỏi `upload-presigned-url` chung.
4. Trình duyệt tải model từ URL công khai R2 được (CORS) — kiểm bằng tay.

## 2. Phạm vi file
SỬA: `backend/Application/Interfaces/Services/IStorageService.cs`, `backend/Infrastructure/Services/R2StorageService.cs`,
`backend/WebApi/Controllers/Admin/ModelsController.cs`, `backend/WebApi/Controllers/Admin/CatalogController.cs` (2 HashSet cho phép),
`backend/Application/DTOs/Admin/ModelDtos.cs` (thêm `ModelUploadUrlRequest`, `ModelUploadUrlResponse`, `ConfirmModelUploadRequest`),
`.env.example` (`R2_MODEL_MAX_BYTES`), mọi class giả implement `IStorageService` trong test.
TẠO: `backend/WebApi.IntegrationTests/FakeStorage.cs`, `backend/WebApi.IntegrationTests/ModelUploadTests.cs`

## 3. Các bước

### 3.1 `IStorageService` — thêm
```csharp
/// <summary>Metadata object; null nếu không tồn tại.</summary>
Task<StorageObjectInfo?> GetObjectInfoAsync(string key, CancellationToken ct = default);
/// <summary>Đọc tối đa <paramref name="length"/> byte đầu của object.</summary>
Task<byte[]> ReadHeadAsync(string key, int length, CancellationToken ct = default);
```
```csharp
public sealed record StorageObjectInfo(long SizeBytes, string? ContentType);
```
(đặt record cùng file interface.)

### 3.2 `R2StorageService` — triển khai (dùng `S3` lười từ V01)
```csharp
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

public async Task<byte[]> ReadHeadAsync(string key, int length, CancellationToken ct = default)
{
    ValidateKey(key);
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
```
`GeneratePreSignedUrl` giữ nguyên (đã ký `ContentType` ⇒ client PHẢI gửi đúng header `Content-Type: model/gltf-binary`).

### 3.3 `ModelsController`
```csharp
private static long MaxModelBytes =>
    long.TryParse(Environment.GetEnvironmentVariable("R2_MODEL_MAX_BYTES"), out var v) && v > 0 ? v : 50L * 1024 * 1024;
private static readonly byte[] GlbMagic = "glTF"u8.ToArray();

[HttpPost("{id:guid}/upload-url")]
public async Task<IActionResult> CreateUploadUrl(Guid id, [FromBody] ModelUploadUrlRequest req, CancellationToken ct)
{
    var model = await LoadModelOr404(id, ct);
    if (!string.Equals(Path.GetExtension(req.FileName), ".glb", StringComparison.OrdinalIgnoreCase))
        throw new AppException("MODEL_FILE_INVALID", 400, "Only .glb files are allowed.");
    if (req.SizeBytes <= 0 || req.SizeBytes > MaxModelBytes)
        throw new AppException("MODEL_FILE_TOO_LARGE", 400, "Model file is too large.", new { maxBytes = MaxModelBytes });
    var key = $"models/{model.Id}/{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant()}.glb";
    var expiresAt = DateTime.UtcNow.AddMinutes(15);
    var url = _storage.GeneratePreSignedUrl(key, "model/gltf-binary", TimeSpan.FromMinutes(15)); // ném STORAGE_NOT_CONFIGURED nếu thiếu R2
    return Ok(new ModelUploadUrlResponse(url, key, "model/gltf-binary", expiresAt));
}

[HttpPost("{id:guid}/confirm-upload")]
public async Task<IActionResult> ConfirmUpload(Guid id, [FromBody] ConfirmModelUploadRequest req, CancellationToken ct)
{
    var model = await LoadModelOr404(id, ct);
    var prefix = $"models/{model.Id}/";
    if (string.IsNullOrWhiteSpace(req.Key) || !req.Key.StartsWith(prefix, StringComparison.Ordinal) || req.Key.Contains(".."))
        throw new AppException("VALIDATION_ERROR", 400, "Invalid key.");
    var info = await _storage.GetObjectInfoAsync(req.Key, ct)
        ?? throw new AppException("MODEL_FILE_INVALID", 400, "Uploaded file not found.");
    if (info.SizeBytes > MaxModelBytes)
    {
        await _storage.DeleteAsync(req.Key, ct);
        throw new AppException("MODEL_FILE_TOO_LARGE", 400, "Model file is too large.", new { maxBytes = MaxModelBytes });
    }
    var head = await _storage.ReadHeadAsync(req.Key, 12, ct);
    if (head.Length < 12 || !head.AsSpan(0, 4).SequenceEqual(GlbMagic) || BitConverter.ToUInt32(head, 4) != 2)
    {
        await _storage.DeleteAsync(req.Key, ct);
        throw new AppException("MODEL_FILE_INVALID", 400, "File is not a valid glTF 2.0 binary.");
    }
    var oldKey = model.ModelKey;
    model.AttachFile(_storage.GetPublicUrl(req.Key), req.Key, info.SizeBytes, DateTime.UtcNow);
    await _uow.SaveChangesAsync(ct);
    if (!string.IsNullOrEmpty(oldKey) && oldKey != req.Key && oldKey.StartsWith("models/", StringComparison.Ordinal))
        await _storage.DeleteAsync(oldKey, ct); // best-effort; DeleteAsync tự log lỗi
    await _audit.LogAsync(StaffAuditActions.ModelFileUploaded, "model", model.Id.ToString(), $"{info.SizeBytes} bytes", ct: ct);
    return Ok(ToDto(model));
}
```
(Byte 4–7 của GLB là version little-endian = 2.) Dùng `IUnitOfWork`/`ApplicationDbContext` giống phần còn lại của controller (V07).
XOÁ action `upload-character-model` (cùng `using` không còn dùng).
Chỉ xoá file cũ có prefix `models/` — KHÔNG xoá `/models/nangtam.glb` (đường dẫn public của frontend) hay key `characters/…` cũ.

### 3.4 `CatalogController` — `AllowedExtensions` bỏ `.glb`, `.gltf`; `AllowedMimeTypes` bỏ `model/gltf-binary`, `model/gltf+json`; bỏ nhánh `folder = "models"` (luôn `images`).

### 3.5 Test với kho giả
`FakeStorage : IStorageService` (in-memory `Dictionary<string, byte[]>`): `IsConfigured => true`; `GeneratePreSignedUrl` trả `https://fake-r2/{key}?sig=1`; `GetPublicUrl` trả `https://cdn.test/{key}`;
thêm method public `Put(string key, byte[] data)` cho test "giả lập trình duyệt PUT".
Trong `ModelUploadTests`, dựng factory con: `_factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => { s.RemoveAll<IStorageService>(); s.AddSingleton<IStorageService>(fake); }))`,
rồi tạo client + cookie như `StaffTestAuth` (helper cần overload nhận `WebApplicationFactory<Program>`; nếu chưa có thì thêm overload — nằm trong phạm vi file test).
1. `UploadUrl_RejectsNonGlb` (`a.gltf`) → 400 `MODEL_FILE_INVALID`.
2. `UploadUrl_RejectsTooLarge` (`sizeBytes = 60_000_000`) → 400 `MODEL_FILE_TOO_LARGE`.
3. `UploadUrl_Ok` → key bắt đầu `models/{id}/`, kết thúc `.glb`.
4. `Confirm_WrongPrefix` (key `models/{khac}/x.glb`) → 400 `VALIDATION_ERROR`.
5. `Confirm_NotGlb_DeletesObject` — `fake.Put(key, "hello world!!"u8)` → 400 `MODEL_FILE_INVALID`; object không còn trong fake.
6. `Confirm_ValidGlb_AttachesFile` — byte: `glTF` + `02 00 00 00` + 4 byte độ dài + 100 byte rác → 200 `hasFile=true`, `modelUrl` = `https://cdn.test/{key}`, `modelSizeBytes` đúng; audit có `model.file_uploaded`.
7. `Confirm_Replace_DeletesOldObject` — confirm lần 2 với key mới → key cũ bị xoá khỏi fake.
8. `CatalogPresign_RejectsGlb` — GET `/api/v1/admin/upload-presigned-url?fileName=a.glb&contentType=model/gltf-binary` → 400.

## 4. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `cd backend && dotnet build backend.slnx && dotnet test WebApi.IntegrationTests/WebApi.IntegrationTests.csproj` | PASS |
| `grep -rn "upload-character-model" backend frontend/src --include=*.cs --include=*.ts --include=*.tsx` | chỉ còn ở trang admin cũ `characters/page.tsx` (V09 xoá) |
| Thủ công (cần R2 thật + V09 hoặc curl): lấy `upload-url`, `curl -X PUT -H "Content-Type: model/gltf-binary" --data-binary @frontend/public/models/nangtam.glb "<uploadUrl>"`, rồi `confirm-upload` | 200; mở `modelUrl` trên trình duyệt tải được file; DevTools không lỗi CORS |

## 5. Commit
`feat(models): V08 upload model .glb thẳng lên R2 bằng URL ký sẵn, xác minh kích thước và chữ ký glTF`

## 6. Bẫy thường gặp
- Client PUT phải gửi đúng `Content-Type: model/gltf-binary` (đã ký) — sai là R2 trả 403 SignatureDoesNotMatch.
- Không gửi cookie/header `X-ViTale-Staff` lên R2 (khác origin, CORS sẽ chặn header lạ).
- `ByteRange(0, 11)` là inclusive ⇒ 12 byte.
