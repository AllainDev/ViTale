# TASK-P05 — Frontend: trang DANH SÁCH búp bê

## Đọc trước
DOLLS-BRIEF mục 4, 6, 7, 10, 11. Xem lại `components/journey/` và `site/RevealObserver` để dùng cùng kiểu animation.

## File được sửa / tạo
- Mới: `frontend/src/components/dolls/{DollList.tsx, FeaturedDoll.tsx, DollCard.tsx, HowSheTalks.tsx, GiftBand.tsx}`
- Sửa: `frontend/src/components/dolls/DollsScreen.tsx`
- Sửa (nếu cần class mới): cuối `frontend/src/app/globals.css` — chỉ THÊM, ghi comment `/* D10 dolls */`
- Mới: `frontend/src/components/dolls/__tests__/{DollCard.test.tsx, DollList.test.tsx}`

## Các bước
1. Dựng đúng bố cục ASCII DOLLS-BRIEF mục 4, dùng token màu (`hong-sen`, `hong-nhat`, `hong-phan`, `giay-do-dam`, `muc`, `chu-phu`)
   — KHÔNG dùng `stone-*`, `amber-*`, `#000`. Không đổi background trang.
2. Featured = Doll có `isHighlight`, không có thì Doll đầu tiên. Nút "Meet {name}" → `openDoll(slug)`;
   "Ask about her" → `onNavigate` sang contact với `topic=product&doll=slug` (hàm đặt URL làm trong P07; ở P05 gọi hàm
   `goToAsk(slug)` đặt trong `dollsApi.ts` hoặc `useDollRoute.ts`, tạm chỉ `setActiveScreen('contact')`).
3. Grid chỉ render khi ≥2 búp bê; khi 1 búp bê → khối "More dolls are on the way" (3 HeritageStamp mờ opacity .25,
   `aria-hidden`, không chữ tên dân tộc).
4. `DollCard` theo DOLLS-BRIEF mục 6. Ảnh bìa = `image` (Nàng Tấm: ảnh trong hộp quà), ảnh hover = `secondaryImage` (búp bê đứng riêng). Thẻ có `data-testid="product-card"`, tên `data-testid="product-title"`,
   giá `data-testid="product-price"`. Featured cũng mang 3 testid này (để e2e cũ vẫn chạy khi chỉ có 1 búp bê).
5. Chip lọc vùng: chỉ hiện khi ≥2 vùng khác nhau có búp bê; `role="group"` + nút `aria-pressed`.
6. `HowSheTalks`: `<ol>` 3 bước, số lớn Fraunces màu `hong-sen`, icon nét mảnh lucide (`Tag`, `ScanLine`, `MessageCircleHeart`).
7. `GiftBand` nền `hong-nhat`, nút primary → contact (`topic=product`, không có doll).
8. Giá: `displayVnd(price, language) ?? t.dolls.priceOnRequest`.
9. Animation theo mục 10; mọi khối có `data-reveal`.
10. Test: DollCard hiện "Price on request" khi price null; click gọi `openDoll('nang-tam')`; Ctrl+click không chặn;
    DollList 1 búp bê → không có grid, có "More dolls…"; 2 búp bê → có grid.

## Kiểm chứng
- `npm run lint && npm run build && npx jest` PASS.
- Chụp màn hình 375 / 768 / 1280px lưu `Claude outputs/D10-danh-sach-{375,768,1280}.png` (Playwright script tạm, không commit script).
- Không cuộn ngang ở 375px. Tab qua các nút thấy focus.
- `npx playwright test e2e/showcase.spec.ts` PASS (cần backend chạy).

## Commit
`feat(dolls): P05 trang danh sách búp bê mới`

## Dừng lại
Gửi 3 ảnh chụp, chờ xác nhận.
