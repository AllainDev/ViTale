# TASK-V3-06 — URL thật `/en` `/vi`, domain → thẳng 3D, đăng xuất → Khám phá

| Mục | Giá trị |
|---|---|
| Giai đoạn | 1 |
| Phụ thuộc | V3-04 |
| Effort | X — phiên 1: bước 1–4 (build xanh, chưa commit); phiên 2: bước 5–8 + commit |
| Xử lý | E1, FINDINGS V3-012 |
| Skill | `nextjs-turbopack`, `frontend-patterns`, `e2e-testing` |

## 1. Mục tiêu (kiểm được)
| Vào | Kết quả |
|---|---|
| `vitale.com.vn/` | chuyển `/en/` (hoặc `/vi/` nếu người dùng đã chọn VI) ⇒ **màn Trợ lý 3D** |
| `/en/discover` | trang hành trình (Home cũ) |
| `/en/dolls`, `/en/dolls?doll=nang-tam`, `/en/passport`, `/en/contact`, `/en/login`, `/en/account` | đúng màn |
| `/?screen=collections` (link cũ) | chuyển `/en/dolls` (giữ query khác) |
| `/scan#t=…` | **y như cũ** |
| Đăng nhập từ trang X | quay lại X (`returnTo`, chỉ chấp nhận path nội bộ bắt đầu `/` và không phải `//`) |
| Đăng xuất | `/{lang}/discover`, bấm Back không thấy dữ liệu cá nhân |
| Đổi trang qua lại | model 3D KHÔNG tải lại (đếm request `.glb` = 1) |
| F5 ở mọi URL trên | không 404 |

## 2. Hiện trạng
- `next.config.ts`: `output: 'export'` ⇒ mỗi route phải có file `page.tsx` để sinh HTML; route động cần `generateStaticParams`.
- Site khách = 1 trang `app/page.tsx` → `CanvasWrapper.tsx` (state `activeScreen`, đồng bộ `?screen=` bằng `history.replaceState`) → `Canvas.tsx` (switch màn). `ActiveScreen` trong `src/types.ts`: `home | collections | passport | assistant | contact | auth | profile`.
- `SiteHeader.tsx` gọi `onNavigate(screen)`; `LanguageContext` giữ ngôn ngữ (lưu trình duyệt).
- `/scan` = `app/scan/page.tsx` + `ScanClient.tsx`; mã chờ `lib/pendingClaim.ts`; sau đăng nhập `PendingClaimRunner` + `goToAssistant`.
- Admin ở `/admin/*` — KHÔNG đổi.
- `public/sw.js` — xem kết quả V3-00 bước 7.

## 3. Phạm vi file
TẠO: `src/app/[lang]/layout.tsx` (`generateStaticParams` → `en`, `vi`), `src/app/[lang]/page.tsx`, `discover/page.tsx`, `dolls/page.tsx`, `passport/page.tsx`, `contact/page.tsx`, `login/page.tsx`, `account/page.tsx` (mỗi file chỉ vài dòng + `metadata`), `src/lib/routes.ts` (+ test), `public/_redirects`, `e2e/routing.spec.ts`.
SỬA: `src/app/page.tsx`, `src/components/CanvasWrapper.tsx`, `src/components/Canvas.tsx`, `src/components/site/SiteHeader.tsx`, `src/components/site/AccountMenu.tsx`, `src/context/LanguageContext.tsx`, `src/context/AuthContext.tsx` (logout), `src/components/dolls/PendingClaimRunner.tsx`, `src/components/dolls/useDollRoute.ts`, `src/app/scan/ScanClient.tsx` (chỉ đích chuyển hướng), `public/sw.js` (nếu cache HTML).

