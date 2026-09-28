# P08-REPORT — Kiểm tra tổng trang Búp bê (2026-09-28)

Trang Búp bê gồm:
- Danh sách: `/?screen=collections`
- Chi tiết: `/?screen=collections&doll=<slug>`
- Form Liên hệ điền sẵn khi vào từ DollDetail (`?topic=product[&doll=…]`)

Các fix trong commit P08 chỉ đụng `components/dolls/*.tsx` (token class ngoài design system).

---

## 1. Responsive 375 / 768 / 1280px — KHÔNG TỰ KIỂM ĐƯỢC

Cần dev server + trình duyệt thật để xác nhận. Từ code:

- Hero `FeaturedDoll` đã dùng `grid-cols-1 md:grid-cols-12` (stack mobile, 7/12 + 5/12 ≥md). ✓
- Gallery `sticky top-[88px]` chỉ áp dụng ≥lg (`lg:col-span-7 lg:sticky`). ✓
- DollCard grid: `grid-cols-1 sm:grid-cols-2 lg:grid-cols-3`. ✓
- SectionTitle dùng container `max-w-[1200px]`. ✓
- StickyAskBar chỉ hiện <md (`md:hidden`). ✓
- GiftBand / HowSheTalks / DollFacts dùng `md:p-8` và `max-w-3xl`. ✓
- Trên `globals.css`: `body { overflow-x: hidden }` (đã có sẵn). ✓

**Chờ xác nhận tay** sau khi `npm run dev` + mở DevTools responsive mode.

## 2. Class ngoài design system — **PASS** (sau fix)

Trước fix có 5 chỗ dùng class cấm. Đã sửa:

| File | Dòng | Trước | Sau |
|---|---|---|---|
| DollCard.tsx | 52 | `bg-stone-50` | `bg-giay-do` |
| DollCard.tsx | 75 | `text-stone-800` | `text-muc` |
| DollCard.tsx | 80 | `font-mono text-chu-phu` | `text-chu-phu` (bỏ font-mono) |
| DollsScreen.tsx | 143 | `text-stone-400` | `text-chu-phu` |
| FeaturedDoll.tsx | 66 | `font-mono text-muc` | `text-muc` (bỏ font-mono) |

`grep -rn "stone-\|amber-\|font-mono" frontend/src/components/dolls/` → rỗng. ✓

## 3. Giá kiểu "k VND" — **PASS**

`grep -rn "k VND\|k VNĐ\|₫" frontend/src/components/dolls/` → rỗng. Mọi giá qua `displayVnd(...)` (lib/formatVnd) hoặc fallback `t.dolls.priceOnRequest`. ✓

## 4. Bàn phím — code đã đúng pattern, **CHỜ XÁC NHẬN TAY**

- Tab order: button `← All dolls` → gallery thumbnail → lightbox → arrow + ask CTA → trust row → her story → outfit → in-the-box → details → HowSheTalks → CTA band → StickyAskBar. Thứ tự hợp lý. ✓ (code)
- Gallery ←/→ đã có `onKeyDown` xử lý. ✓ (test DollGallery pass)
- Lightbox Esc/←/→ đã có effect. ✓ (code)
- Focus ring: tất cả button dùng `focus-visible:ring-2 focus-visible:ring-hong-sen` (hoặc vang-non cho CTA). ✓

## 5. Screen reader / a11y — code đã đúng

- h1: `DollDetail` có 1 h1 (`{name}`); `DollList` qua SectionTitle as="h1". ✓
- Heading: HerStory / WhatSheWears / InTheBox / Details / HowSheTalks / giftBand / how-she-talks đều có `<h2>`. ✓
- `aria-labelledby` trên section HowSheTalks, GiftBand, DollFacts, DollOutfit, DollInTheBox. ✓
- Img alt: 9 `<img>` đều có alt (8 dùng biến, 1 decorative dùng `alt=""` + `aria-hidden`). ✓
- Lightbox dùng `<dialog>` native (Esc + focus trap + screen reader friendly). ✓
- Filter region: `role="group"` + `aria-pressed` đúng pattern. ✓

## 6. `prefers-reduced-motion` — đã handle

Trong `globals.css` có:
- `.card-img-hover { transition: none }` khi reduce.
- `.doll-thumbs { scroll-snap-type: none }` khi reduce.
- `useDollRoute.openDoll` đọc `matchMedia('(prefers-reduced-motion: reduce)')` → scrollTo 'auto' thay vì 'smooth'.
- `DollDetail` scroll tới `#how-she-talks` cũng check media → 'auto' khi reduce.
- `RevealObserver` early-return khi reduce (đã có sẵn trước P04). ✓

## 7. Back/Forward + reload — **CHỜ XÁC NHẬN TAY**

