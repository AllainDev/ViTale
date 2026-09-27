# TASK-R02 — Thành phần dùng chung

## Đọc trước
`DESIGN-BRIEF.md` mục 5, 6, 8, 9. Giữ nguyên props/API cũ của component nếu đang được dùng nơi khác.

## Tạo / chỉnh sửa
1. **Button** — 2 biến thể:
   - `primary`: nền `cham`, chữ `giay-do`, bo 999px, cao ≥ 44px, hover đậm hơn 8%.
   - `secondary`: viền 1.5px `cham`, chữ `cham`, nền trong suốt.
   Không thêm mũi tên "→" mặc định.
2. **HeritageStamp** (con dấu) — SVG inline, props: `label` (tên dân tộc), `size`, `collected` (boolean).
   Tròn, viền đôi, chữ chạy vòng bằng `<textPath>`, tâm là sao 14 cánh trống đồng, màu `do-son`, xoay ngẫu nhiên ổn định theo `label`
   (hash chuỗi → góc −8..8°, KHÔNG dùng Math.random để tránh lỗi hydration). `collected=false` → opacity 0.25, nét đứt.
   Animation "đóng dấu" chỉ khi có prop `animate`.
3. **BrocadeBand** — dải thổ cẩm dệt theo DESIGN-BRIEF mục 6, props `palette` ('brand'|'hmong'|'thai'|'ede'|'kinh'), `cell` (px). `aria-hidden`, id pattern duy nhất (`useId`).
   **DongSonDrum** — mặt trống đồng theo mục 6, props `size`, `color`, `opacity`. **SectionTitle** — h2 + dòng tiếng Việt Dancing Script bên dưới.
4. **ProductCard** — ảnh tỉ lệ 4:5 (`next/image`, bo 4px), con dấu dân tộc ở góc trên phải, tên sản phẩm (font display),
   dòng phụ "Dân tộc · Vùng" nếu dữ liệu có, giá định dạng `Intl.NumberFormat` (hàm `formatVnd(amount, locale)` đặt trong `lib/`),
   viền 1px `cham-nhat`/30%, không bóng đổ, không phóng to khi hover (chỉ gạch chân tên).
5. **Header** — nền `giay-do` đặc (không trong suốt mờ), logo chữ "ViTale" font display màu `cham`,
   menu: Dolls / Collection · AI Passport · 3D Guide · Contact (giữ route cũ), nút VI/EN dạng 2 chữ gọn,
   nút Đăng nhập dạng `secondary`. Mobile: menu hamburger mở tấm phủ toàn màn hình nền `giay-do`.
6. **Footer** — nền `cham`, chữ `giay-do`. Gồm: logo, 1 câu sứ mệnh, link (Về chúng tôi, Chính sách bảo mật, Điều khoản, Liên hệ),
   địa chỉ `[CẦN XÁC NHẬN]`, năm bản quyền tự động `new Date().getFullYear()`. Có BrocadeBand ở mép trên và DongSonDrum mờ ở góc.

## Tiêu chí hoàn thành
- Các component dùng token, không hex hard-code.
- Header/Footer mới hiển thị trên mọi trang; điều hướng, đăng nhập, đổi ngôn ngữ vẫn hoạt động như cũ.
- Không lỗi hydration trong console. Build + lint sạch.

## Dừng lại
Báo cáo, chờ xác nhận.
