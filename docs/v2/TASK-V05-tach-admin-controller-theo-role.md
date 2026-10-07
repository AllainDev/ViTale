# TASK-V05 — Tách `AdminController` (1.242 dòng) thành controller theo role + áp quyền + ghi nhật ký thao tác

| Mục | Giá trị |
|---|---|
| Giai đoạn | 1 |
| Phụ thuộc | V04 |
| Effort | H (nhiều dòng nhưng chủ yếu cắt–dán; rủi ro là sót/đổi logic) |
| Xử lý | D1, N-01 (tạm), N-02 (một phần) |

## 1. Mục tiêu
1. Mỗi nhóm chức năng có controller riêng trong `WebApi/Controllers/Admin/`, gắn đúng policy D1. Không còn `AdminController.cs`.
2. **Đường dẫn API GIỮ NGUYÊN** (trừ `accounts` → `users`), logic GIỮ NGUYÊN — đây là refactor + phân quyền, không thêm tính năng.
3. Manager gọi API người dùng ⇒ 403; Admin gọi API sản phẩm ⇒ 403 (test chứng minh).
4. N-01: danh sách người dùng không còn trả `passwordHash`/token (DTO tạm `MapAccount` đã có).
5. Mọi action thay đổi dữ liệu gọi `IStaffAudit.LogAsync(...)` với action ở `StaffAuditActions`.

## 2. Phạm vi file
TẠO (namespace `WebApi.Controllers.Admin`, tất cả kế thừa `StaffControllerBase`)
| File | Route class | Policy | Chứa (cắt nguyên văn từ AdminController) |
|---|---|---|---|
| `CatalogController.cs` | `api/v1/admin` | `StaffPolicies.Manager` | `upload-product-image`, `upload-presigned-url`, `products` (GET list, GET {id}, GET doll-options, POST, PUT, DELETE), `products/{id}/images` (POST, DELETE, PUT order), helper map sản phẩm (đoạn `Accessories =`, `Images =`…), hằng `AllowedExtensions`, `AllowedMimeTypes` |
| `DollsController.cs` | `api/v1/admin` | `StaffPolicies.Manager` | `upload-character-model`, `characters` (GET, POST, PUT, DELETE), `dolls` (GET, POST), `dolls/{dollId}/tokens` (GET, POST, DELETE) |
| `ContentController.cs` | `api/v1/admin` | `StaffPolicies.Manager` | `checkpoints` (GET, POST, PATCH, DELETE), `regions` (sync-from-legacy, GET, GET options, POST, PUT, DELETE) |
| `UsersController.cs` | `api/v1/admin/users` | `StaffPolicies.Admin` | từ `accounts`: GET list (sửa trả `MapAccount`), `{id}/toggle-lock` (trả `MapAccount`), DELETE `{id}`, PATCH `{id:guid}/verify-email`, helper `MapAccount` |
SỬA: `frontend` KHÔNG sửa ở task này. Test: `AdminVerifyEmailTests.cs` (đường dẫn `accounts` → `users`), `AdminProductImagesTests.cs` (dùng role Manager), `CollectionsDetailTests.cs` nếu có gọi admin.
TẠO test: `WebApi.IntegrationTests/StaffRoleSeparationTests.cs`
XOÁ: `backend/WebApi/Controllers/AdminController.cs`

## 3. Cách làm (bắt buộc theo thứ tự — tránh mất code)
1. `cp backend/WebApi/Controllers/AdminController.cs /tmp/AdminController.orig.cs` (bản đối chiếu, không commit).
2. Liệt kê action gốc: `grep -n "\[Http" /tmp/AdminController.orig.cs | wc -l` → ghi con số N (dự kiến 39 sau khi V04 xoá Login).
3. Tạo 4 controller. Mỗi controller:
```csharp
[Route("api/v1/admin")]               // UsersController: "api/v1/admin/users"
[Authorize(Policy = StaffPolicies.Manager)]   // UsersController: StaffPolicies.Admin
public class CatalogController : StaffControllerBase
{
    // chỉ inject những dependency mà các action được chuyển sang thực sự dùng
}
```
   `[Authorize(Policy=…)]` ở class con CỘNG DỒN với `AnyStaff` ở base — đúng ý (phải là nhân viên VÀ đúng role).
4. Cắt–dán TỪNG action **nguyên văn**, kèm `using` cần thiết. Chỉ được đổi:
   - route attribute của nhóm accounts: `[HttpGet("accounts")]` → `[HttpGet]`, `[HttpPut("accounts/{id}/toggle-lock")]` → `[HttpPut("{id}/toggle-lock")]`, `[HttpDelete("accounts/{id}")]` → `[HttpDelete("{id}")]`, `[HttpPatch("accounts/{id:guid}/verify-email")]` → `[HttpPatch("{id:guid}/verify-email")]`;
   - `GetAccounts`: `items` → `items.Select(MapAccount).ToList()`; `ToggleAccountLock`: `return Ok(MapAccount(account));`;
   - thêm audit (mục 4).