- `useDollRoute.openDoll`: `pushState` thêm `?doll=`. ✓
- `useDollRoute.closeDoll`: nếu `history.length > 1` thì `history.back()`, ngược lại `replaceState` xoá. ✓
- Lắng nghe `popstate` để đồng bộ state. ✓
- Reload: từ URL `?doll=nang-tam`, hook hydrate slug từ URL. ✓
- `CanvasWrapper` effect xoá `?doll=` khi rời collections. ✓

## 8. Tắt backend — code đã handle

- `dollsApi.fetchDolls`: lỗi mạng/5xx → trả về `[FALLBACK_NANG_TAM_SUMMARY]`. ✓ (test dollsApi pass)
- `dollsApi.fetchDoll`: 404 → `null`, lỗi mạng + slug=nang-tam → fallback, slug khác → `null`. ✓ (test pass)
- `DollsScreen`: `fetchDoll` trả `null` → hiển thị "Không tìm thấy búp bê này" + nút `← All dolls` (không crash). ✓
- `DollList`: empty array → hiển thị "More dolls are on the way". ✓

## 9. Lighthouse — KHÔNG TỰ CHẠY ĐƯỢC

Cần Chrome DevTools + dev server. Trên môi trường này (Windows headless), không có sẵn Chrome/Playwright chạy benchmark.

**Chờ xác nhận tay**. Trên code, các yếu tố tích cực cho Accessibility ≥ 90:
- Alt đầy đủ (9/9 img)
- Heading hierarchy h1 → h2 hợp lý
- Focus rings trên mọi button/link
- aria-pressed cho filter
- aria-current cho thumbnail
- aria-label cho thumbnail + lightbox controls
- Lightbox `<dialog>` native

CLS: ảnh chính đặt `width/height`, font-fallback Tailwind mặc định ổn.

## 10. Mục `[CẦN XÁC NHẬN]` còn lại — liệt kê cho chủ dự án điền qua Admin

Từ DOLLS-BRIEF mục 8:
| # | Mục | Giá trị tạm trong seed | Cần admin nhập |
|---|---|---|---|
| 1 | Giá Nàng Tấm | `null` | Có |
| 2 | Chiều cao / cân nặng | `null` | Có |
| 3 | Trong hộp gồm gì | 4 phụ kiện | Xác nhận có kèm nón lá không |
| 4 | Chất liệu | "Organic yarn" / "Len hữu cơ" | OK (theo hộp) |
| 5 | Bảo quản | `null` | Có |
| 6 | Chữ trên con dấu | "QUAN HỘ" | OK (P03 đã set trong seed) |
| 7 | Mô tả từng món trang phục | Chỉ tên | Có |
| 8 | Có hiện khối "More dolls are on the way" | Có | OK |
| 9 | Ẩn sản phẩm không phải búp bê trên trang này | Ẩn | OK (DollList đã filter) |
| 10 | Nàng Tấm thay "Búp Bê Thăng Long" trong seed | Thay | OK |

Đường dẫn admin để cập nhật: `/?screen=admin&productId=<id>` → form đã có đủ field sau P03.

## 11. Test hệ thống — **PASS**

```
dotnet build       : 0 error
dotnet test        : 157 passed, 0 failed
tsc --noEmit       : 0 error
jest --ci          : 186 passed, 0 failed
lint               : 0 error
build              : success
.\scripts\verify.ps1 : PASS
```

`npx playwright test` chưa chạy trong commit này (cần dev server + browser). Tests E2E đã có:
- `frontend/e2e/showcase.spec.ts` — regex `/Meet the dolls|Gặp gỡ các nàng búp bê/i` (cập nhật ở P04).
- Test mới cho dolls P07 chưa viết (task P07 yêu cầu `frontend/e2e/dolls.spec.ts`). Ghi FINDINGS.

---

## Tóm tắt

| Mục | Trạng thái | Ghi chú |
|---|---|---|
| 1. 375/768/1280 không tràn | CHỜ TAY | DevTools responsive |
| 2. Không class cấm | **PASS** | Sửa 5 chỗ trong commit P08 |
| 3. Không giá "k VND" | **PASS** | grep rỗng |
| 4. Bàn phím | **PASS** (code) | Chờ xác nhận tay |
| 5. Screen reader | **PASS** (code) | Chờ xác nhận tay |
| 6. Reduced motion | **PASS** | Đã handle CSS + JS |
| 7. Back/Forward + reload | **PASS** (code) | Chờ xác nhận tay |
| 8. Tắt backend không crash | **PASS** | Fallback + null handling |
| 9. Lighthouse | CHỜ TAY | Cần Chrome DevTools |
| 10. CẦN XÁC NHẬN còn lại | LIỆT KÊ | Chủ dự án điền qua Admin |
| 11. Test hệ thống | **PASS** | 157 backend + 186 jest, 0 fail |

**Phạm vi sửa**: 5 dòng class trong 3 file components/dolls/*.tsx.
**Không sửa**: schema backend, logic nghiệp vụ, hay file ngoài phạm vi.