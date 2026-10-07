# TASK-V3-12 — Bản đồ "09 — Destinations": bỏ danh sách, map to, giữ vẽ nét, popup Ảnh / GPS / Câu chuyện

| Mục | Giá trị |
|---|---|
| Giai đoạn | 2 |
| Phụ thuộc | V3-10 (có vài điểm đến mẫu từ V3-11 càng tốt) |
| Effort | X — phiên 1: bản đồ + animation + tương tác (build xanh); phiên 2: popup + test + commit |
| Xử lý | E4 |
| Skill | `design-system`, `frontend-a11y`, `react-performance` (+ `frontend-design` nếu có) |

## 1. Mục tiêu (kiểm được)
1. Section "09 — Destinations" trên `/{lang}/discover` **không còn danh sách bên trái**; bản đồ tràn hết chiều ngang, cao `min(100svh, 1100px)` desktop, mobile cao ≈ `125svw`, trang vẫn cuộn bình thường.
2. Animation vẽ nét (khi cuộn tới, 1 lần): viền cả nước 1,6 s → ranh giới 34 tỉnh hiện dần Bắc→Nam (so le 25 ms) → đảo + nhãn → ghim điểm đến nảy lên. Tổng ≤ 3 s; bấm được ngay cả khi đang vẽ. Giảm chuyển động ⇒ hiện ngay.
3. Tỉnh có điểm đến: hover nổi `translateY(-3px)` + bóng mềm + tooltip "Tên tỉnh · N điểm đến"; bấm ⇒ zoom vào tỉnh (450 ms) + tỉnh khác mờ 0.35 + **popup bật lên** (spring: scale .92→1, y 24→0, opacity, ~320 ms). Tỉnh không có điểm đến: không bấm được, không tooltip, không tabindex.
4. Popup 3 tab: **Ảnh** (carousel, vuốt/←→, bấm mở `Lightbox` có sẵn, ghi tác giả/giấy phép) · **Vị trí & GPS** (khoảng cách từ bạn nếu cho phép định vị, "Chỉ đường" → `https://www.google.com/maps/dir/?api=1&destination=lat,lng`, nút **Check-in** khi trong bán kính) · **Câu chuyện** (markdown an toàn, dòng nhấn Dancing Script). Tỉnh nhiều điểm ⇒ chip chọn điểm ở đầu popup.
5. Đóng popup: ×, Esc, bấm biển, vuốt xuống (mobile) ⇒ zoom về toàn quốc.
6. Nhãn luôn có: "Quần đảo Hoàng Sa (Đà Nẵng)" / "Hoang Sa Archipelago (Da Nang)", "Quần đảo Trường Sa (Khánh Hòa)" / "Truong Sa Archipelago (Khanh Hoa)", "Biển Đông" / "East Sea". Không nhãn nào đè nhau ở 360/768/1440 px.

## 2. Hiện trạng
- `components/journey/VietnamInkMap.tsx` (208 dòng): bố cục 2 cột (accordion trái), outline 1 khối `VN_OUTLINE` (`journey/vnMapData.ts`, viewBox `0 0 620 900`), 9–11 điểm cố định `VN_POINTS` + tên/mô tả trong `locales` (`journey.map.places`), GSAP `ScrollTrigger` vẽ `strokeDashoffset`; nhãn đè nhau (Hanoi/Ha Long Bay, Da Nang/Hoi An).
- 34 tỉnh: `src/data/vnMap34.json` — `{ viewBox "0 0 1000 1100", projection {scale, translate}, provinces[{ id, name, nameEn, d, centroid, bbox }], islands {hoangSa, truongSa}, seaLabel }`; đã dùng ở `components/passport/PassportMap.tsx` với `geoMercator` (`d3-geo` có sẵn).
- GSAP + `useGSAP` qua `components/journey/motion.ts`; `usePrefersReducedMotion` ở `journey/ui.tsx`.
- Check-in: `lib/geolocation.ts` (`getBestPosition`, `haversineDistance`), `components/CheckinResultModal.tsx`, API `POST /api/v1/gamification/checkin`.
- Dữ liệu điểm đến: `lib/destinationsApi.ts` (V3-10).

