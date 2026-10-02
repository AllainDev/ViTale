# TASK-V28 — Admin UI: trang "Mã QR" toàn cục (lô, lọc, chi tiết + lịch sử, thao tác hàng loạt, tải ZIP)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 5 (bổ sung) |
| Phụ thuộc | V27 |
| Effort | H |
| Xử lý | D15 |

## 1. Mục tiêu (kiểm được)
1. Trang `/admin/qr` (Manager): 2 tab **Lô mã** và **Tất cả mã**, phân trang chuẩn D16, lọc đầy đủ, chọn nhiều + thao tác hàng loạt, tải ZIP.
2. Ngăn chi tiết 1 mã: trạng thái, chủ (email che), ghi chú (sửa), hạn dùng (gia hạn), lịch sử sự kiện, nút thu hồi/khôi phục/chuyển chủ/xoá (chỉ hiện khi hợp lệ).
3. Tab "Mã QR" trong không gian búp bê (V09) dùng lại chính các component này (lọc sẵn theo búp bê) — không còn 2 cách quản lý khác nhau.

## 2. Phạm vi file
TẠO: `frontend/src/lib/adminQr.ts`, `frontend/src/app/admin/qr/page.tsx`, `frontend/src/components/admin/qr/BatchTable.tsx`, `TokenTable.tsx`, `TokenDrawer.tsx`, `BulkBar.tsx`, `TransferDialog.tsx`, `CreateBatchDialog.tsx`, `__tests__/BulkBar.test.tsx`
SỬA: `frontend/src/components/admin/dolls/DollTokensTab.tsx` (V09: thay bảng/forms bằng `BatchTable` + `TokenTable` có `productId` cố định), `adminNav.ts` (thêm `{ href: '/admin/qr', label: 'Mã QR', icon: 'QrCode', roles: ['Manager'] }`), `frontend/src/lib/adminApi.ts` (map lỗi mới: `TOKEN_NOT_DELETABLE` "Mã đã xuất/in hoặc đã có chủ — chỉ có thể thu hồi.", `TOKEN_NOT_RESTORABLE` "Chỉ khôi phục được mã chưa từng có chủ.", `TRANSFER_TARGET_NOT_FOUND` "Không có tài khoản đã đăng ký với email này.", `EXPORT_TOO_LARGE` "Tối đa 1000 mã mỗi lần tải.")
DÙNG LẠI: `AdminPagination` — nếu V29 chưa chạy thì tạo tạm theo đặc tả V29 mục 3 ngay trong task này (đúng tên file/props của V29) để V29 chỉ việc dùng.

## 3. Giao diện
**Tab Lô mã** (`BatchTable`): cột Búp bê · Tên lô (sửa tại chỗ) · Ghi chú · Số mã · Còn trống / Đã kích hoạt / Thu hồi · Tạo bởi · Ngày tạo · Xuất gần nhất · Đã in. Hành động mỗi dòng: "Tải ZIP", "Đánh dấu đã in", "Xem mã" (chuyển tab Tất cả mã lọc theo lô), "Thu hồi cả lô" (ConfirmDialog có lý do — bulk revoke). Nút "Tạo lô mới" ⇒ `CreateBatchDialog` (chọn búp bê chỉ trong số `CanMintTokens`, số lượng 1–1000, tên, ghi chú).
**Tab Tất cả mã** (`TokenTable`): bộ lọc (búp bê, lô, trạng thái chip có số, đã in có/không, từ–đến ngày tạo, ô tìm "mã hoặc 6 ký tự cuối", ô "email chủ") đồng bộ URL; bảng có checkbox đầu dòng + "chọn tất cả trang này"; cột QR nhỏ · 6 ký tự cuối (bấm sao chép mã đầy đủ) · Búp bê · Lô · Trạng thái · Đã in · Chủ (che) · Ngày tạo · Hết hạn.
**`BulkBar`** (dính đáy khi chọn ≥ 1): "Đã chọn N mã" · Tải ZIP · Đánh dấu đã in · Thu hồi (lý do) · Xoá (chỉ bật khi mọi mã chọn đủ điều kiện xoá theo dữ liệu đang có; server vẫn kiểm) · Bỏ chọn. Kết quả: toast "Thành công X, bỏ qua Y" + nút xem danh sách bỏ qua (lý do dịch sang tiếng Việt).
**`TokenDrawer`**: QR lớn 220 px + nút tải PNG; mã đầy đủ `font-mono` + sao chép; trạng thái; búp bê; lô; ghi chú (textarea + Lưu); hạn dùng (date, chỉ cho chọn sau hạn hiện tại) + "Gia hạn"; chủ hiện tại (che) + ngày kích hoạt;
nút: Thu hồi / Khôi phục / Chuyển chủ (`TransferDialog`: email + lý do, cảnh báo "Chủ cũ sẽ mất búp bê này") / Xoá vĩnh viễn (chỉ khi `canHardDelete` — tính phía client từ `exportedAt/printedAt/claimedAt`);
dòng thời gian sự kiện (icon theo `kind`, người làm, chi tiết, thời gian).
**Tải ZIP**: `adminFetch('/admin/qr/export', { method:'POST', json, raw:true })` ⇒ `blob` ⇒ tải; trong lúc chờ hiện "Đang tạo file… (N mã)"; > 1000 mã chọn ⇒ chặn ngay phía client.

## 4. Test
`BulkBar.test.tsx`: không chọn ⇒ ẩn; chọn mã đã có chủ ⇒ nút Xoá disabled; kết quả có `skipped` ⇒ hiện số bỏ qua.

## 5. Kiểm chứng
| Thao tác | Mong đợi |
|---|---|
| tsc/lint/test/build | PASS |
| Tạo lô 30 mã ⇒ tab Tất cả mã lọc theo lô, `pageSize 20` ⇒ 2 trang | đúng |
| Chọn 30 ⇒ Tải ZIP ⇒ mở `print-sheet.html` | 3 trang A4 |
| Xoá 1 mã vừa tải | bị chặn với câu `TOKEN_NOT_DELETABLE` |
| Chuyển chủ sang email dev@vitale.vn | dev thấy búp bê trong `/me/dolls` |
| Không gian búp bê (V09) tab Mã QR | dùng cùng bảng, đã lọc theo búp bê |

## 6. Commit
`feat(admin-web): V28 trang quản lý mã QR theo lô, lọc, thao tác hàng loạt, tải ZIP, lịch sử từng mã`
