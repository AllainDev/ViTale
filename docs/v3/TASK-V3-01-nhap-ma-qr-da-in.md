# TASK-V3-01 — Công cụ "Nhập mã đã in" + nhập Lô 01 (50 mã Nàng Tấm)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 0 (gấp) |
| Phụ thuộc | V3-00 |
| Effort | H |
| Xử lý | E8, D17, FINDINGS V3-002 |
| Skill | `api-design`, `csharp-testing`, `security-review` |

## 1. Mục tiêu (kiểm được)
1. Manager tải lên `danh-sach-ma.csv` của một lô đã in → xem trước (dry-run) → xác nhận → mã nằm trong DB, thuộc 1 **lô** có tên, trạng thái `Available`, có event `created`.
2. Nhập lại cùng file ⇒ 0 mã mới, không lỗi (idempotent).
3. Mã đã có trong DB nhưng **chưa thuộc lô nào** (vd đã chạy `nhap-vao-db.sql` trên dev) ⇒ được **gắn vào lô** (`attach`), không tạo trùng.
4. Mã sai chữ ký HMAC / sai định dạng / thuộc búp bê khác ⇒ bị từ chối, liệt kê rõ.
5. Không đổi định dạng token, thuật toán ký, `DOLL_TOKEN_HMAC_SECRET` (D17).

## 2. Hiện trạng
- File lô 01 (git bỏ qua, KHÔNG commit): `Claude outputs/qr-lo-01-nang-tam/noi-bo/danh-sach-ma.csv` — cột `stt,ma_ngan,token,url_trong_qr,qr_version`, có BOM UTF-8, 51 dòng (50 mã + mã KIỂM THỬ `…8RCE1X`).
- `DollToken` (`backend/Domain/Entities/DollToken.cs`): trạng thái tính từ cột (`StatusAt`), có `BatchId`, `BatchLabel`, `SetOrigin`, `Note`.
- Lô: bảng `doll_token_batches` + event `doll_token_events` (V27). Tạo lô hiện có ở `IQrTokenAdminService` (`POST /admin/qr/batches`).
- Kiểm chữ ký: `Infrastructure/Services/TokenService.cs` + `DollTokenSecret.cs` — **tìm hàm kiểm định dạng/chữ ký thuần (không cần userId)**; nếu chỉ có `ValidateTokenAsync(token, userId)` thì tách phần kiểm chữ ký ra hàm `bool IsWellFormedAndSigned(string token)` dùng chung, KHÔNG viết thuật toán thứ hai.

## 3. Phạm vi file
Backend:
- SỬA `Infrastructure/Services/TokenService.cs` (+ interface `Application/Interfaces/Services/ITokenService.cs`) — chỉ để lộ hàm kiểm chữ ký thuần nếu chưa có.
- TẠO `Application/Interfaces/Services/IQrImportService.cs`, `Infrastructure/Services/QrImportService.cs`
- TẠO entity `Domain/Entities/QrImportPreview.cs` + cấu hình trong `ApplicationDbContext.cs` + migration `QrImportPreviews`
- SỬA `WebApi/Controllers/Admin/QrController.cs` (2 action mới), `WebApi/Program.cs` (đăng ký DI)
- TẠO test `Application.Tests/Services/QrImportCsvParserTests.cs`, `WebApi.IntegrationTests/QrImportTests.cs`
Frontend:
- TẠO `src/components/admin/qr/ImportDialog.tsx`; SỬA `src/lib/adminQr.ts`, `src/app/admin/qr/page.tsx` (nút "Nhập mã đã in")
- TẠO `src/components/admin/__tests__/ImportDialog.test.tsx`

## 4. Các bước
### Backend
1. **Parser CSV** (hàm thuần, test được): bỏ BOM; tự nhận dấu `,` hoặc `;`; bỏ dòng trống; tìm cột `token`, nếu không có thì cột `url_trong_qr`/`url` và lấy phần sau `#t=`; trim, viết hoa; giới hạn 2 MB và 1000 dòng ⇒ quá thì `IMPORT_FILE_INVALID`.
2. **Preview** `POST /api/v1/admin/qr/import/preview` (Manager, multipart `file` + `productId`):
   - Búp bê phải tồn tại, chưa xoá, có model đã lên R2 (luật D3) — nếu chưa có model R2 (Nàng Tấm hiện đang dùng `/models/nangtam.glb`) thì **vẫn cho nhập** nhưng `warnings` ghi rõ; KHÔNG chặn (mã đã in rồi).
   - Phân loại mỗi dòng: `new` (hợp lệ, chưa có) · `attach` (có trong DB, cùng búp bê, `BatchId` null) · `existsSameBatch` (đã nhập rồi) · `conflict` (có trong DB nhưng búp bê khác hoặc đã thuộc lô khác) · `invalidFormat` · `invalidSignature` · `duplicateInFile`.
   - Lưu `qr_import_previews` (payload = danh sách mã hợp lệ + phân loại), hết hạn 15 phút. Trả theo `01-CONTRACTS.md` — **chỉ 6 ký tự cuối**, không trả mã đầy đủ.
