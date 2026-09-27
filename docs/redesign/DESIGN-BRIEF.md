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

> **CẬP NHẬT 2026-09-27 (quyết định D8 — thay D7):** chủ dự án muốn bỏ màu nâu sẫm, đổi sang **hồng nhạt / vàng nhạt
> "cho đúng búp bê"** — bảng màu lấy từ nhân vật búp bê Quan họ: áo hồng cánh sen, nón quai thao vàng, thắt lưng xanh ngọc.
> Header nền TRẮNG, gọn (64–72px) như bản cũ. Tên token cũ → mới: `vang-dat-dam` → `hong-sen`, `vang-dat` → `vang-non`,
> `nau-canh-gian` → `chu-phu`, `nau-dat` (footer) → `hong-nhat`. Tiêu đề dùng `muc`, chữ nghiêng nhấn dùng `hong-sen`.
> `cham`, `vang-nghe`, `xanh-la` CHỈ là màu sợi trong thổ cẩm dân tộc.

| Token | Hex | Vai trò |
|---|---|---|
| `giay-do` | `#F5F3EF` (= nền body hiện tại) | Nền chính — GIỮ NGUYÊN như site đang dùng |
| `giay-do-dam` | `#F3EADF` | Nền khối phụ, thẻ, tag |
| `hong-nhat` | `#FCE8EF` | Footer, dải nhấn, nền khối mềm |
| `hong-phan` | `#F4C4D6` | Viền thẻ, nền hover, trang trí |
| `hong-sen` | `#B83A72` | **Màu thương hiệu** (áo búp bê): nền nút chính (chữ trắng 5.4:1), link, menu đang chọn, nút viền, focus, chữ nghiêng nhấn |
| `vang-nhat` | `#FFF3D1` | Nền khối mềm, nút phụ `soft` |
| `vang-non` | `#EFC75E` | Vàng nón: viền nút phụ, gạch chân menu khi rê chuột, dải thổ cẩm. Không dùng làm màu chữ trên nền sáng |
| `xanh-ngoc` | `#2A9D8F` | Thắt lưng — chỉ trang trí (chấm, icon) |
| `muc` | `#2B2723` | Chữ nội dung, tiêu đề, logo |
| `chu-phu` | `#6B5A58` | Chữ phụ, giá, nhãn (6.5:1 trên trắng) |
| `do-son` | `#9E2B25` | CHỈ cho con dấu / tem hộ chiếu và trạng thái lỗi |
| `do-son-sang` | `#E48A73` | Con dấu trên nền tối |
| `sen` | `#D6B4AB` | Hồng sen trầm — trang trí, không dùng cho chữ |
| `cham` · `vang-nghe` · `xanh-la` | `#1F3552` · `#C68B2C` · `#3F6B45` | CHỈ là màu sợi trong `BrocadeBand` |

Tương phản: `hong-sen` trên trắng 5.4:1, trên `giay-do` 4.9:1, trên `hong-nhat` 4.6:1; chữ `muc` trên `vang-non` 9.2:1, trên `hong-nhat` 12.6:1; `chu-phu` trên trắng 6.5:1.
Tỷ lệ dùng: ~70% giấy/trắng, ~20% hồng nhạt/vàng nhạt, ~10% hồng cánh sen/vàng nón. Chỉ có giao diện sáng (light), `theme-color` = `#B83A72`.

**Cấm:** thêm gradient trang trí mới, bóng đổ xám mờ giống nhau trên mọi thẻ, màu chữ đen `#000`/`#111`.

## 4. Chữ (mềm mại, uyển chuyển — không dùng font nét sắc)
- Tiêu đề: **Fraunces** với trục `SOFT` = 100, `WONK` = 0, weight 600 (serif bo tròn đầu nét, rất dịu).
  Google Fonts: `Fraunces:opsz,wght,SOFT@9..144,400..700,0..100`; CSS `font-variation-settings: 'SOFT' 100, 'WONK' 0`.
  Dự phòng nếu lỗi dấu tiếng Việt: **Lora**.
