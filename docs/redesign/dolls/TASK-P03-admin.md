# TASK-P03 — Admin: nhập chi tiết búp bê + quản lý bộ ảnh

## Mục tiêu
Chủ dự án tự nhập giá, kích thước, câu chuyện, phụ kiện, ảnh… cho từng búp bê. Admin giữ tiếng Việt.

## File được sửa / tạo
- `backend/WebApi/Controllers/AdminController.cs` (thêm trường vào request tạo/sửa + 3 endpoint ảnh)
- DTO request admin tương ứng (theo P00 mục 10)
- `frontend/src/app/admin/products/page.tsx`
- `frontend/src/app/admin/products/ProductImagesManager.tsx` (mới)
- Test backend cho endpoint ảnh.

## Backend
1. Request tạo/sửa sản phẩm: thêm các trường của DOLLS-BRIEF mục 9 (tuỳ chọn). Gọi `Product.UpdateDetails`.
   Slug trùng → 409 `{ message: "Slug đã tồn tại" }`.
2. `POST admin/products/{id}/images` body `{ url, altEn, altVi, captionEn?, captionVi? }` → 201 + ảnh.
   `url` phải là URL do endpoint upload hiện có trả về, hoặc đường dẫn bắt đầu bằng `/images/`.
3. `DELETE admin/products/{id}/images/{imageId}` → 204.
4. `PUT admin/products/{id}/images/order` body `{ orderedIds: [...] }` → 204.
5. `GET admin/products` và `GET admin/products/{id}` trả thêm trường mới + `images`.
Mọi endpoint giữ nguyên attribute phân quyền admin hiện có của controller.

## Frontend admin
6. Form sản phẩm, khi `productType === 'Doll'` hiện thêm nhóm "Trang chi tiết búp bê":
   - Slug (tự gợi ý từ tên: bỏ dấu, chữ thường, nối gạch; cho sửa), Tên tiếng Việt, Chữ trên con dấu (≤24),
   - Phụ đề EN / VI, Mô tả ngắn VI (mô tả EN = ô "Mô tả" hiện có — đổi nhãn thành "Mô tả ngắn (EN)"),
   - Câu chuyện EN / VI (textarea), Chất liệu VI (ô "Chất liệu" cũ đổi nhãn "Chất liệu (EN)"),
   - Chiều cao (cm), Cân nặng (g), Bảo quản EN / VI,
   - Trang phục: danh sách dòng {Tên, Ghi chú EN, Ghi chú VI} thêm/xoá — lưu thành `outfitEn` (note EN) và `outfitVi` (note VI),
   - Phụ kiện trong hộp: danh sách dòng {EN, VI} thêm/xoá.
   - Ô "Giá": gợi ý "Để trống = hiện 'Liên hệ để biết giá'".
7. `ProductImagesManager` (chỉ hiện khi đang sửa sản phẩm đã có id): lưới ảnh nhỏ, mỗi ảnh có alt EN/VI, chú thích EN/VI,
   nút ↑ ↓ đổi thứ tự, nút xoá (xác nhận bằng modal trong trang, KHÔNG dùng `window.confirm`), nút "Thêm ảnh"
   dùng `FileDropzone` + endpoint upload hiện có rồi gọi POST images. Ảnh đầu tiên có nhãn "Ảnh bìa".
   Alt EN/VI bắt buộc trước khi lưu.

## Kiểm chứng
- `dotnet test` PASS; `npm run lint && npm run build` PASS.
- Tay: đăng nhập admin → sửa Nàng Tấm → nhập giá thử 1 → lưu → `GET /api/v1/collections/nang-tam` thấy giá → xoá giá lại.
  Đổi thứ tự ảnh 2↔3 → API trả đúng thứ tự mới → trả lại như cũ.

## Commit
`feat(admin): P03 nhập chi tiết búp bê và quản lý bộ ảnh`

## Dừng lại
Báo cáo, chờ xác nhận.
