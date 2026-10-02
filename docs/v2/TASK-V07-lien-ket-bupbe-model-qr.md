# TASK-V07 — Backend: liên kết chặt Búp bê ↔ Model 3D ↔ Mã QR, trạng thái mã, API admin mới

| Mục | Giá trị |
|---|---|
| Giai đoạn | 2 |
| Phụ thuộc | V05 |
| Effort | H |
| Xử lý | D3, N-02, N-07, N-15, N-16, N-23 (mới: seeder ghi đè `model_url` mỗi lần khởi động) |

> Sau task này trang admin cũ `/admin/characters` và `/admin/tokens` sẽ lỗi (API đổi). V09 làm lại — làm V08 → V09 ngay sau.

## 1. Mục tiêu (kiểm được)
1. Một nguồn liên kết duy nhất: `products.model_id`. Cột `characters.product_id` bị bỏ (dữ liệu được chép sang trước).
2. Mã QR có `revoked_at/revoke_reason/batch_label/created_by_staff_id`; trạng thái tính theo 01-CONTRACTS B.7.
3. Chỉ sinh được mã khi búp bê chưa xoá + có model + model có file (`DOLL_HAS_NO_MODEL`).
4. Không xoá được model đang gắn (`MODEL_IN_USE`); không gỡ model khỏi búp bê đã có người sở hữu.
5. API admin đúng 01-CONTRACTS C.3 mục "Búp bê" và "Model 3D" (trừ `upload-url`, `confirm-upload` — V08). Trả DTO, không trả entity.
6. `qrUrl = {FrontendUrl}/scan#t={token}` có trong mọi `TokenDto`.
7. Thưởng búp bê theo vùng so khớp `region_id` trước, chuỗi `region` chỉ là dự phòng (N-07).
8. Seeder không còn ghi đè `model_url` mà Manager đã upload (N-23).

## 2. Phạm vi file
SỬA
- `backend/Domain/Entities/Character.cs`, `DollToken.cs`, `Product.cs` (bỏ collection `Characters`)
- `backend/Infrastructure/Persistence/ApplicationDbContext.cs` (khối Product/Character/DollToken)
- `backend/Infrastructure/Persistence/DatabaseSeeder.cs` (bỏ ghi `characters.product_id`, bỏ `model_url = EXCLUDED.model_url` ở 2 câu upsert characters, bỏ tham số `product_id` nếu có trong INSERT)
- `backend/Infrastructure/Services/TokenService.cs` (+ `Application/Interfaces/Services/ITokenService.cs`)
- `backend/Infrastructure/Repositories/DollTokenRepository.cs` + interface `IDollTokenRepository` (`OwnsDollInRegionAsync`)
- `backend/Application/Services/CheckinService.cs` (CHỈ dòng gọi `OwnsDollInRegionAsync`)
- `backend/WebApi/Controllers/Admin/DollsController.cs` (GHI ĐÈ TOÀN BỘ theo mục 4.6)
- `backend/WebApi/Controllers/GamificationController.cs` (CHỈ chỗ đọc `t.UserId == travelerId` ⇒ thêm `&& t.RevokedAt == null`; hai truy vấn `ownedDolls`, `regionsOwnedByDoll`)
- `backend/WebApi/Controllers/AuthController.cs` (`MigrateAnonymousDataAsync`: chỉ chuyển token chưa thu hồi — thêm điều kiện `RevokedAt == null`)
TẠO
- `backend/Domain/Enums/DollTokenStatus.cs`
- `backend/Application/DTOs/Admin/ModelDtos.cs` (CreateModelRequest, UpdateModelRequest, ModelDto, DollAdminSummary, TokenDto, GenerateTokensRequest, RevokeTokenRequest, LinkModelRequest)
- `backend/WebApi/Controllers/Admin/ModelsController.cs`
- `backend/WebApi/Security/QrUrls.cs`
- `backend/Domain.Tests/Entities/DollTokenStatusTests.cs`, `CharacterTests.cs`
- `backend/WebApi.IntegrationTests/DollAdminTests.cs`
- Migration `LinkDollModelTokenV2`
XOÁ
- `backend/Application/DTOs/Admin/CreateCharacterRequest.cs`, `UpdateCharacterRequest.cs`, `CreateDollRequest.cs`, `GenerateDollTokensRequest.cs` (thay bằng ModelDtos) — grep trước, chỉ xoá khi không còn ai dùng.