- Nội dung, nút, form: **Nunito** (sans bo tròn, dễ đọc, hỗ trợ tiếng Việt), 400/600/700.
- Điểm nhấn viết tay: **Dancing Script** 600, CHỈ dùng cho dòng tiếng Việt song ngữ dưới tiêu đề
  (vd: "Every doll wears a story." → dòng dưới "Mỗi búp bê, một câu chuyện."), màu `nau-canh-gian` (nền sáng) hoặc `vang-dat` (nền nâu đất).
  Không dùng cho đoạn văn hay nút.
- Tải bằng `next/font/google`, `subsets: ['latin', 'vietnamese']`, `display: 'swap'`.
- Thang cỡ (mobile → desktop): h1 44→74px, h2 32→50px, h3 22→28px, dòng script 24→40px, body 16→18px. Line-height body 1.65, tiêu đề 1.1.
- Độ dài dòng tối đa ~70 ký tự (`max-width: 65ch` cho đoạn văn).
- Kiểm tra dấu: "Ê Đê, H'Mông, Thổ cẩm, Đông Hồ, Hộ chiếu" phải hiển thị đúng ở cả 3 font.

**Cấm:** chữ IN HOA giãn cách làm nhãn trên mỗi tiêu đề (trừ chữ chạy vòng trong con dấu); tô màu/in nghiêng riêng 1 từ trong tiêu đề;
thêm "→" vào cuối mọi nút; font monospace; font nét sắc, góc cạnh.

## 5. Điểm nhấn duy nhất: Con dấu hộ chiếu
Đây là chi tiết đáng nhớ nhất, mọi thứ khác phải yên tĩnh.
- Mỗi dân tộc có một **con dấu tròn** (SVG inline) màu `do-son`, viền đôi, chữ tên dân tộc chạy vòng,
  hơi xoay ngẫu nhiên −8° đến +8°, texture mực loang nhẹ (filter SVG feTurbulence, opacity thấp).
- Xuất hiện: góc ảnh thẻ sản phẩm, trang chi tiết, trang Hộ chiếu AI (các dấu đã sưu tầm / chưa sưu tầm dạng mờ).
- Hover/khi sưu tầm: dấu "đóng" xuống (scale 1.15 → 1, 200ms). Đây là chuyển động đặc biệt duy nhất của site.

## 6. Họa tiết văn hoá Việt (bắt buộc — đây là thứ làm site "ra chất Việt")
- **Dải thổ cẩm dệt** (`BrocadeBand`): SVG `<pattern>` vẽ theo lưới ô vuông như sợi dệt, hình thoi bậc thang lồng nhau
  (khoảng cách Manhattan tới tâm ô: vòng 0,3 = màu 1; vòng 1,4 = màu 2; vòng 2,5 = nền; chấm ở vòng 7), viền trên/dưới 2 hàng ô.
  Kích thước ô 1.6–3px. Có bảng màu theo dân tộc:
  - brand: nền nâu đất, vàng đất + đỏ son
  - H'Mông: nền chàm, trắng giấy + đỏ, viền xanh lá `#3F6B45`
  - Thái: nền đen `muc`, vàng + xanh lá, viền đỏ
  - Ê Đê: nền đen, vàng + đỏ
  - Kinh: nền nâu, trắng giấy + đen
  Dùng ở: mép trên cùng trang, trên/dưới section nền nâu đất, đáy ảnh mỗi thẻ dân tộc/sản phẩm (theo màu dân tộc đó), đầu footer.
  Không gắn tên dân tộc cho bảng màu nếu chưa được xác nhận là đúng — đây là cách điệu, ghi chú rõ trong code.
- **Mặt trống đồng Đông Sơn** (`DongSonDrum`): SVG ngôi sao 14 cánh ở tâm, các vòng tròn đồng tâm, vòng chấm, vòng vạch,
  vòng tròn tiếp tuyến có chấm giữa, vòng ngoài 10 chim Lạc cách điệu. Chỉ dùng làm hình mờ (opacity 0.07–0.16) phía sau
  ảnh hero, trong section nền nâu đất và footer. Tối đa 1 cái mỗi màn hình.
