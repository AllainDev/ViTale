# R00 — Báo cáo khảo sát frontend (không sửa code)

Ngày: 2026-09-27 · Người làm: Claude (Cowork) · Phạm vi: `frontend/` (đọc), không file code nào bị thay đổi.

> **Phát hiện quan trọng nhất:** site KHÔNG có route riêng cho từng trang. Toàn bộ trang khách
> (Trang chủ, Bộ sưu tập, Hộ chiếu AI, Trợ lý 3D, Liên hệ, Đăng nhập, Hồ sơ) là **một component
> `src/components/Canvas.tsx` (1435 dòng)**, đổi "màn hình" bằng state `activeScreen` + query `?screen=`.
> Header và Footer cũng nằm inline trong file này. Các task R02–R05 thực chất đều sửa cùng một file.

---

## 1. Next.js / React
| Mục | Giá trị |
|---|---|
| Next.js | **16.2.9** (Turbopack mặc định) |
| Router | **App Router** (`src/app/`) |
| React / React DOM | **19.2.4** |
| TypeScript | 5.x, `tsc --noEmit` sạch |
| Ghi chú | Next 16 cảnh báo `middleware.ts` đã đổi tên thành `proxy` (chỉ là warning) |

## 2. Styling
- **Tailwind v4** (`tailwindcss ^4`, `@tailwindcss/postcss`). **Không có** `tailwind.config.*`; cấu hình bằng `@theme` trong CSS.
- `postcss.config.mjs` — chỉ plugin `@tailwindcss/postcss`.
- Global CSS duy nhất: `src/app/globals.css` (328 dòng): `@import "tailwindcss"`, `@custom-variant dark`, biến `:root`, `@theme`, keyframes, class tiện ích, và một khối "DARK THEME" cũ trong `@layer base` (`.navbar`, `.card`, `.btn`... — không thấy trang nào còn dùng).
- Không có CSS module. Có `<style>` inline trong `app/loading.tsx`. Rất nhiều `style={{...}}` inline (màu lấy từ `brandTheme`).

## 3. Màu và font đang khai báo ở đâu
**Font**
- `src/app/layout.tsx:2-19` — `next/font/google`: `Inter` → `--font-inter`; `Noto_Serif` → `--font-playfair` (tên biến giữ từ Playfair cũ). Subset `latin`+`vietnamese`.
- `src/app/layout.tsx:55` — **tải thêm Noto Serif lần 2 qua `<link>` Google Fonts** (trùng với next/font) + 2 cặp `preconnect` lặp.
- `globals.css:31-33` — `@theme { --font-serif: "Noto Serif", var(--font-playfair), serif; --font-sans: var(--font-inter), sans-serif; }`
- `globals.css:297-298` — `--font-body`, `--font-display` (khối cũ).
- `CanvasWrapper.tsx:18-24` — `DEFAULT_THEME` ghi `Playfair Display` / `Outfit` nhưng **không được dùng** để tải font.

**Màu "thương hiệu" hiện tại** — `src/components/CanvasWrapper.tsx:18-24`:
```ts
primaryColor: "#0f3a2c",   // xanh rêu đậm — nút chính, logo, tiêu đề
secondaryColor: "#c9a76d", // vàng đồng — link, nav active, viền nút phụ
backgroundColor: "#f5f3ef",
```
Truyền xuống `Canvas` qua prop `brandTheme` rồi dùng trong `style={{ color: brandTheme.primaryColor }}`.

**Biến CSS khác** — `globals.css:9-41`: `--body-bg #f5f3ef`, `--body-text #1c1917`, nhóm `--chat-*` (có bản `.dark`), `--color-mai-*` (palette "Đêm Hà Nội" của khung chat), và nhóm `--brand-gold/teal/purple` cũ (dòng 273-301).

**Hard-code rải rác (đếm sơ bộ, không tính file test)**
- Hex: ~130 chỗ / 19 file. Nhiều nhất: `globals.css` 43, `loading.tsx` 14, `PassportView.tsx` 12, `RegionPanel.tsx` 11, `Chat/AnimatedBackground.tsx` 11, `admin/login` 7.
- Class màu mặc định Tailwind (`bg-white`, `text-stone-*`, `amber-*`, `emerald-*`, `red-*`...): **~1.440 chỗ**. Trong đó trang khách: `Canvas.tsx` 176, `PassportView.tsx` 40, `AchievementsView.tsx` 40, các file `Chat/*` ~120, `app/auth/*` ~60. Phần còn lại (~500) là `app/admin/*`.
- Gradient trang trí trong UI: `PassportView` (tiêu đề `from-emerald-600 to-teal-600`, header modal), menu hồ sơ, trang Hồ sơ.