## 3. Phạm vi file
SỬA `components/journey/VietnamInkMap.tsx` (viết lại), `components/journey/JourneySections.tsx` (chỉ chỗ gọi), `lib/locales/en.ts`, `vi.ts` (bỏ `journey.map.places` cũ, thêm chuỗi mới).
TẠO `components/destinations/DestinationMap.tsx`, `DestinationPopup.tsx`, `tabs/PhotosTab.tsx`, `tabs/LocationTab.tsx`, `tabs/StoryTab.tsx`, `useViewBoxZoom.ts`, `placeLabelLayout.ts` (+ `__tests__`), `e2e/destinations-map.spec.ts`.
XOÁ nếu không còn ai dùng: `journey/vnMapData.ts`, `journey/placeLabels.ts` (kiểm `grep` trước).
Dùng lại (không sửa trừ khi bắt buộc): `dolls/Lightbox.tsx`, `CheckinResultModal.tsx`, `ui/GlassCard.tsx`, `ui/Button.tsx`.

## 4. Các bước
### Phiên 1
1. `DestinationMap` vẽ 34 `<path>` từ `vnMap34.json` (mỗi path `pathLength="1"` để vẽ nét bằng `stroke-dasharray:1; stroke-dashoffset:1→0`, không cần `getTotalLength`). Phong cách giữ như hiện tại: nền tỉnh màu kem, nét mực nâu mảnh; lớp trang trí núi/sóng hiện có (nếu còn dùng được thì chuyển sang toạ độ mới bằng `projection`; không thì bỏ) đặt `pointer-events:none`.
2. Ghim điểm đến: chiếu `[lng, lat]` bằng cùng `projection` của file JSON. Vùng bấm ghim ≥ 44×44 px (vòng tròn trong suốt), chấm nhìn thấy 8–10 px có vòng sóng nhẹ.
3. Zoom: `useViewBoxZoom` nội suy `viewBox` bằng `requestAnimationFrame` từ toàn cảnh tới `bbox` tỉnh + 15% lề, giữ tỉ lệ khung. Viền `vector-effect: non-scaling-stroke`. Tỉnh đang hover/chọn vẽ lên trên (đưa xuống cuối DOM hoặc `<use>`).
4. Nhãn: chỉ nhãn điểm đến + nhãn chủ quyền; tên tỉnh chỉ hiện khi hover/zoom. `placeLabelLayout`: thử 4 vị trí (phải, trái, trên, dưới), chọn vị trí không giao hộp nhãn đã đặt; vẫn đè ⇒ ẩn nhãn (ghim còn, hover mới hiện). Tính lại khi zoom.
5. Tải dữ liệu `GET /destinations/provinces` khi section vào viewport; chi tiết tỉnh khi bấm (cache trong bộ nhớ); hover 150 ms ⇒ tải trước.
6. Component bản đồ tải động (`next/dynamic`, `ssr:false`) vì nằm dưới màn hình đầu.
### Phiên 2
7. `DestinationPopup`: desktop = panel kính mờ bên phải ~40% rộng; mobile = bottom sheet kéo được (pointer events, thả quá 30% chiều cao ⇒ đóng). `role="dialog" aria-modal`, focus trap, trả focus về tỉnh khi đóng.
8. Tab **Vị trí & GPS**: nút "Dùng vị trí của tôi" ⇒ `getBestPosition` ⇒ "Cách bạn 350 m / 12,4 km (±18 m)". Trong bán kính + đã đăng nhập ⇒ nút Check-in gọi API check-in có sẵn ⇒ `CheckinResultModal`. Chưa đăng nhập ⇒ nút "Đăng nhập để check-in" (`returnTo` về đúng trang).
9. Tab **Ảnh**: `srcset` thumb/full, `loading="lazy"`, có `width/height`.
10. Tab **Câu chuyện**: `react-markdown` (đã có), không cho HTML thô.

## 5. Test
- Unit: `placeLabelLayout` — không 2 nhãn hiển thị nào giao nhau với bộ dữ liệu mẫu; tính `viewBox` giữ tỉ lệ + lề.
- e2e: section 09 không có accordion; bấm tỉnh có dữ liệu ⇒ popup + tab Ảnh có ảnh; Esc đóng; tỉnh không dữ liệu ⇒ bấm không mở; mobile 375 px bấm được ghim điểm đến ở Hà Nội.
- Ảnh chụp 360/768/1440 × EN/VI cho báo cáo; Performance (CPU 4× chậm) khi vẽ + zoom ≥ 50 fps.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `npm run build`, `npm test`, `npx playwright test e2e/destinations-map.spec.ts e2e/passport-map.spec.ts` | PASS |
| `STYLE-CHECKLIST.md` | tick đủ |

## 7. Commit
`feat(discover): V3-12 bản đồ điểm đến 34 tỉnh tràn viền, vẽ nét, popup ảnh/GPS/câu chuyện`
