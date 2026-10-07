# TASK-V27 — Backend: quản lý mã QR chặt chẽ (lô, lịch sử, CRUD đầy đủ, thao tác hàng loạt, tải ZIP, chống dò mã)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 5 (bổ sung — chạy SAU V26) |
| Phụ thuộc | V25 (cần V07 trạng thái mã, V10 luồng claim, V15 tài khoản) |
| Effort | **X** (chia 2 phiên: phiên 1 = mục 3–4 dữ liệu + service; phiên 2 = mục 5–7 API, ZIP, chống dò) |
| Xử lý | D15 (`03-BO-SUNG.md`) |

## 1. Mục tiêu (kiểm được)
1. Bảng `doll_token_batches`, `doll_token_events`, `claim_failures` + cột mới `doll_tokens` đúng 03-BO-SUNG; mã cũ được gom vào lô theo `batch_label` (mã không có nhãn ⇒ lô `"legacy"` của búp bê đó).
2. Mọi thay đổi trạng thái mã (kể cả từ luồng khách claim của V10 và admin gỡ búp bê của V15) ghi `doll_token_events` — đặt ghi event ở MỘT chỗ (domain `DollToken` trả event / service chung), không rải rác.
3. API `/api/v1/admin/qr/*` đúng 03-BO-SUNG, chỉ Manager, phân trang chuẩn D16.
4. Tải ZIP ≤ 1000 mã: PNG + SVG + `manifest.csv` + `print-sheet.html`; ghi event `exported`.
5. Xoá cứng/khôi phục/chuyển chủ theo đúng luật D15; thao tác hàng loạt báo rõ mã bị bỏ qua và lý do.
6. Claim sai ≥ 10 lần/giờ/IP ⇒ 429 `CLAIM_TEMPORARILY_BLOCKED` (kể cả với mã sai định dạng).

## 2. Phạm vi file
TẠO
- `backend/Domain/Entities/DollTokenBatch.cs`, `DollTokenEvent.cs`, `ClaimFailure.cs`
- `backend/Application/DTOs/Admin/QrDtos.cs`
- `backend/Infrastructure/Services/QrTokenAdminService.cs` (+ interface `Application/Interfaces/Services/IQrTokenAdminService.cs`)
- `backend/Infrastructure/Services/QrExportService.cs` (+ interface)
- `backend/WebApi/Controllers/Admin/QrController.cs`
- `backend/Domain.Tests/Entities/DollTokenLifecycleTests.cs`, `backend/WebApi.IntegrationTests/QrAdminTests.cs`
- Migration `QrBatchesEventsClaimFailures`
SỬA
- `backend/Domain/Entities/DollToken.cs` (thêm `BatchId`, `Note`, `PrintedAt`, `ExportedAt`; hành vi mục 3.2)
- `backend/Infrastructure/Persistence/ApplicationDbContext.cs`
- `backend/Infrastructure/Services/TokenService.cs` (`GenerateTokensAsync` nhận `batchId`, ghi event `created`)
- `backend/WebApi/Controllers/Admin/DollsController.cs` (CHỈ: `POST {productId}/tokens` gọi `IQrTokenAdminService.CreateBatchAsync` — giữ route & response cũ để UI V09 chạy)
- `backend/Infrastructure/Services/DollOwnershipService.cs` (V10: ghi event `claimed`; đếm `claim_failures`)
- `backend/WebApi/Controllers/Admin/UsersController.cs` (V15: gỡ búp bê ghi event `revoked`)
- `backend/Infrastructure/Infrastructure.csproj` (thêm `QRCoder` **1.6.0** — chạy `dotnet add Infrastructure package QRCoder --version 1.6.0`; lỗi không tìm thấy version ⇒ DỪNG, hỏi chủ dự án, KHÔNG tự chọn version khác)
- `backend/Infrastructure/Services/MaintenanceCleanupService.cs` (xoá `claim_failures` cũ > 1 ngày)