5. Đếm lại: tổng `[Http` trong 4 file mới = N. Không bằng ⇒ DỪNG, tìm action sót.
6. Xoá `AdminController.cs`. `dotnet build`.

## 4. Audit — chèn NGAY TRƯỚC `return` thành công của action thay đổi dữ liệu
Inject `IStaffAudit _audit`. Mẫu: `await _audit.LogAsync(StaffAuditActions.ProductCreated, "product", product.Id.ToString(), product.Name, ct: ct);`
| Action | Hằng | entityType |
|---|---|---|
| POST products / PUT / DELETE | ProductCreated / ProductUpdated / ProductDeleted | product |
| POST/DELETE/PUT order images | ProductUpdated (summary "images") | product |
| POST/PUT/DELETE characters | ModelCreated / ModelUpdated / ModelDeleted | model |
| upload-character-model | ModelFileUploaded | model (entityId = key) |
| POST dolls | ProductCreated (summary "doll upsert") | product |
| POST tokens | TokensGenerated (summary `$"{count} tokens"`) | product |
| DELETE token | TokenRevoked | token |
| regions POST/PUT/DELETE, sync | RegionCreated/RegionUpdated/RegionDeleted | region |
| checkpoints POST/PATCH/DELETE | CheckpointCreated/CheckpointUpdated/CheckpointDeleted | checkpoint |
| users toggle-lock | UserLocked hoặc UserUnlocked (theo kết quả) | user |
| users DELETE | UserDeleted | user |
| users verify-email | UserVerified | user |
KHÔNG ghi giá trị nhạy cảm (mật khẩu, token QR đầy đủ) vào `summary`.

## 5. Test `StaffRoleSeparationTests.cs`
```csharp
[Theory]
[InlineData("GET", "/api/v1/admin/users")]
[InlineData("PATCH", "/api/v1/admin/users/00000000-0000-0000-0000-000000000001/verify-email")]
public async Task Manager_CannotUseAdminEndpoints(string method, string url) // → 403 FORBIDDEN_ROLE

[Theory]
[InlineData("GET", "/api/v1/admin/products")]
[InlineData("GET", "/api/v1/admin/dolls")]
[InlineData("GET", "/api/v1/admin/characters")]
[InlineData("GET", "/api/v1/admin/regions")]
[InlineData("GET", "/api/v1/admin/checkpoints")]
[InlineData("POST", "/api/v1/admin/products")]
public async Task Admin_CannotUseManagerEndpoints(string method, string url) // → 403 FORBIDDEN_ROLE

[Fact] public async Task Manager_CanListProducts()  // 200
[Fact] public async Task Admin_CanListUsers_WithoutSecrets() // 200, body KHÔNG chứa "passwordHash", "emailVerificationToken", "passwordResetToken"
[Fact] public async Task Anonymous_Gets401() // GET /api/v1/admin/products không cookie → 401 STAFF_UNAUTHENTICATED
[Fact] public async Task Mutation_WritesAuditLog() // Manager POST products hợp lệ → staff_audit_logs có action "product.created" với staff_id đúng
```
Gửi body rỗng `{}` cho POST/PATCH — 403 phải trả TRƯỚC khi validate body.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `test -e backend/WebApi/Controllers/AdminController.cs && echo CON || echo DA_XOA` | `DA_XOA` |
| `grep -c "\[Http" backend/WebApi/Controllers/Admin/{Catalog,Dolls,Content,Users}Controller.cs` | tổng = N |
| `cd backend && dotnet build backend.slnx` | 0 error |
| `dotnet test WebApi.IntegrationTests/WebApi.IntegrationTests.csproj` | PASS |
| `diff <(grep -o 'Http[A-Za-z]*("[^"]*")' /tmp/AdminController.orig.cs \| sort) <(cat backend/WebApi/Controllers/Admin/*.cs \| grep -o 'Http[A-Za-z]*("[^"]*")' \| sort)` | chỉ khác ở 4 route accounts→users (và `auth/*` của StaffAuthController) |
| `powershell ... scripts/verify.ps1` | không hồi quy |

## 7. Commit
`refactor(admin): V05 tách AdminController thành controller theo role Admin/Manager, ghi nhật ký thao tác`

## 8. Bẫy thường gặp
- Không "dọn code" trong lúc chuyển (giữ nguyên comment, tên biến, format). Diff logic phải bằng 0.
- Các action trả thẳng entity EF (characters) giữ nguyên ở task này — V07 thay bằng DTO.
- `StaffControllerBase` đã có `[ApiController]` — không lặp lại cũng được, lặp lại không sao.
