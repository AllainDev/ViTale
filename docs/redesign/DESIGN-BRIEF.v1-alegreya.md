# ViTale — Design Brief (nguồn sự thật về thiết kế)

## 1. Dự án là gì
ViTale bán búp bê len thủ công mặc trang phục truyền thống các dân tộc Việt Nam.
Mỗi búp bê có thẻ quét mở "Hộ chiếu AI" kể câu chuyện văn hoá, kèm trợ lý 3D.
**Khách hàng chính: khách du lịch nước ngoài đang ở Việt Nam (chủ yếu Hà Nội)**, lướt bằng điện thoại,
tìm một món quà mang về có ý nghĩa, nhỏ gọn, mua nhanh.

**Công việc số 1 của website:** giúp khách nước ngoài hiểu trong 5 giây rằng
"đây là búp bê thủ công, mỗi con đại diện một dân tộc Việt, và nó kể chuyện cho tôi" → rồi chọn mua.

## 2. Cảm giác: Làng nghề ấm áp
Giấy dó có thớ sợi, vải nhuộm chàm, gỗ, đất nung, tranh khắc gỗ Đông Hồ, tem hộ chiếu.
Mộc, thật, có dấu tay người làm. KHÔNG phải: bóng bẩy công nghệ, gradient, neon, glassmorphism,
"luxury" vàng ánh kim, hay kiểu landing page SaaS.

**Nhân vật chính là búp bê và con người/dân tộc đằng sau nó.** AI, 3D là công cụ phụ trợ, nói nhỏ lại.

## 3. Màu sắc (dùng đúng tên token)

> **QUY TẮC CỨNG: GIỮ NGUYÊN BACKGROUND HIỆN TẠI.** Màu nền, ảnh nền, texture, gradient nền đang có của site
> (xem `R00-REPORT.md` mục 11) được giữ y nguyên, không đổi hex, không thêm/bớt lớp texture.
> Token `giay-do` = ĐÚNG màu nền hiện tại (lấy hex từ code, không dùng `#EFE6D2` bên dưới nếu khác).
> Chỉ thiết kế lại phần UI nằm trên nền: chữ, nút, thẻ, header, footer, form, họa tiết, bố cục.

| Token | Hex | Vai trò |
|---|---|---|
| `giay-do` | = màu nền hiện tại | Nền chính — GIỮ NGUYÊN như site đang dùng |
| `giay-do-dam` | `#E2D5BA` (hoặc tối hơn nền hiện tại ~6–8%) | Nền khối phụ, thẻ |
| `cham` | `#1F3552` | **Màu thương hiệu chủ đạo**: nút chính, link, tiêu đề lớn, header |
| `cham-nhat` | `#5F7898` | Viền, đường kẻ, icon phụ (không dùng cho chữ nhỏ) |
| `muc` | `#231E1A` | Chữ nội dung |
| `nau-canh-gian` | `#6A3B22` | Chữ phụ, giá, nhãn |
| `do-son` | `#9E2B25` | CHỈ dùng cho con dấu / tem hộ chiếu và trạng thái lỗi |
| `vang-nghe` | `#C68B2C` | Điểm nhấn rất nhỏ (sao đánh giá, chấm trang trí). Không dùng làm màu chữ trên nền giấy |

Tương phản (tính với nền `#EFE6D2`): `cham` ≈ 10:1, `nau-canh-gian` ≈ 7.5:1, `do-son` ≈ 6:1. **Vì giữ nền cũ, phải tính lại tương phản các màu chữ trên đúng nền hiện tại**: chữ thường ≥ 4.5:1, chữ lớn ≥ 3:1. Màu nào không đạt → làm đậm/nhạt màu CHỮ đó, không đụng nền, và ghi lại trong báo cáo.
Tỷ lệ dùng: ~70% giấy, ~20% chàm, ~10% nâu/đỏ/vàng. Chỉ có giao diện sáng (light), `theme-color` = `#1F3552`.

**Cấm:** thêm gradient trang trí mới, bóng đổ xám mờ giống nhau trên mọi thẻ, màu chữ đen `#000`/`#111`.