## 3. Domain
### 3.1 Entity mới (khớp 03-BO-SUNG; `Id = Guid.CreateVersion7()`, `ValueGeneratedNever`)
- `DollTokenBatch.Create(productId, label, note, quantity, staffId)` — label 1–64 sau trim; `Rename(label)`, `SetNote(note ≤ 500)`, `MarkExported(now)`, `MarkPrinted(now)`.
- `DollTokenEvent.Create(tokenId, kind, staffId?, travelerId?, detail?)` — `kind` ∈ hằng `DollTokenEventKinds` (tạo class hằng số trong Domain/Constants); detail cắt 500.
- `ClaimFailure` (`IpHash`, `Count`, `WindowStart`).
### 3.2 `DollToken` — hành vi mới (mỗi hàm trả `DollTokenEvent` để service lưu)
```csharp
public DollTokenEvent MarkExported(DateTime now, Guid staffId)      // ExportedAt ??= now
public DollTokenEvent MarkPrinted(DateTime now, Guid staffId)       // PrintedAt ??= now
public DollTokenEvent SetNote(string? note, Guid staffId)           // ≤ 500
public DollTokenEvent ExtendExpiry(DateTime newExpiresAt, DateTime now, Guid staffId)
    // newExpiresAt phải > (ExpiresAt ?? now) và ≤ now + 10 năm, không thì ArgumentException
public DollTokenEvent RevokeBy(string reason, DateTime now, Guid? staffId)   // gọi Revoke() có sẵn (V07)
public DollTokenEvent Restore(string reason, DateTime now, Guid staffId)
    // chỉ khi RevokedAt != null && ClaimedAt == null (chưa từng có chủ) — không thì InvalidOperationException("not-restorable")
public DollTokenEvent TransferTo(Guid newTravelerId, string reason, DateTime now, Guid staffId)
    // chỉ khi Status == Claimed; đổi UserId, ClaimedAt giữ nguyên; detail "from {old8}→{new8}: {reason}" (8 ký tự đầu Guid)
public bool CanHardDelete => ExportedAt == null && PrintedAt == null && ClaimedAt == null && UserId == null;
```
`Claim(...)` của V07 giữ nguyên chữ ký; service gọi xong thì tự tạo event `claimed`.

## 4. Service `QrTokenAdminService`
Phương thức (mọi hàm nhận `staffId`, tự lưu event + gọi `IStaffAudit` với action mới `qr.*`: `qr.batch_created`, `qr.batch_updated`, `qr.exported`, `qr.printed`, `qr.revoked`, `qr.restored`, `qr.transferred`, `qr.deleted`, `qr.noted`, `qr.expiry_changed` — thêm vào `StaffAuditActions`):
- `CreateBatchAsync(productId, count 1..1000, label?, note?, staffId)` — kiểm `product.CanMintTokens` (V07, ⇒ `DOLL_HAS_NO_MODEL`), label trùng trong cùng búp bê ⇒ thêm hậu tố `-2`, `-3`; gọi `TokenService.GenerateTokensAsync(..., batchId)`; trả lô + mã.
- `ListTokensAsync(filter, page, pageSize)` — lọc theo 03-BO-SUNG; `ownerEmail` khớp chính xác (join traveler → account); `search` khớp toàn mã hoặc `EndsWith` 6 ký tự cuối (in hoa). Sắp `GeneratedAt` giảm dần.
- `GetTokenAsync(id)` (kèm events, `staffName` từ `admin_users.display_name`) — ghi audit `qr.viewed`? KHÔNG (quá ồn); chỉ ghi audit khi xuất/tải.
- `UpdateTokenAsync(id, note?, expiresAt?)`, `RevokeAsync`, `RestoreAsync` (`InvalidOperationException` ⇒ `TOKEN_NOT_RESTORABLE`), `DeleteAsync` (`!CanHardDelete` ⇒ `TOKEN_NOT_DELETABLE`; xoá kèm events của nó),
- `TransferAsync(id, email, reason)` — tìm tài khoản đăng ký, chưa xoá, theo email ⇒ traveler liên kết (không có ⇒ `TRANSFER_TARGET_NOT_FOUND`); chủ mới chưa có `ActiveDollId` ⇒ đặt búp bê này; chủ cũ có `ActiveDollId` = búp bê này và không còn mã khác của búp bê ⇒ đặt null.
- `BulkAsync(action, tokenIds | batchId, reason)` — tối đa 1000 (`EXPORT_TOO_LARGE` nếu hơn); từng mã áp luật, mã không hợp lệ đưa vào `skipped` với lý do `"already-revoked" | "has-owner" | "exported-or-printed" | "not-found"`; 1 `SaveChanges` cuối; 1 audit tổng.
- `ListBatchesAsync(productId?, page, pageSize)`, `UpdateBatchAsync(id, label?, note?)`.

## 5. Xuất ZIP — `QrExportService`
```csharp
public async Task<(byte[] Zip, string FileName)> ExportAsync(IReadOnlyList<Guid>? tokenIds, Guid? batchId, bool includeRevoked, Guid staffId, CancellationToken ct)
```
- Lấy mã (giới hạn 1000 ⇒ `EXPORT_TOO_LARGE`); mặc định bỏ mã `Revoked` trừ khi `includeRevoked`.
- `using var ms = new MemoryStream(); using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true)) { … }` (System.IO.Compression — stdlib).
- Với mỗi mã: `qrUrl = QrUrls.For(cfg, token)` (V07);
  PNG: `new PngByteQRCode(new QRCodeGenerator().CreateQrCode(qrUrl, QRCodeGenerator.ECCLevel.M)).GetGraphic(20)` ⇒ `png/{last6}.png`;
  SVG: `new SvgQRCode(data).GetGraphic(10)` ⇒ `svg/{last6}.svg`. Trùng `last6` trong cùng file (rất hiếm) ⇒ thêm `-{n}`.