## 4. Route / trang
| Trang | Cách truy cập | Nơi code |
|---|---|---|
| Trang chủ | `/` | `Canvas.tsx:657-828` |
| Bộ sưu tập | `/?screen=collections` | `Canvas.tsx:833-893` |
| Chi tiết sản phẩm | **Không có** | — |
| Hộ chiếu AI | `/?screen=passport` (cần đăng nhập) | `Canvas.tsx:898-918` → `components/PassportView.tsx` (bản đồ Hà Nội + checkpoint + tem) |
| Trợ lý 3D | `/?screen=assistant` (cần đăng nhập + sở hữu búp bê) | `Canvas.tsx:923-958` → `components/Chat/CompanionPanel.tsx` |
| Liên hệ | `/?screen=contact` | `Canvas.tsx:963-1090` |
| Đăng nhập / Đăng ký | `/?screen=auth` | `Canvas.tsx:1094-1260` |
| Hồ sơ | `/?screen=profile` | `Canvas.tsx:1265-1385` |
| Quên / đặt lại mật khẩu, xác thực email, OAuth callback | `/auth/forgot-password`, `/auth/reset-password`, `/auth/verify-email`, `/auth/callback`, `/auth/facebook/callback` | `src/app/auth/**` (route thật, không có header/footer chung) |
| Admin | `/admin/**` (9 trang) | `src/app/admin/**` — ngoài phạm vi redesign khách |
| 404 | Mặc định của Next (không có `not-found.tsx`) | — |

**Không có giỏ hàng / thanh toán / nút mua** ở bất kỳ đâu trong frontend.

