# TASK-P06 — Frontend: trang CHI TIẾT búp bê

## Đọc trước
DOLLS-BRIEF mục 2, 3, 5, 6, 7, 10, 11.

## File được sửa / tạo
- Mới: `frontend/src/components/dolls/{DollDetail.tsx, DollGallery.tsx, Lightbox.tsx, DollFacts.tsx, StickyAskBar.tsx, DollOutfit.tsx, DollInTheBox.tsx}`
- Sửa: `frontend/src/components/dolls/DollsScreen.tsx` (thay placeholder P04 bằng `DollDetail`)
- Sửa (chỉ thêm, comment `/* D10 dolls */`): `frontend/src/app/globals.css`
- Mới: `frontend/src/components/dolls/__tests__/{DollGallery.test.tsx, DollDetail.test.tsx, DollFacts.test.tsx}`

## Các bước
1. `DollDetail` gọi `fetchDoll(slug)`: đang tải → skeleton (khối `giay-do-dam` cùng kích thước, KHÔNG spinner quay);
   null → khung not-found + nút "All dolls"; có dữ liệu → bố cục ASCII DOLLS-BRIEF mục 5, đúng thứ tự section.
   Section nào thiếu dữ liệu (vd `storyEn` và `storyVi` đều rỗng, `accessories` rỗng) → ẩn cả section.
2. Hero 2 cột: desktop `grid-cols-12` (gallery `col-span-7 sticky top-[88px]`, info `col-span-5`); <1024px xếp dọc.
   h1 nhận focus sau khi mở (tabIndex -1). Dòng script = tên theo ngôn ngữ còn lại hoặc `subtitle` còn lại.
3. `DollGallery` + `Lightbox` đúng mục 6 (a11y bàn phím, scroll-snap mobile, `<dialog>`, trả focus).
   `alt` và `caption` theo ngôn ngữ đang chọn (`pickLang`).
4. Trust row: 4 mục cố định từ `t.dolls.trust` tách bởi " · " + icon lucide (`HandHeart`, `Leaf`, `Gift`, `MapPin`).
5. `DollOutfit`: ảnh `nang-tam-character-sheet.webp` nếu slug = nang-tam (map ảnh minh hoạ theo slug trong `dollsFallback.ts`,
   không có thì dùng ảnh gallery thứ 4); danh sách `outfit` chấm màu `hong-sen` / `vang-non` / `xanh-ngoc` luân phiên,
   tên in đậm, note hiện nếu có.
6. `DollInTheBox`: ảnh `nang-tam-box-front.webp` (map theo slug như trên) trên nền `giay-do-dam`; checklist `accessories`
   với icon `Check` màu `xanh-ngoc`.
7. Her story: đoạn `story` + ảnh `nang-tam-box-side.webp` xoay -2° (map theo slug). `max-w-[60ch]`, line-height 1.65.
8. `DollFacts`: `<dl>` 2 cột ≥768px; <768px mỗi dòng là `<details>`. Dòng rỗng ẩn. Chiều cao hiển thị "28 cm",
   cân nặng "180 g" (Intl.NumberFormat theo locale).
9. `HowSheTalks` tái dùng từ P05 + `id="how-she-talks"`; nút "How she talks ↓" cuộn mượt tới đây (reduced-motion → nhảy thẳng).
10. `StickyAskBar` mobile theo mục 5 (IntersectionObserver, `aria-hidden` khi ẩn, không che footer).
11. Nút "Ask about this doll" (3 chỗ: hero, CTA band, sticky bar) gọi cùng `goToAsk(slug)`.
12. `document.title` theo mục 3; khôi phục "Dolls — ViTale" khi đóng.
13. Test: gallery ←/→ đổi ảnh và cập nhật `aria-current`; Esc đóng lightbox trả focus; detail ẩn section câu chuyện khi rỗng;
    DollFacts ẩn dòng rỗng; slug không tồn tại → not-found.

## Kiểm chứng
- `npm run lint && npm run build && npx jest` PASS.
- Chụp `Claude outputs/D10-chi-tiet-{375,768,1280}.png` (trang đầy đủ) + `D10-lightbox-1280.png`.
- Lighthouse (Chrome DevTools, mobile) trang chi tiết: Accessibility ≥ 90, CLS < 0.1 — ghi số vào báo cáo.
- Đổi EN ↔ VI trên trang chi tiết: mọi chữ đổi theo, tên riêng giữ dấu.

## Commit
`feat(dolls): P06 trang chi tiết búp bê`

## Dừng lại
Gửi ảnh chụp, chờ xác nhận.