## 3. Domain

### 3.1 `DollTokenStatus`
```csharp
namespace Domain.Enums;
public enum DollTokenStatus { Available, Claimed, Revoked, Expired }
```

### 3.2 `DollToken` — thêm
```csharp
public DateTime? RevokedAt { get; private set; }
public string? RevokeReason { get; private set; }
public string? BatchLabel { get; private set; }
public Guid? CreatedByStaffId { get; private set; }

public DollTokenStatus StatusAt(DateTime nowUtc) =>
    RevokedAt.HasValue ? DollTokenStatus.Revoked
    : UserId.HasValue ? DollTokenStatus.Claimed
    : ExpiresAt.HasValue && ExpiresAt.Value <= nowUtc ? DollTokenStatus.Expired
    : DollTokenStatus.Available;

public void SetOrigin(string? batchLabel, Guid? staffId)
{
    BatchLabel = string.IsNullOrWhiteSpace(batchLabel) ? null : batchLabel.Trim()[..Math.Min(batchLabel.Trim().Length, 64)];
    CreatedByStaffId = staffId;
}

/// <summary>Thu hồi mã (in lỗi, mất, hỗ trợ gỡ khỏi user). Không đảo ngược được.</summary>
public void Revoke(string reason, DateTime nowUtc)
{
    if (RevokedAt.HasValue) throw new InvalidOperationException("Token already revoked");
    if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reason is required.", nameof(reason));
    RevokedAt = nowUtc;
    RevokeReason = reason.Trim()[..Math.Min(reason.Trim().Length, 300)];
}
```
Sửa `Claim(Guid userId)`: ném `InvalidOperationException` nếu `RevokedAt.HasValue` ("Token revoked") hoặc đã có `UserId`; đặt `UserId`, `ClaimedAt = UtcNow`, `IsUsed = true`, `UsedAt = UtcNow`
(gộp `MarkAsUsed` vào — giữ `MarkAsUsed()` cho code cũ nếu còn chỗ gọi; grep).

### 3.3 `Character` — bỏ `ProductId`, `Product`; thêm
```csharp
public string? ModelKey { get; private set; }
public long? ModelSizeBytes { get; private set; }
public DateTime? ModelUploadedAt { get; private set; }
public double ModelScale { get; private set; } = 2.0;
public double ModelPositionY { get; private set; } = -1.2;
public DateTime UpdatedAt { get; private set; }
public bool HasFile => !string.IsNullOrWhiteSpace(ModelUrl);

public static Character CreateEmpty(string name, string? description, Guid? regionId, string regionName)
// Id v7, Name trim (bắt buộc, ≤ 100), Region = regionName ?? "", RegionId, ModelUrl = "", AnimationClips = "{}", UpdatedAt = now

public void UpdateDetails(string name, string? description, Guid? regionId, string regionName, double modelScale, double modelPositionY)
// name bắt buộc; modelScale trong [0.1, 10]; modelPositionY trong [-5, 5]; sai ⇒ ArgumentException

public void AttachFile(string url, string key, long sizeBytes, DateTime nowUtc)
// url, key bắt buộc; sizeBytes > 0
```
Giữ `Create(...)` cũ nhưng BỎ tham số `productId` (sửa chỗ gọi trong seeder nếu dùng — seeder dùng SQL thô nên có thể không có).

### 3.4 `Product`: xoá `public virtual ICollection<Character> Characters`.
Thêm: `public bool CanMintTokens => !IsDeleted && ProductType == ProductType.Doll && Model is { IsDeleted: false, HasFile: true };`
(cần `Include(p => p.Model)` khi dùng).

## 4. Hạ tầng & API