- `manifest.csv` (UTF-8 BOM): `last6,token,qrUrl,doll,batch,status,generatedAt,expiresAt`.
- `print-sheet.html`: trang A4 tự chứa (CSS `@page { size: A4; margin: 10mm }`, lưới 3×4 ô 60×80 mm như V09 mục 3.3), ảnh QR nhúng base64 PNG; tên búp bê EN/VI; 6 ký tự cuối. HtmlEncode mọi chữ.
- Ghi event `exported` cho từng mã + `MarkExported` của lô (nếu xuất theo lô) + audit `qr.exported` (summary "{n} codes, batch {label}").
- `FileName` = `vitale-qr-{slug}-{batchLabel|selection}-{yyyyMMddHHmm}.zip`.
- Ponytail: tạo ZIP trong bộ nhớ (1000 mã × ~3 KB ≈ 3–5 MB) — đủ; ghi chú `ponytail:` stream ra response nếu sau này cho > 1000.

## 6. `QrController` — `[Route("api/v1/admin/qr")]`, `[Authorize(Policy = StaffPolicies.Manager)]`
Đủ các endpoint ở bảng 03-BO-SUNG. `POST export` trả `File(zip, "application/zip", fileName)`. Lỗi map `InvalidOperationException/ArgumentException` của domain sang mã lỗi đúng bảng (không để lọt 500).
Phân trang: `page ≥ 1`, `pageSize ∈ {10,20,50,100}` (khác ⇒ 20), trả `{ items, total, page, pageSize }`.

## 7. Chống dò mã (sửa `DollOwnershipService.ClaimAsync` của V10)
Ở ĐẦU hàm (trước cả kiểm định dạng):
```
ipHash = HMAC như V26
row = claim_failures[ipHash]; nếu row.WindowStart > now-1h && row.Count >= 10 ⇒ AppException("CLAIM_TEMPORARILY_BLOCKED", 429, …, new { retryAfterSeconds = (row.WindowStart + 1h - now).TotalSeconds })
```
Mỗi lần ném `TOKEN_INVALID` ⇒ tăng đếm (upsert atomic như V26: cửa sổ 1 giờ). Claim thành công KHÔNG reset (tránh xen kẽ mã thật/mã dò). Truyền IP vào service qua tham số mới `string? clientIp` (MeController lấy `RemoteIpAddress`).

## 8. Test
Domain `DollTokenLifecycleTests`: restore khi đã từng có chủ ⇒ ném; `CanHardDelete` sai sau `MarkPrinted`; `ExtendExpiry` lùi về trước ⇒ ném; `TransferTo` khi chưa claim ⇒ ném.
Integration `QrAdminTests` (Manager qua `StaffTestAuth`):
1. `CreateBatch_1000_Ok_And_1001_Rejected`.
2. `ListTokens_FilterByBatchAndStatus_Paged` (`total` đúng, `pageSize=50` ⇒ 50 dòng).
3. `Export_Zip_HasPngSvgManifestSheet` — giải nén trong test (`ZipArchive`) ⇒ có `manifest.csv`, `print-sheet.html`, số PNG = số mã; mỗi mã có event `exported`.
4. `Delete_AfterExport_409_TOKEN_NOT_DELETABLE`; `Delete_Fresh_Ok`.
5. `Restore_RevokedNeverOwned_Ok`; `Restore_DetachedFromUser_409`.
6. `Transfer_ToRegisteredEmail_Ok_SetsActiveDoll`; `Transfer_UnknownEmail_404`.
7. `Bulk_Revoke_ReportsSkipped` (1 mã đã revoke ⇒ trong `skipped` lý do `already-revoked`).
8. `Claim_BruteForce_Blocked` — 10 lần mã sai ⇒ lần 11 (kể cả mã đúng) 429 `CLAIM_TEMPORARILY_BLOCKED`.
9. `Admin_Forbidden_OnQr` (role Admin ⇒ 403).
10. Hồi quy: `DollAdminTests` (V07), `DollClaimTests` (V10) xanh — test claim song song của V10 dùng mã đúng nên không bị chặn.

## 9. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| backend build + test toàn bộ | PASS / ≤ mốc |
| `migrate.ps1` + `select label, quantity from doll_token_batches;` | có lô từ dữ liệu cũ |
| Tải ZIP 12 mã qua `curl` (cookie Manager), mở `print-sheet.html` bằng trình duyệt, in thử | 1 trang A4, quét QR ra `/scan#t=…` |

## 10. Commit
`feat(qr): V27 quản lý mã QR theo lô, lịch sử từng mã, CRUD + thao tác hàng loạt, tải ZIP, chống dò mã`