3. **Commit** `POST /api/v1/admin/qr/import/commit` `{ previewId, batchLabel, note? }`:
   - Preview phải của chính nhân viên đó, chưa hết hạn, chưa commit ⇒ không thì `IMPORT_PREVIEW_EXPIRED`.
   - 1 transaction: tạo lô (`label` unique theo búp bê — trùng thì 409 như V27), tạo mã `new` với `generated_at` = giờ hiện tại, `expires_at` = +5 năm (như lô 01), `SetOrigin(label, staffId)`, event `created` (detail: "nhập từ file"); `attach`: gán `BatchId` + `BatchLabel` + event `noted` ("gắn vào lô khi nhập"). Đánh dấu preview `committed_at`.
   - Ghi `staff_audit_logs` (hành động mới `qr.import`).
4. Mọi lỗi theo D10; không log chuỗi mã đầy đủ.

### Frontend (admin, tiếng Việt)
5. Nút **"Nhập mã đã in"** cạnh "Tạo lô mã" trên trang `/admin/qr`.
6. `ImportDialog` 3 bước: (1) chọn búp bê + file `.csv`; (2) bảng tổng hợp số lượng theo loại (màu: xanh = mới/gắn, xám = đã có, đỏ = lỗi) + bảng dòng lỗi (dòng, 6 ký tự cuối, lý do tiếng Việt); nút Xác nhận chỉ bật khi `new + attach > 0`; (3) kết quả "Đã nhập X mã, gắn Y mã vào lô …" + nút "Xem lô".
7. Tên lô gợi ý sẵn: `Lô 01 — Nàng Tấm` khi tên file chứa `lo-01`; ngược lại để trống bắt nhập.

## 5. Test
- Parser: BOM, `;`, dòng trống, cột `url_trong_qr`, chữ thường, 1001 dòng ⇒ lỗi.
- Integration: file 10 mã (3 hợp lệ ký bằng secret test, 2 trùng trong file, 1 sai chữ ký, 1 sai định dạng, 3 đã có cùng búp bê chưa có lô) ⇒ counts đúng; commit ⇒ 3 `new` + 3 `attach`; commit lại ⇒ 410; preview lại ⇒ toàn `existsSameBatch`; role Admin ⇒ 403; thiếu `X-ViTale-Staff` ⇒ bị chặn như V04.
- Frontend: dialog hiện đúng số; nút Xác nhận disable khi không có mã hợp lệ.

## 6. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| `dotnet build backend.slnx` + `dotnet test backend.slnx` | PASS |
| `npm run build`, `npm test` (frontend) | PASS |
| Dev: chạy `nhap-vao-db.sql` trên DB local, rồi nhập `danh-sach-ma.csv` qua dialog | 51 `attach` (hoặc `new` nếu chưa chạy SQL); lô "Lô 01 — Nàng Tấm" có 51 mã |
| Đăng nhập `dev@vitale.vn`, mở `http://localhost:3000/scan#t=VID-69J9A-YVBEQ-PYDZM-R82ZW-RBH4J-8RCE1X` | Mở khoá Nàng Tấm (mã KIỂM THỬ) |
| `git status` | `Claude outputs/` không bị add |

## 7. Commit
`feat(admin-qr): V3-01 nhập mã QR đã in theo lô (xem trước + xác nhận)`

## 8. Việc chủ dự án (sau khi deploy backend + frontend)
1. Neon: tạo **branch backup** của DB production (miễn phí) trước khi nhập.
2. `vitale.com.vn/admin` → đăng nhập Manager → Mã QR → **Nhập mã đã in** → búp bê Nàng Tấm → file `danh-sach-ma.csv` → kiểm bảng xem trước = **51 mới** → tên lô `Lô 01 — Nàng Tấm` → Xác nhận.
3. Thử thật: dùng tài khoản phụ quét ảnh `noi-bo/KIEM-THU-8RCE1X.png` bằng camera điện thoại → phải mở model Nàng Tấm. Sau đó thu hồi mã KIỂM THỬ này (lý do "mã kiểm thử nội bộ").