### 4.1 `ApplicationDbContext`
- Product: xoá khối `e.HasMany(x => x.Characters)…`.
- Character: xoá `ProductId`; map cột mới (`model_key`, `model_size_bytes`, `model_uploaded_at`, `model_scale` default 2.0, `model_position_y` default -1.2, `updated_at` default `now()`), `e.Ignore(x => x.HasFile);`, `e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();`.
- DollToken: map 4 cột mới; `e.Ignore` không cần (method). Index `idx_doll_tokens_batch_label` trên `(doll_id, batch_label)`.
- Product: `e.Ignore(x => x.CanMintTokens);`

### 4.2 Migration
```bash
dotnet ef migrations add LinkDollModelTokenV2 --project Infrastructure --startup-project WebApi
```
Trong `Up`, TRƯỚC lệnh `DropColumn(product_id)` chèn:
```csharp
migrationBuilder.Sql(@"
UPDATE products p SET model_id = c.id
FROM characters c
WHERE c.product_id = p.id AND p.model_id IS NULL AND c.is_deleted = false
  AND NOT EXISTS (SELECT 1 FROM products p2 WHERE p2.model_id = c.id);");
```
SAU khi thêm cột doll_tokens:
```csharp
migrationBuilder.Sql(@"
UPDATE doll_tokens SET revoked_at = COALESCE(used_at, now()), revoke_reason = 'legacy'
WHERE is_used = true AND user_id IS NULL;");
```
EF có thể sinh lệnh theo thứ tự khác — tự sắp lại để `UPDATE … c.product_id` chạy TRƯỚC `DropColumn`. Kiểm `Down` (thêm lại cột, không cần khôi phục dữ liệu).

### 4.3 `TokenService`
- `GenerateTokenForDollAsync(Guid dollId, CancellationToken)` → đổi thành
  `Task<IReadOnlyList<DollToken>> GenerateTokensAsync(Guid productId, int count, string? batchLabel, Guid? staffId, CancellationToken ct)`:
  vòng `count` lần như code cũ (chống trùng), mỗi token `SetOrigin(batchLabel, staffId)`, `Add`; **SaveChanges 1 lần cuối** (không save trong vòng lặp).
  Không kiểm điều kiện mint ở đây (controller kiểm).
- `ValidateSignedTokenInternalAsync`: sau khi tìm thấy entity, thêm: `RevokedAt != null` ⇒ `Fail("Token revoked")` (V10 sẽ đổi sang mã lỗi).
- Mọi chỗ trong file đang hiểu `IsUsed` = "không dùng được": giữ nguyên ở task này, chỉ thêm kiểm `RevokedAt`. V10 viết lại luồng claim.

### 4.4 `OwnsDollInRegionAsync` (N-07)
```csharp
Task<bool> OwnsDollInRegionAsync(Guid userId, Guid? regionId, string region, CancellationToken ct = default);
// Infrastructure:
_db.DollTokens
   .Where(t => t.UserId == userId && t.RevokedAt == null)
   .Join(_db.Products.Where(p => p.ProductType == ProductType.Doll), t => t.DollId, p => p.Id, (t, p) => p)
   .AnyAsync(p => (regionId != null && p.RegionId == regionId) || p.Region == region, ct);
```
`CheckinService`: `await _dollTokens.OwnsDollInRegionAsync(travelerId, checkpoint.RegionId, checkpoint.Region, ct);`

### 4.5 `QrUrls`
```csharp
namespace WebApi.Security;
public static class QrUrls
{
    public static string For(IConfiguration cfg, string token)
    {
        var baseUrl = (cfg["FrontendUrl"] ?? "http://localhost:3000").TrimEnd('/');
        return $"{baseUrl}/scan#t={Uri.EscapeDataString(token)}";
    }
}
```
(Kiểm Program.cs/`appsettings` xem `FrontendUrl` đọc từ đâu — dùng cùng nguồn đó.)

