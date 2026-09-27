# D9 — Trang chủ "Việt Nam: hành trình qua thời gian, phong cảnh và văn hoá"

Ngày: 2026-09-27. Thay màn Home cũ trong `Canvas.tsx` (các màn khác không đổi).

## Quyết định của chủ dự án
- Thay trang chủ, giữ header ViTale (Home · Dolls · AI Passport · 3D Guide · Contact).
- Nền: chỉ sân khấu hành trình (01–08) có nền giấy vàng; từ phần 09 (bản đồ) trở xuống giữ **nền cũ của site** (AppBackground) như trang Búp bê.
- Màu: landing dùng **vàng giấy** làm chủ đạo (`giay-vang #F7EBCB`, `kem`, `vang-lua`, `nau-go`, `dat-nung`, `ngoc`, `nuoc`); **hồng cánh sen** (`hong-sen`) giữ cho nút/CTA để khớp phần còn lại của site.
- Phần cuộn hành trình vẽ bằng SVG tự làm (morph được). Thẻ điểm đến dùng **ảnh Unsplash** (người dùng hỏi "dùng ảnh trên mạng được không" → được), kèm tranh SVG nhỏ chồng góc.

## Cấu trúc (src/components/journey/)
| File | Vai trò |
|---|---|
| `journeyScenes.ts` | Hình học 8 cảnh. Mỗi lớp (núi xa, núi giữa, đất gần, dải nước) là 1 path cùng cấu trúc lệnh ở mọi cảnh → GSAP nội suy thẳng chuỗi `d`. |
| `JourneyProps.tsx` | Vật thể từng cảnh: thuyền nan Tràng An, thuyền buồm nâu Hạ Long, tháp Phước Duyên (chùa Thiên Mụ, 7 tầng), nhà phố vàng mái ngói âm dương Hội An, đèn lồng lụa, hoa đăng, thuyền thúng + ghe có mắt miền Trung, dừa nước, ghe chợ nổi có cây bẹo. |
| `Landscape.tsx` | Sân khấu SVG 1600×900, vẽ tĩnh một cảnh bất kỳ (dùng cho sân khấu động, thẻ, bản giảm chuyển động). |
| `JourneyStage.tsx` | Hero + sân khấu ghim (ScrollTrigger pin + scrub): biến hình núi → đá vôi → đảo → biển → sông, đổi màu trời/mặt trời, vật thể lên/xuống, thuyền trôi, đèn lồng Hội An thắp lần lượt, chú thích cảnh mở bằng mặt nạ clip-path, thanh chỉ báo hành trình. |
| `VietnamInkMap.tsx` | (phần 09) Bản đồ nét mực tự vẽ khi cuộn tới; núi (Bắc), sóng (Trung), sông (Nam); 10 điểm đến; Hoàng Sa, Trường Sa (Việt Nam). Viền lấy từ `public/data/vietnam-topo.json` qua `scripts/gen-vn-map.mjs` → `vnMapData.ts`. |
| `JourneySections.tsx` | Thẻ điểm đến kiểu tạp chí (lưới 12 cột so le), phần Câu chuyện (nối sang Búp bê / Hộ chiếu / Hướng dẫn viên 3D), lời mời cuối. |
| `motion.ts` | Đăng ký GSAP + tiện ích: `revealText`, `revealImage`, `parallaxLayer`, `floatElement`, `swayElement`, `driftElement`, `fadeSection`, `magneticButton`. (`morphLandscape` nằm trong JourneyStage.) |
| `ui.tsx` | `MagneticButton`, `usePrefersReducedMotion`, `MorphIcon` (morphicons + dữ liệu `lucide`). |

Thư viện thêm: `gsap`, `@gsap/react`, `morphicons`, `lucide` (dữ liệu icon cho morphicons). Không dùng Three.js/ThreeUI cho trang chủ — brief ưu tiên SVG/CSS nhẹ; Three.js vẫn chỉ dùng cho Mai.

## Chuyển động
- **Một lần lăn = một cảnh** (yêu cầu 2026-09-27): trong sân khấu (cảnh 01 → 08), mỗi nấc lăn chuột / một lần vuốt / phím ↓ tự chạy trọn sang cảnh kế rồi dừng — nhanh lúc đầu, chậm dần khi hoàn thiện cảnh (power3.out, 3,4s desktop, 2,8s điện thoại; morph tuyến tính để nhịp do cuộn quyết định). Cuộn tự nhiên bị chặn trong lúc đó (GSAP Observer + ScrollToPlugin); quán tính touchpad bị nuốt 0,5s sau mỗi cảnh. Ở cảnh cuối, lần lăn tiếp theo trượt xuống bản đồ (phần 09) và từ đó trở xuống cuộn bình thường. Cuộn ngược từ bản đồ lên thì quay lại chế độ từng cảnh.
- Mở trang: giấy hiện → mặt trời → núi hiện qua mặt nạ → ruộng trượt vào → chim → "VIỆT NAM" từng dòng → CTA.
- Nền (chỉ khi sân khấu trong màn hình): đèn lồng/thuyền lơ lửng, lá dừa & bông lúa đung đưa (desktop), sương trôi (desktop).
- Điện thoại: đoạn cuộn ngắn hơn (7 màn hình thay vì 9), lướt đất gần nhẹ hơn, tắt sương trôi/đung đưa, không có nút từ tính, thanh tiến trình thay cho chỉ báo bên phải.
- `prefers-reduced-motion`: không ghim, không morph — 8 cảnh tĩnh xếp dọc, giữ đủ nội dung.

## Ảnh (giấy phép Unsplash — dùng miễn phí kể cả thương mại; vẫn ghi tên tác giả trên thẻ)
| Thẻ | Ảnh | Tác giả |
|---|---|---|
| Ninh Bình (Tràng An) | unsplash.com/photos/Mt1iIhkBk1I | Just Filip |
| Vịnh Hạ Long | unsplash.com/photos/TvB_S0cB2ik | Fuu J |
| Huế (Ngọ Môn) | unsplash.com/photos/lzjlYsMGYXg | Nguyen Minh |
| Hội An (đèn lồng) | unsplash.com/photos/oBVH5LSpWXE | Rebecca N. |
| Miền Tây (Mỹ Tho) | unsplash.com/photos/pOQ1tCiw3Tk | Hieu Do Quang |

## Việc còn mở
- Nội dung thẻ/câu chuyện hiện nói về búp bê chung chung; khi có danh sách búp bê theo vùng có thể nối mỗi thẻ điểm đến sang búp bê của vùng đó.
- Nội dung cũ `home.*` trong locales không còn dùng ở trang chủ — dọn ở R07.
- Turbopack dev đôi khi giữ cache cũ (CSS không cập nhật, trang báo 404): dừng dev server, xoá `frontend/.next`, chạy lại.