- **Con dấu**: tâm con dấu là ngôi sao trống đồng thu nhỏ (thay cho chữ).
- **Song ngữ**: mỗi tiêu đề section tiếng Anh có một dòng tiếng Việt viết tay (Dancing Script) bên dưới — khách nước ngoài
  thấy chữ Việt thật, có dấu, là một phần trải nghiệm văn hoá.
- Nền/texture trang: giữ nguyên như hiện tại (xem mục 3).
- Ảnh: mép giấy xé (clip-path) cho ảnh hero; thẻ có viền 1px `vang-dat` 30%, không đổ bóng.
- Bo góc theo cấp: nút 999px, thẻ 6px, ảnh 4px.
- Section "How your doll talks" dùng nền `nau-dat` đặc, chữ `giay-do`, dòng script `vang-dat`, con dấu màu `do-son-sang`.
- Tham khảo trực quan: canvas demo https://claude.ai/artifact/V27YjfoLdcGAQEGavKZ3mt

## 7. Bố cục
- Mobile-first (khách lướt điện thoại). Kiểm tra ở 375px, 768px, 1280px.
- Căn trái cho nội dung; chỉ căn giữa khối hero trên mobile.
- Container tối đa 1200px, lề 20px mobile / 40px desktop, khoảng cách section 64px mobile / 112px desktop.
- Số thứ tự 1-2-3 chỉ dùng cho nội dung thật sự là quy trình (ví dụ "cách hoạt động").

## 8. Chuyển động
> **CẬP NHẬT 2026-09-27 (D8):** chủ dự án muốn animation đẹp, mượt — thay quy tắc "không fade-in" cũ.
- Một đường cong chung `--ease-out-soft` (cubic-bezier(0.22, 1, 0.36, 1)), thời lượng 250–900ms; CSS ở cuối `globals.css`.
- Hero: tiêu đề/đoạn/nút hiện lần lượt (`.rise-in`), ảnh búp bê trôi nhẹ (`.float-soft`).
- Section, thẻ, cột footer hiện dần khi cuộn tới: thêm `data-reveal` (+ `--reveal-delay` để so le); `RevealObserver` lo phần JS. Không có JS → nội dung vẫn hiện.
- Đổi màn hình `?screen=`: `.screen-enter`. Header thu nhỏ + đổ bóng hồng khi cuộn; gạch chân menu chạy từ giữa ra (`.nav-link`).
- Nút `.btn-motion` (nhấc 2px, mũi tên nhích), thẻ `.card-lift` + ảnh `.card-img` phóng chậm 1.05. Menu mobile mờ dần, mục trượt vào (`.overlay-in`, `.item-in`).
- Tôn trọng `prefers-reduced-motion`: mọi chuyển động tắt, `data-reveal` không ẩn gì.
- Màn hình loading "Đang thức tỉnh di sản..." hiện tại: bỏ hoặc giới hạn ≤ 600ms (khách dùng 4G).

## 9. Giọng văn
- Tiếng Anh là mặc định (khách nước ngoài), tiếng Việt là bản thứ hai qua nút VI/EN có sẵn.
- Câu ngắn, rõ, ấm áp, nói điều cụ thể. Không sáo rỗng ("Awakened by algorithms", "seamlessly", "bespoke").
- Tên dân tộc, địa danh giữ nguyên dấu tiếng Việt kể cả trong bản tiếng Anh: H'Mông, Ê Đê, Sa Pa.
- Giá: dùng `Intl.NumberFormat` theo locale, luôn đơn vị VND. EN: `850,000 ₫` · VI: `850.000 ₫`. Không dùng "850k".
- Không bịa thông tin: số dân tộc đang có, địa chỉ cửa hàng, nghệ nhân, chứng nhận hữu cơ → `[CẦN XÁC NHẬN]`.

## 10. Chất lượng tối thiểu
Focus bàn phím nhìn thấy được (outline 2px `vang-dat-dam`, offset 2px), alt text mô tả thật cho mọi ảnh,
vùng bấm ≥ 44px, không cuộn ngang ở 375px, Lighthouse Accessibility ≥ 90.