### 4.6 `DollsController` (GHI ĐÈ) — `[Route("api/v1/admin/dolls")]`, `[Authorize(Policy = StaffPolicies.Manager)]`
Inject: `ApplicationDbContext db` (được phép ở WebApi như controller cũ dùng `_uow.Query()`; chọn MỘT cách và dùng nhất quán — ưu tiên `IUnitOfWork` như code cũ), `ITokenService`, `IStaffAudit`, `IConfiguration`.
| Action | Logic |
|---|---|
| `GET ""` | Mọi product `ProductType == Doll` (cả `IsDeleted`), `Include(Model)`; đếm token theo trạng thái bằng 1 truy vấn group: `Revoked = RevokedAt != null`, `Claimed = RevokedAt == null && UserId != null`, `Expired = RevokedAt == null && UserId == null && ExpiresAt <= now`, `Available = phần còn lại`. Trả `DollAdminSummary[]` sắp `IsDeleted` rồi `Name`. `coverImageUrl` = ảnh `SortOrder` nhỏ nhất, không có thì `ImageUrl`. |
| `GET "{productId:guid}"` | 1 summary + `model` dạng `ModelDto` đầy đủ. Không thấy / không phải Doll ⇒ `NOT_FOUND`. |
| `PUT "{productId:guid}/model"` | body `{ modelId }`. Không thấy ⇒ `NOT_FOUND`. `modelId == null`: có token `Claimed` ⇒ `AppException("MODEL_IN_USE", 409, "Doll has owners; replace the model instead of removing it.", new { reason = "claimed-tokens" })`; ngược lại gỡ. `modelId != null`: model tồn tại & chưa xoá (không ⇒ `NOT_FOUND`); model đã gắn product KHÁC ⇒ `MODEL_IN_USE`. `product.SetModel(modelId)`. Audit `doll.model_linked`. Trả summary. |
| `GET "{productId:guid}/tokens"` | Lọc `status`, `batch`, `search` (chứa trong token, không phân biệt hoa thường), phân trang (pageSize ≤ 100, mặc định 50), sắp `GeneratedAt` giảm dần. `batches` = danh sách `BatchLabel` khác null của búp bê. `ownerEmailMasked`: join traveler → passport_accounts.email → mask. |
| `POST "{productId:guid}/tokens"` | `count` 1..500 (ngoài khoảng ⇒ `VALIDATION_ERROR`). `Include(Model)`; `!product.CanMintTokens` ⇒ `AppException("DOLL_HAS_NO_MODEL", 409, "Link a 3D model with an uploaded file before generating QR codes.")`. `batchLabel` rỗng ⇒ tự đặt `yyyyMMdd-HHmm` (giờ VN, `TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh")` có fallback "SE Asia Standard Time" cho Windows). Gọi `GenerateTokensAsync(…, CurrentStaffId)`. Audit `tokens.generated` summary `"{count} in {batch}"`. |
| `POST "{productId:guid}/tokens/{tokenId:guid}/revoke"` | `reason` bắt buộc ≤ 300. Token không thuộc product ⇒ `NOT_FOUND`; đã revoke ⇒ `CONFLICT`. `Revoke`. Audit `token.revoked` (entityId = tokenId, summary = reason — KHÔNG ghi chuỗi token). Trả `TokenDto`. |
| `GET "{productId:guid}/tokens/export.csv"` | `?batch=` tuỳ chọn. Header `token,qrUrl,status,batchLabel,generatedAt`. Trả `File(Encoding.UTF8.GetPreamble().Concat(bytes).ToArray(), "text/csv; charset=utf-8", $"qr-{slug ?? productId}-{batch ?? "all"}.csv")`. Escape CSV: bọc `"` khi có `,` `"` xuống dòng. |
Mask email: `static string Mask(string email) { var at = email.IndexOf('@'); return at <= 1 ? "***" + email[Math.Max(at,0)..] : email[0] + "***" + email[at..]; }`
**Bỏ** `POST /admin/dolls` (upsert theo vùng) và `DELETE …/tokens/{id}` — thay bằng `revoke`. Búp bê mới tạo ở trang Sản phẩm (`POST /admin/products` với `productType: "Doll"`).
Giữ action `upload-character-model` ở `DollsController` cũ? **Không** — chuyển sang `ModelsController` và để nguyên (V08 xoá).