## 5. Đa ngôn ngữ VI/EN
- **Tự viết, không dùng thư viện.** `context/LanguageContext.tsx` (state `vi|en`, lưu `localStorage['vitale_language']`, **mặc định `vi`**).
- File dịch đang dùng: `src/lib/i18n.ts` (321 dòng, object `rawDict.vi/en`, hàm `getTranslation`).
- `src/dictionaries/en.ts`, `vi.ts` — **không file nào import** (code chết).
- Khung chat có ngôn ngữ riêng trong `ChatContext` (Canvas đồng bộ hai bên khi bấm VI/EN).
- `<html lang="vi">` và `og:locale: 'vi_VN'` cố định trong `layout.tsx`; title/description metadata chỉ tiếng Việt.
- **Chuỗi hard-code không qua dịch** (dòng có chữ Việt có dấu, ngoài comment): Canvas 70, PassportView 33, AchievementsView 18, CheckinResultModal 11, Chat/* ~60, RegionPanel 7. Ngoài ra nhiều chuỗi **tiếng Anh** hard-code: hero "Touch the heritage, Awakened by algorithms.", 3 thẻ giá trị, "Hanoi Collection", "View all", toàn bộ header Bộ sưu tập, "Email Us/Call Us/Visit Our Office", "Inquiry Type" + options, placeholder form, 3 thẻ sản phẩm trang chủ, footer. Toast, lỗi auth, lời mời đăng nhập ở Hộ chiếu/Trợ lý 3D đều tiếng Việt cứng. ⇒ Hiện tại mỗi chế độ ngôn ngữ đều trộn Anh–Việt.

## 6. Component dùng chung
| Component | Đường dẫn | Ghi chú |
|---|---|---|
| Header | inline `Canvas.tsx:425-650` | 2 bản (mobile/desktop) lặp code; nút VI/EN kiểu toggle trượt; menu hồ sơ lặp 2 lần |
| Footer | inline `Canvas.tsx:1389-1401` | "© 2024" cố định; 3 link chỉ bật toast |
| ProductCard | **không có** — markup lặp 3 lần ở trang chủ (`Canvas.tsx:762-822`) + 1 lần trong vòng lặp Bộ sưu tập (`:852-887`, có `data-testid="product-card"/"product-title"/"product-price"` — hợp đồng với `e2e/showcase.spec.ts`) |
| Button | **không có** — mỗi nút tự viết class |
| Khác | `LoadingSpinner`, `ErrorMessage`, `ErrorBoundary`, `QRScanner`, `CheckinResultModal`, `XpProgressBar`, `AchievementsView`, `VietnamMap`, `RegionPanel`, `AppBackground`, `auth/GoogleLoginButton`, `auth/FacebookLoginButton`, `Chat/*` (15 component, có test) |
| Không còn dùng | `components/Canvas.tsx` có prop `onSimulateQrScan`, `ViewMode`, nhiều icon import không dùng (lint warning) |

## 7. Ảnh
- **Không dùng `next/image`** (0 file). 13 thẻ `<img>` thô.
- Nguồn: 17 URL `lh3.googleusercontent.com/aida-public/...` (ảnh AI tạm) trong `Canvas.tsx` + `data.ts`; fallback `images.unsplash.com`; ảnh sản phẩm từ API (`imageUrl`, R2).
- `next.config.ts` `images.remotePatterns`: `http://localhost`, `http://192.168.1.3`, `https://*.r2.cloudflarestorage.com`, `https://*.vitale.app`. **Chưa có** `lh3.googleusercontent.com` ⇒ khi chuyển sang `next/image` (R02/R03) phải thêm pattern này, nếu không ảnh sẽ lỗi.
- Alt hiện tại chung chung ("Crochet Doll Hero", "Crochet Doll", "Hanoi map").

## 8. Màn hình loading "Đang thức tỉnh di sản..."
- File: `src/app/loading.tsx` (248 dòng, CSS inline). Là loading UI của App Router: chỉ hiện khi segment đang tải, **không có timer cố định** — tự mất khi trang sẵn sàng.
- Animation của nó kéo dài ~1,5 s (cánh sen vẽ 0,1→1,5 s; logo/tagline/thanh shimmer hiện ở 0,5–1,1 s) ⇒ với trang tĩnh thường chỉ loé lên và biến mất trước khi chạy hết.
- Có thêm một loader thứ 2: `app/page.tsx:10-24` `SceneFallback` "Đang tải trải nghiệm 3D…" (Suspense quanh `CanvasWrapper`).
- Màu nền loading `#FBF8F3` + gradient + texture giống nền app.

## 9. Dữ liệu sản phẩm
- Bộ sưu tập: gọi `GET {API}/collections` (`Canvas.tsx:328-337`); lỗi/không có dữ liệu ⇒ dùng mảng tĩnh `ALL_PRODUCTS` trong `src/data.ts:81+`.
- DTO backend `CollectionItemDto(Id, Title, VietnameseTitle, Price, LegacyPrice, Region, Material, Image, Desc, Badge, ProductType)`.
  - `Title` và `VietnameseTitle` **đều = `Product.Name`** (1 tên duy nhất) ⇒ không thể hiển thị tên theo ngôn ngữ nếu không sửa backend.
  - `Price` là **chuỗi tự do** trong DB (`Product.Price: string`) — dữ liệu tĩnh đang lẫn `"₫850,000"`, `"850k VND"`, `"210k VND"` ⇒ `formatVnd` ở R02/R04 phải **parse chuỗi → số** trước khi format.
  - `Region` là chuỗi tự do (dữ liệu tĩnh: `Northern/Central/Southern`); có thêm `RegionId` → bảng `Region` (Hanoi, v.v.).
  - `Badge` = `"Featured"` hoặc rỗng.
- **Không có trường dân tộc** ở Product/DTO. Bảng `Character` (nhân vật 3D gắn với Product) có `Name`, `Region`, `Description` — cũng không có dân tộc.
- 3 thẻ sản phẩm ở trang chủ là hard-code (không lấy từ API); giá lấy từ `DEFAULT_PRICES` trong `CanvasWrapper.tsx`.
- Hộ chiếu AI: tem hiện tại là **tem checkpoint địa điểm ở Hà Nội** (API gamification), không phải tem theo dân tộc.

## 10. Build & lint (mốc trước redesign)
Chạy trên bản sao `frontend/` trong môi trường Linux (không đụng `node_modules`/`.next` của bạn), `npm ci` theo `package-lock.json`.
| Lệnh | Kết quả |
|---|---|
| `npm run lint` (`eslint`) | **0 error, 75 warning** (chủ yếu `no-unused-vars`, `exhaustive-deps`, `no-img-element`) |
| `npx tsc --noEmit` | **0 error** |
| `npm run build` | **PASS** — 19 trang tĩnh, 1 warning (`middleware` → `proxy`). ⚠️ Môi trường của mình bị chặn `fonts.googleapis.com` nên phải build với font Google giả lập (`NEXT_FONT_GOOGLE_MOCKED_RESPONSES`). Trên máy bạn (có mạng) build thật sẽ tải font bình thường. |

## 11. Background hiện tại (SẼ GIỮ NGUYÊN)
Nền trang khách **không phải một màu hex** mà là một component nhiều lớp: `src/components/AppBackground.tsx`, render trong `CanvasWrapper.tsx:84` (`position: fixed; inset: 0; z-index: 0`). `body` trong `layout.tsx:60` đặt `background: 'transparent'`.

Nguyên văn (`AppBackground.tsx:16-81`, lược phần SVG):
```tsx
{/* Lớp 1: Base gradient giấy dó */}
background: 'linear-gradient(145deg, #FBF8F3 0%, #F6F0E8 35%, #F0EBE0 70%, #EDE5D8 100%)',
{/* Lớp 2: Texture */}
backgroundImage: 'url(/images/new-bg-texture.svg)', backgroundSize: 'cover',
backgroundPosition: 'center', opacity: 0.18, mixBlendMode: 'multiply',
{/* Lớp 3: 5 blob màu mờ trôi — class .app-blob-1..5 (globals.css:90-142) */}
{/* Lớp 4: hoa sen wireframe góc trên phải, stroke #0f3a2c, opacity 0.04 */}
{/* Lớp 5: hoa văn hình học góc dưới trái, stroke #c9a76d, opacity 0.035 */}
{/* Lớp 6: vignette */}
background: 'radial-gradient(ellipse 90% 90% at 50% 50%, transparent 60%, rgba(15,10,5,0.06) 100%)',
```
Blob (`globals.css:102-142`):
```css
.app-blob   { position:absolute; border-radius:50%; filter:blur(90px); will-change:transform; }
.app-blob-1 { 480px; left:-10%; top:5%;    radial-gradient(circle,#C0392B 0%,transparent 70%); opacity:.18; blob-drift-a 26s }
.app-blob-2 { 560px; right:-12%; top:30%;  radial-gradient(circle,#2E7D52 0%,transparent 70%); opacity:.14; blob-drift-b 30s }
.app-blob-3 { 420px; left:35%; top:-8%;    radial-gradient(circle,#C9A44E 0%,transparent 70%); opacity:.20; blob-drift-a 22s reverse }
.app-blob-4 { 380px; left:10%; bottom:10%; radial-gradient(circle,#E8789C 0%,transparent 70%); opacity:.14; blob-drift-b 28s }
.app-blob-5 { 340px; right:5%; bottom:5%;  radial-gradient(circle,#9B6B4A 0%,transparent 70%); opacity:.12; blob-drift-a 24s 8s }
```
Texture `public/images/new-bg-texture.svg` nặng **2,2 MB** (ảnh hưởng tốc độ 4G, nhưng thuộc background ⇒ giữ nguyên theo quy tắc).

Các khai báo nền khác:
- `globals.css:305` `body { background:#f5f3ef; color:#1c1917; }` (trong `@layer base`) — bị inline `transparent` ở `layout.tsx` ghi đè.
- `globals.css:10` `--body-bg: #f5f3ef`; `app/page.tsx:15` fallback `bg-[#f5f3ef]`; scrollbar track `#f5f3ef`.
- Trang có nền khác trang chủ:
  - **Trợ lý 3D**: `Chat/AnimatedBackground.tsx` — nền tối "Đêm Hà Nội" (`#0E0E27` + blob), có chế độ light/dark riêng (`ThemeContext`, nút đổi theme trong khung chat).
  - **Đăng nhập**: thêm lớp ảnh `lh3...` opacity 0.1 phủ lên nền (`Canvas.tsx:1097-1102`).
  - **Hộ chiếu**: khung bản đồ `.passport-map-container` nền `rgba(251,248,243,.6)` + `backdrop-filter: blur(10px)`.
  - `/auth/*` và `/admin/*`: không có `AppBackground`, nền theo class từng trang.

**Tương phản 8 token chữ trên nền hiện tại** (sáng nhất `#FBF8F3` → tối nhất `#EDE5D8`):
| Token | Tỷ lệ | Đạt chữ thường 4.5? |
|---|---|---|
| `cham #1F3552` | 11.7 → 9.9 | ✅ |
| `muc #231E1A` | 15.6 → 13.2 | ✅ |
| `nau-canh-gian #6A3B22` | 8.8 → 7.4 | ✅ |
| `do-son #9E2B25` | 7.0 → 5.9 | ✅ |
| `cham-nhat #5F7898` | 4.3 → 3.6 | ❌ (chỉ viền/icon, đúng như brief) |
| `vang-nghe #C68B2C` | 2.8 → 2.4 | ❌ (không dùng làm chữ, đúng như brief) |
Không cần chỉnh màu chữ nào. (Blob màu có thể làm nền tối/ngả màu cục bộ thêm vài %, vẫn dư biên.)

---

## Vấn đề cần chủ dự án quyết định trước R01
1. **Hai bản DESIGN-BRIEF khác nhau**: `docs/redesign/DESIGN-BRIEF.md` (Alegreya + Be Vietnam Pro, họa tiết đơn giản) và `docs/redesign/redesign/DESIGN-BRIEF.md` (Fraunces + Nunito + Dancing Script, thổ cẩm theo dân tộc, trống đồng Đông Sơn). Các file TASK chỉ có trong thư mục con và R01/R02 theo bản **Fraunces**.
2. **Token `giay-do`**: nền là gradient `#FBF8F3 → #EDE5D8`, không có 1 hex. Đề xuất `giay-do = #F5F3EF` (màu `body`/`--body-bg` hiện có, nằm giữa dải gradient) và `giay-do-dam = #E2D5BA` như brief.
3. **Không có giỏ hàng / mua hàng / trang chi tiết.** Brief nhắc "nút mua", "thêm giỏ vẫn hoạt động". Nút "mua" nên dẫn đi đâu?
4. **Tem theo dân tộc vs tem checkpoint**: Hộ chiếu hiện sưu tầm tem theo địa điểm Hà Nội; không có dữ liệu dân tộc cho sản phẩm.
5. **Kiến trúc 1 file**: R02 yêu cầu tách Header/Footer/ProductCard/Button — nên tách `Canvas.tsx` thành các component/màn hình riêng (giữ nguyên `?screen=`), hay giữ 1 file?
6. **Trợ lý 3D có dark mode + nền tối riêng**; brief nói "chỉ giao diện sáng". Giữ nền tối của khung chat (coi là background) hay bỏ dark mode?
7. Ảnh `lh3.googleusercontent.com` là ảnh AI tạm — có ảnh búp bê thật chưa?

---

## Quyết định của chủ dự án (2026-09-27) — áp dụng cho R01–R07
| # | Câu hỏi | Quyết định |
|---|---|---|
| D1 | Brief nào là nguồn sự thật | **Bản mới (Fraunces + Nunito + Dancing Script, thổ cẩm, trống đồng)** — nay là `docs/redesign/DESIGN-BRIEF.md`. Bản cũ lưu tại `DESIGN-BRIEF.v1-alegreya.md` chỉ để tham khảo. Các TASK đã chuyển lên `docs/redesign/`. |
| D2 | Token `giay-do` | **`#F5F3EF`** (= `--body-bg`/`body` hiện có). Nền `AppBackground` giữ nguyên, không đổi. |
| D3 | Mua hàng | Chưa có giỏ/thanh toán. Thẻ sản phẩm **hiển thị thông tin; bấm vào mở màn chi tiết sản phẩm**. Từ chi tiết có nút dẫn tới Liên hệ (loại "Đặt hàng", điền sẵn tên sản phẩm). |
| D4 | Form Liên hệ | Có chọn loại: **Tài khoản · Sản phẩm · Đặt hàng** (thay General/Press/Support). Mỗi loại xử lý khác nhau — *chi tiết xử lý chờ xác nhận, xem Q1 bên dưới*. |
| D5 | Canvas.tsx | **Tách code ra file sạch** (Header, Footer, Button, ProductCard, HeritageStamp..., mỗi màn hình 1 component) nhưng **giữ cơ chế 1 trang + `?screen=`** — lý do: chủ dự án thiết kế vậy để không tải lại khung 3D khi chuyển trang. Màn hình con chỉ đổi code organisation, không đổi URL, không đổi logic. Màn chi tiết sản phẩm dùng `?screen=product&id=<id>`. |

## Còn chờ trả lời
- **Q1 (cho R05)**: form Liên hệ hiện KHÔNG gửi đi đâu (chỉ hiện toast, không gọi API, không có endpoint backend). "Tùy loại mà xử lý" nghĩa là gì — gửi email về các hộp thư khác nhau? lưu DB để admin xem? mở Zalo/WhatsApp? Việc này cần sửa backend, nằm ngoài phạm vi "không sửa backend" của brief.
- Q2 (cho R02/R05): Hộ chiếu đang sưu tầm tem theo **địa điểm** Hà Nội, sản phẩm không có trường dân tộc → con dấu dân tộc tạm lấy từ mảng tĩnh `lib/` đánh dấu `[CẦN XÁC NHẬN]`.
- Q3 (cho R05): khung Trợ lý 3D có nền tối + dark mode riêng — giữ (coi là background) hay bỏ.
- Q4: ảnh thật của búp bê.
- Ghi chú: thư mục `docs/redesign/redesign/` chỉ còn `README.md` trùng lặp — bạn có thể xoá (mình không còn quyền xoá sau khi kết nối lại).
