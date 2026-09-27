# TASK-R01 — Design tokens, font, nền giấy dó

## Đọc trước
`DESIGN-BRIEF.md` mục 3, 4, 6, 10 và `R00-REPORT.md`.

## Được sửa
File config Tailwind / global CSS / root layout (nơi khai báo font và `<html>`), metadata theme-color.

## Không được sửa
Nội dung các trang, component nghiệp vụ, API, auth.

## Các bước
0. **KHÔNG thay đổi background hiện tại** (màu, ảnh, texture, gradient — xem R00 mục 11). Token `giay-do` phải bằng đúng hex nền cũ.
   Sau task, nền mọi trang phải trông y hệt trước.
1. Khai báo 8 token màu đúng tên và hex trong brief, dưới dạng CSS variables trên `:root`
   (`--color-giay-do`, ...) và map vào Tailwind (`bg-giay-do`, `text-cham`...).
   - Tailwind v4: dùng `@theme`. Tailwind v3: `theme.extend.colors` trỏ tới `var(--color-...)`.
2. Tải font Fraunces (tiêu đề, `axes: ['SOFT','opsz']`) + Nunito (nội dung) + Dancing Script (dòng tiếng Việt viết tay) bằng `next/font/google`,
   subset `latin` + `vietnamese`, gắn CSS variables `--font-display`, `--font-body`, `--font-script`.
   `h1–h3 { font-variation-settings: 'SOFT' 100, 'WONK' 0; }`. Nếu Fraunces lỗi dấu → Lora, ghi chú lại.
3. Style gốc: giữ nguyên nền `body` cũ; chỉ đặt chữ `muc`, font body.
   Tính tương phản các màu chữ trên nền cũ, chỉnh màu CHỮ nếu < 4.5:1.
   `h1–h3` font display, màu `cham`, thang cỡ theo brief (dùng `clamp()`).
4. Focus ring toàn cục: `:focus-visible { outline: 2px solid var(--color-cham); outline-offset: 2px; }`.
5. `prefers-reduced-motion: reduce` → tắt animation/transition.
6. Metadata `themeColor: '#1F3552'`.
7. Tìm màu hard-code cũ (`#fff`, `bg-white`, `text-black`, màu xanh/tím mặc định...) CHỈ trong layout/global —
   thay bằng token (trừ khai báo background — giữ nguyên). Không đi sửa trong từng trang (để các task sau).

## Tiêu chí hoàn thành
- Mọi trang vẫn chạy, không trang nào vỡ layout (chỉ đổi màu nền/font).
- Chữ tiếng Việt có dấu hiển thị đúng ở cả hai font.
- `npm run build` + `npm run lint` sạch (không thêm lỗi mới so với R00).

## Dừng lại
Báo cáo + liệt kê các chỗ còn màu hard-code sẽ xử lý ở R02–R05. Chờ xác nhận.