### 4.7 `ModelsController` — `[Route("api/v1/admin/models")]`, Manager
GET list (`search` theo tên, không phân biệt hoa thường; phân trang; `linkedDoll` từ `ProductsAsModel.FirstOrDefault()`), GET `{id}`, POST (`CreateEmpty`; `regionId` có ⇒ lấy tên region điền `Region`), PUT (`UpdateDetails`), DELETE (có product nào `ModelId == id` — kể cả product đã xoá — ⇒ `MODEL_IN_USE`; ngược lại `SoftDelete`). Mọi mutation audit `model.*`.
Đưa action `upload-character-model` từ DollsController cũ sang đây nguyên văn với route tuyệt đối `[HttpPost("/api/v1/admin/upload-character-model")]` (V08 xoá).
`ModelDto.modelUrl` = `ModelUrl` rỗng ⇒ `null`; `hasFile`.

## 5. Test
**Domain**: `DollTokenStatusTests` — mới tạo `Available`; hết hạn `Expired`; claim `Claimed`; revoke sau claim `Revoked`; claim sau revoke ⇒ ném; revoke 2 lần ⇒ ném; revoke reason rỗng ⇒ ném.
`CharacterTests` — `UpdateDetails` scale 0 ⇒ ném; `AttachFile` ⇒ `HasFile` true.
**Integration `DollAdminTests`** (dùng `StaffTestAuth` role Manager; tạo dữ liệu qua `WithDbAsync`):
1. `ListDolls_IncludesDollWithoutModel` — product Doll không model xuất hiện với `model = null`.
2. `GenerateTokens_WithoutModel_Returns409` — `errorCode = DOLL_HAS_NO_MODEL`.
3. `GenerateTokens_ModelWithoutFile_Returns409`.
4. `GenerateTokens_Ok` — model có `ModelUrl` → POST `{count:3, batchLabel:"lo-1"}` → 3 token, mỗi `qrUrl` kết thúc bằng `/scan#t=` + token, `status = Available`; DB `created_by_staff_id` = staff.
5. `RevokeToken_ChangesStatus_AndIsAudited`.
6. `DeleteLinkedModel_Returns409_MODEL_IN_USE`.
7. `LinkModelUsedByOtherDoll_Returns409`.
8. `UnlinkModel_WithClaimedToken_Returns409`.
9. `TokensList_MasksOwnerEmail` — token claimed bởi traveler có account `binh@example.com` → `ownerEmailMasked = "b***@example.com"`.
10. `ExportCsv_HasBomAndHeader`.
11. Hồi quy `DemoAccountTests` vẫn xanh (token `VID-DEV` claimed, không revoked).
12. `Seeder_DoesNotOverwriteUploadedModelUrl` — đặt `model_url` của character Nàng Tấm = `https://r2.example/models/x.glb`, gọi lại `DatabaseSeeder.SeedAsync(db, true)`, giá trị giữ nguyên.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `cd backend && dotnet build backend.slnx` | 0 error |
| `dotnet test backend.slnx` | fail ≤ mốc; test mới PASS |
| `grep -rn "\.ProductId" backend --include=*.cs \| grep -i "charac" \| grep -v Migrations \| grep -v obj` | rỗng |
| `migrate.ps1` rồi `docker exec vitale_db psql -U postgres -d vitale_db -c "select p.name, p.model_id is not null as has_model from products p where product_type='Doll';"` | Nàng Tấm có model |
| `docker exec vitale_db psql -U postgres -d vitale_db -c "\d characters"` | không còn `product_id`; có `model_scale` |

## 7. Commit
`feat(dolls): V07 liên kết chặt búp bê–model 3D–mã QR, trạng thái mã, API admin búp bê & model`

## 8. Bẫy thường gặp
- EF snapshot: sau khi bỏ `Product.Characters`, EF có thể đề xuất xoá FK cũ — đúng ý; nhưng KHÔNG được drop bảng `characters`.
- Không đổi `Id` của Character/Product đã seed (`NangTamCharacterId`, `HanoiDollProductId`) — token demo trỏ tới.
- Đếm token theo trạng thái làm bằng 1 truy vấn `GroupBy` (không N+1).
- `TimeZoneInfo` trên Linux container là `Asia/Ho_Chi_Minh`, trên Windows là `SE Asia Standard Time` — thử cả hai.