## 4. Chữ
- Tiêu đề: **Alegreya** (serif có nét bút, cảm giác thủ công). Nếu Google Fonts không có subset `vietnamese` → dùng **Lora**.
- Nội dung, nút, form: **Be Vietnam Pro** (thiết kế bởi người Việt, dấu tiếng Việt rất chuẩn).
- Tải bằng `next/font/google`, `subsets: ['latin', 'vietnamese']`, `display: 'swap'`.
- Thang cỡ (mobile → desktop): h1 36→60px, h2 28→40px, h3 20→24px, body 16→17px, nhỏ 14px. Line-height body 1.6, tiêu đề 1.15.
- Độ dài dòng tối đa ~70 ký tự (`max-width: 65ch` cho đoạn văn).
- Kiểm tra dấu: "Ê Đê, H'Mông, Thổ cẩm, Đông Hồ, Hộ chiếu" phải hiển thị đúng, không vỡ dấu.

**Cấm:** chữ IN HOA giãn cách làm nhãn trên mỗi tiêu đề; tô màu/in nghiêng riêng 1 từ trong tiêu đề;
thêm "→" vào cuối mọi nút; font monospace cho nhãn.

## 5. Điểm nhấn duy nhất: Con dấu hộ chiếu
Đây là chi tiết đáng nhớ nhất, mọi thứ khác phải yên tĩnh.
- Mỗi dân tộc có một **con dấu tròn** (SVG inline) màu `do-son`, viền đôi, chữ tên dân tộc chạy vòng,
  hơi xoay ngẫu nhiên −8° đến +8°, texture mực loang nhẹ (filter SVG feTurbulence, opacity thấp).
- Xuất hiện: góc ảnh thẻ sản phẩm, trang chi tiết, trang Hộ chiếu AI (các dấu đã sưu tầm / chưa sưu tầm dạng mờ).
- Hover/khi sưu tầm: dấu "đóng" xuống (scale 1.15 → 1, 200ms). Đây là chuyển động đặc biệt duy nhất của site.

## 6. Họa tiết & chất liệu
- Nền/texture: giữ nguyên như hiện tại (xem mục 3). Không thêm lớp texture giấy mới lên nền.
- Đường phân cách: dải họa tiết hình học thổ cẩm (hình thoi/răng cưa) vẽ bằng SVG, màu `cham-nhat`, cao 8–12px.
  Dùng tối đa 1 lần mỗi màn hình. Không gắn tên dân tộc cho họa tiết chung chung (tránh sai văn hoá).
- Ảnh: bo góc nhỏ 4px hoặc mép giấy xé (mask) cho ảnh hero. Thẻ sản phẩm có viền 1px `cham-nhat` 30%, không đổ bóng.
- Bo góc theo cấp: nút 999px (viên thuốc), thẻ 6px, ảnh 4px. Không bo đồng loạt một giá trị.

## 7. Bố cục
- Mobile-first (khách lướt điện thoại). Kiểm tra ở 375px, 768px, 1280px.
- Căn trái cho nội dung; chỉ căn giữa khối hero trên mobile.
- Container tối đa 1200px, lề 20px mobile / 40px desktop, khoảng cách section 64px mobile / 112px desktop.
- Số thứ tự 1-2-3 chỉ dùng cho nội dung thật sự là quy trình (ví dụ "cách hoạt động").

## 8. Chuyển động
- Một khoảnh khắc duy nhất khi tải trang chủ: ảnh búp bê hero hiện ra + con dấu đóng xuống.
- Không fade-in cho từng section, không hover phóng to mọi thẻ.
- Tôn trọng `prefers-reduced-motion`.
- Màn hình loading "Đang thức tỉnh di sản..." hiện tại: bỏ hoặc giới hạn ≤ 600ms (khách dùng 4G).

## 9. Giọng văn
- Tiếng Anh là mặc định (khách nước ngoài), tiếng Việt là bản thứ hai qua nút VI/EN có sẵn.
- Câu ngắn, rõ, ấm áp, nói điều cụ thể. Không sáo rỗng ("Awakened by algorithms", "seamlessly", "bespoke").
- Tên dân tộc, địa danh giữ nguyên dấu tiếng Việt kể cả trong bản tiếng Anh: H'Mông, Ê Đê, Sa Pa.
- Giá: dùng `Intl.NumberFormat` theo locale, luôn đơn vị VND. EN: `850,000 ₫` · VI: `850.000 ₫`. Không dùng "850k".
- Không bịa thông tin: số dân tộc đang có, địa chỉ cửa hàng, nghệ nhân, chứng nhận hữu cơ → `[CẦN XÁC NHẬN]`.

## 10. Chất lượng tối thiểu
Focus bàn phím nhìn thấy được (outline 2px `cham`, offset 2px), alt text mô tả thật cho mọi ảnh,
vùng bấm ≥ 44px, không cuộn ngang ở 375px, Lighthouse Accessibility ≥ 90.