## 4. Các bước
### Phiên 1
1. **`lib/routes.ts`** — nguồn duy nhất:
   ```ts
   export type Lang = 'en' | 'vi';
   export const SCREEN_PATH: Record<ActiveScreen, string> = {
     assistant: '', home: 'discover', collections: 'dolls', passport: 'passport',
     contact: 'contact', auth: 'login', profile: 'account',
   };
   export const pathFor = (lang: Lang, s: ActiveScreen) => `/${lang}/${SCREEN_PATH[s]}`.replace(/\/$/, '/');
   export function screenFromPath(pathname: string): { lang: Lang; screen: ActiveScreen } { … }
   export function safeReturnTo(v: string | null): string | null // chỉ "/x…", không "//", không "/admin"
   ```
2. **Layout giữ 3D**: `app/[lang]/layout.tsx` render `CanvasWrapper` một lần; các `page.tsx` con trả `null` (chỉ để Next sinh HTML + metadata). Vì layout không unmount khi đổi trang con cùng `lang` ⇒ canvas 3D giữ nguyên.
3. **`CanvasWrapper`**: bỏ state `activeScreen` tự quản + `replaceState`; lấy `screen` từ `usePathname()` qua `screenFromPath`; `setActiveScreen(s)` ⇒ `router.push(pathFor(lang, s))`. Giữ đúng prop truyền xuống `Canvas` để `Canvas.tsx` sửa ít nhất.
4. **Ngôn ngữ**: `LanguageContext` lấy ngôn ngữ từ đoạn `[lang]`; đổi ngôn ngữ = `router.push` sang cùng màn ngôn ngữ kia (lưu lựa chọn như cũ). Trang ngoài `[lang]` (`/scan`, `/privacy`…) giữ cách cũ.
### Phiên 2
5. **Gốc `/`** (`app/page.tsx`): client component nhỏ — đọc `?screen=` (link cũ) + ngôn ngữ đã lưu ⇒ `router.replace(pathFor(lang, mapped))`, giữ query khác (vd `?doll=`). `public/_redirects`: KHÔNG redirect `/` ở edge (để còn đọc `?screen=`); chỉ thêm các dòng an toàn nếu cần.
6. **Đăng nhập / đăng xuất**: nút Đăng nhập ⇒ `/{lang}/login?returnTo=<path hiện tại>`; xong ⇒ `safeReturnTo` hoặc `/{lang}/`. `PendingClaimRunner`/`goToAssistant` ⇒ `/{lang}/`. Đăng xuất ⇒ xoá state + `router.replace('/{lang}/discover')`.
7. **Header**: `SiteHeader` dùng `<Link href={pathFor(…)}>` (prefetch) thay vì nút gọi `onNavigate`; mục active theo pathname. Nhãn mới làm ở V3-07.
8. **sw.js**: nếu đang cache HTML/route ⇒ đổi tên cache (bump version) để người dùng cũ nhận bản mới.

## 5. Test
- `routes.test.ts`: `pathFor('vi','collections') === '/vi/dolls'`; `screenFromPath('/en/') → assistant`; `safeReturnTo('//evil.com') === null`; `safeReturnTo('/admin/qr') === null`.
- `e2e/routing.spec.ts` (chạy trên `npx serve out` hoặc tương đương static): mọi dòng bảng mục 1; đếm request `.glb` khi đi `/en/` → `/en/dolls` → `/en/` = 1.
- e2e cũ `scan-claim.spec.ts`, `i18n.spec.ts`, `passport-map.spec.ts` vẫn PASS (sửa đường dẫn trong spec nếu chúng dùng `?screen=` — ghi rõ).

## 6. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| `npm run build` | có `out/en/index.html`, `out/vi/discover/index.html`, `out/en/dolls/index.html`… |
| `npm test`, `npx playwright test e2e/routing.spec.ts e2e/scan-claim.spec.ts` | PASS |
| `grep -rn "screen=" frontend/src --include=*.tsx \| grep -v routes` | chỉ còn ở chỗ đọc link cũ |

## 7. Commit
`feat(routing): V3-06 URL thật /en /vi, domain vào thẳng Trợ lý 3D, đăng xuất về Khám phá`
