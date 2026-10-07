# TASK-V3-02 — Sửa trang Mã QR admin cho gọn, đúng, dễ dùng

| Mục | Giá trị |
|---|---|
| Giai đoạn | 0 |
| Phụ thuộc | V3-01 |
| Effort | M |
| Xử lý | E8, FINDINGS V3-003, V3-004, V3-008 |
| Skill | `react-patterns`, `frontend-a11y`, `api-design` |

## 1. Mục tiêu (kiểm được)
1. Tab **"Lô mã"** không còn báo "Không kết nối được máy chủ" — tìm và sửa **nguyên nhân gốc**.
2. **Xuất ZIP** chạy trên production.
3. Trạng thái hiển thị tiếng Việt ở mọi nơi; cột **Chủ** hiện email đầy đủ người kích hoạt.
4. Một nơi quản lý: tab "Mã QR" trong chi tiết búp bê chỉ còn tóm tắt + nút mở trang Mã QR đã lọc.
5. Tiêu đề trang cỡ thường như các trang admin khác, bỏ nhãn `D15`, chip lọc hiện **tên búp bê**.

## 2. Hiện trạng (từ ảnh chụp production 07/10 + code)
- `app/admin/qr/page.tsx:96` in `D15` cạnh tiêu đề serif rất lớn; `:99` chip `Lọc: {tên ?? productFilter.slice(0, 8)}` ⇒ hiện "44444444" vì danh sách `products` không chứa búp bê.
- `components/admin/qr/TokenTable.tsx` in thẳng `status` (`claimed`); cột "Chủ" đọc `ownerEmailMasked` ⇒ API danh sách trả `null` (trong khi tab QR của chi tiết búp bê lại có email ⇒ hai nơi dùng hai truy vấn khác nhau).
- `lib/adminQr.ts` `exportZip` dùng `fetch('/api/v1/admin/qr/export')` tương đối ⇒ production gọi nhầm vào Pages.
- `lib/adminApi.ts:57` biến MỌI lỗi không phải `AdminApiError` thành "Không kết nối được máy chủ." ⇒ lỗi JS trong tab Lô mã bị che.
- Chi tiết búp bê (`app/admin/dolls/detail`, `components/admin/dolls/DollTokensTab*`) có form tạo lô + bảng mã + thu hồi riêng ⇒ trùng trang Mã QR.

## 3. Phạm vi file
Frontend: `src/lib/adminApi.ts`, `src/lib/adminQr.ts`, `src/app/admin/qr/page.tsx`, `src/components/admin/qr/BatchTable.tsx`, `TokenTable.tsx`, `TokenDrawer.tsx`, TẠO `src/components/admin/qr/qrStatus.ts`, `src/components/admin/dolls/DollTokensTab.tsx` (+ test liên quan trong `__tests__`).
Backend: `Infrastructure/Services/QrTokenAdminService.cs` (hoặc file thực thi `ListTokensAsync`/`ListBatchesAsync`), DTO danh sách mã, `WebApi.IntegrationTests` test QR.

## 4. Các bước
### Bước 0 — báo cáo (DỪNG chờ duyệt)
1. Chạy local, đăng nhập Manager, mở tab "Lô mã": ghi lỗi thật trong Console + Network. Đồng thời gọi `GET /api/v1/admin/qr/batches` bằng `curl` có cookie phiên ⇒ ghi status + body.
2. Ghi nguyên nhân gốc (API lỗi? JSON khác kiểu frontend chờ? lỗi render?) + cách sửa vào báo cáo.

### Bước 1 — sửa
1. `adminErrorText`: `TypeError` có message chứa `fetch` ⇒ "Không kết nối được máy chủ."; lỗi khác ⇒ "Có lỗi hiển thị, mã tra cứu …" + gửi `clientLog` (đã có, V02) kèm stack.
2. Sửa nguyên nhân gốc tab Lô mã (theo bước 0).
3. `exportZip` dùng `API_BASE_URL` (`lib/apiBase.ts`) + `credentials: 'include'` + header `X-ViTale-Staff: 1`.
4. `qrStatus.ts`: map duy nhất `Available→"Còn trống"`, `Claimed→"Đã kích hoạt"`, `Revoked→"Thu hồi"`, `Expired→"Hết hạn"` + màu badge; mọi chỗ trong `components/admin/qr` và `DollTokensTab` dùng map này.
5. Backend danh sách mã: join tài khoản chủ ⇒ trả `ownerEmail` (đầy đủ) + giữ `ownerEmailMasked`. Bảng hiện `ownerEmail`, có nút copy.
6. Tiêu đề trang: dùng đúng kiểu tiêu đề các trang admin khác (vd `/admin/requests`); xoá `D15`; chip lọc lấy tên từ `GET /admin/dolls` (không phải `products`); không tìm thấy ⇒ "Búp bê đã chọn".
7. Bảng mã: thêm cột ảnh QR nhỏ (dùng `qrcode.react` đã có, bấm phóng to trong drawer), mã rút gọn `VID-HRJHW…0CBQB2` + nút copy mã đầy đủ + copy link quét, cột "Kích hoạt lúc".
8. Thẻ đếm nhanh phía trên (Tổng · Còn trống · Đã kích hoạt · Thu hồi · Hết hạn), bấm = lọc. Lô: thanh tiến độ "đã kích hoạt / tổng".
9. `DollTokensTab`: bỏ form tạo + bảng; còn 4 số đếm + nút **"Quản lý mã của búp bê này"** (`/admin/qr?productId=…`) + **"Tạo lô mới"** (mở `CreateBatchDialog` đã có).
10. Xuất CSV có cột email ⇒ ghi audit `qr.export_with_email`.

## 5. Test
- `qrStatus` map đủ 4 trạng thái, không còn chuỗi `claimed|available|revoked|expired` thô trong JSX admin.
- Integration: danh sách mã của token đã claim có `ownerEmail` đúng.
- `adminErrorText(new TypeError('Failed to fetch'))` ⇒ câu mất kết nối; `adminErrorText(new TypeError("Cannot read properties of undefined"))` ⇒ câu khác.

## 6. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| build + test backend/frontend | PASS |
| `grep -rnE "'(claimed|available|revoked|expired)'" frontend/src/components/admin --include=*.tsx` | chỉ còn trong `qrStatus.ts` |
| Mở `/admin/qr`, tab Lô mã | thấy "Lô 01 — Nàng Tấm" (sau V3-01) + tiến độ |
| Chọn 2 mã ⇒ Xuất ZIP | tải được file zip |
| Chi tiết búp bê ⇒ tab Mã QR | chỉ còn tóm tắt + 2 nút |

## 7. Commit
`fix(admin-qr): V3-02 sửa tab lô, xuất ZIP, trạng thái tiếng Việt, email chủ, gộp nơi quản lý`
