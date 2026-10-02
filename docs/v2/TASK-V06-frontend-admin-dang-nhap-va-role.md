# TASK-V06 — Frontend admin: đăng nhập 2 bước, bảo vệ route, menu theo role, đổi mật khẩu, quản lý phiên

| Mục | Giá trị |
|---|---|
| Giai đoạn | 1 |
| Phụ thuộc | V05 |
| Effort | H |
| Xử lý | D1, D2 (frontend), F-017, N-10 |

## 1. Mục tiêu (kiểm được)
1. Không còn `localStorage['vitale_admin_token']`, không còn cookie `admin_session`, không còn header `Authorization` trong code admin.
2. Mọi request admin đi qua MỘT client `adminFetch` (cookie + `X-ViTale-Staff: 1`, xử lý 401/403 thống nhất).
3. Trang đăng nhập mới: bước 1 tài khoản/mật khẩu → bước 2 mã 2FA (hoặc đăng ký 2FA bằng QR) → hiện 10 mã khôi phục (lần đầu) → nếu phải đổi mật khẩu thì vào trang đổi.
4. Menu và trang hiển thị theo role (D1). Vào trang sai role ⇒ màn "Bạn không có quyền xem trang này" (không crash, không gọi API).
5. Trang "Tài khoản của tôi": đổi mật khẩu, xem/thu hồi phiên đăng nhập, tạo lại mã khôi phục.
6. Trang admin không bị Google index (`robots: noindex`).

## 2. Phạm vi file
TẠO
- `frontend/src/lib/adminApi.ts`
- `frontend/src/context/StaffContext.tsx`
- `frontend/src/components/admin/AdminShell.tsx` (nội dung client của layout cũ)
- `frontend/src/components/admin/RoleGate.tsx`
- `frontend/src/components/admin/adminNav.ts` (cấu hình menu + quyền theo đường dẫn)
- `frontend/src/app/admin/account/page.tsx`
- `frontend/src/lib/__tests__/adminApi.test.ts`, `frontend/src/components/admin/__tests__/adminNav.test.ts`
SỬA
- `frontend/src/app/admin/layout.tsx` (thành server component: export `metadata` + bọc `AdminShell`)
- `frontend/src/app/admin/login/page.tsx` (GHI ĐÈ TOÀN BỘ)
- `frontend/src/app/admin/page.tsx` (chuyển hướng theo role)
- `frontend/src/components/admin/AdminGuard.tsx`, `AdminSidebar.tsx`, `AdminHeader.tsx`, `FileDropzone.tsx`
- `frontend/src/hooks/useR2Upload.ts`
- Các trang: `admin/accounts/page.tsx` (đổi endpoint `accounts` → `users`), `admin/characters/page.tsx`, `admin/checkpoints/page.tsx`,
  `admin/dashboard/page.tsx`, `admin/products/page.tsx`, `admin/products/ProductImagesManager.tsx`, `admin/regions/page.tsx`, `admin/tokens/page.tsx`
  — CHỈ thay cách gọi API sang `adminFetch` (không đổi giao diện các trang này; V09/V16 làm lại)
XOÁ: `frontend/src/middleware.ts`

## 3. Các bước

### 3.1 `lib/adminApi.ts`
```ts
const raw = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
const BASE = raw.endsWith('/api/v1') ? raw : `${raw}/api/v1`;

export class AdminApiError extends Error {
  constructor(public status: number, public code: string, message: string, public traceId?: string, public details?: Record<string, unknown>) {
    super(message);
    this.name = 'AdminApiError';
  }
}

export type StaffRole = 'Admin' | 'Manager';
export interface StaffMe {
  id: string; username: string; displayName: string; email: string | null; role: StaffRole;
  mustChangePassword: boolean; totpEnabled: boolean; sessionExpiresAt: string;
}

type Handlers = { onUnauthenticated?: () => void; onPasswordChangeRequired?: () => void };
let handlers: Handlers = {};
/** StaffContext đăng ký cách xử lý 401/403 toàn cục (chuyển trang). */
export function setAdminApiHandlers(h: Handlers) { handlers = h; }

/** Gọi API admin. path bắt đầu bằng "/admin/...". Body là object ⇒ tự JSON; FormData ⇒ để nguyên. */
export async function adminFetch<T = unknown>(path: string, init: RequestInit & { json?: unknown; raw?: boolean } = {}): Promise<T> {
  const headers = new Headers(init.headers);
  headers.set('X-ViTale-Staff', '1');
  let body = init.body;
  if (init.json !== undefined) { headers.set('Content-Type', 'application/json'); body = JSON.stringify(init.json); }
  const res = await fetch(`${BASE}${path}`, { ...init, body, headers, credentials: 'include', cache: 'no-store' });

  if (!res.ok) {
    const err = await res.json().catch(() => ({} as Record<string, unknown>));
    const code = (err.errorCode as string) ?? 'UNKNOWN';
    const isAuthStep = path.startsWith('/admin/auth/login') || path.startsWith('/admin/auth/totp') || path.startsWith('/admin/auth/enroll');
    if (res.status === 401 && !isAuthStep) handlers.onUnauthenticated?.();
    if (res.status === 403 && code === 'PASSWORD_CHANGE_REQUIRED') handlers.onPasswordChangeRequired?.();
    throw new AdminApiError(res.status, code, (err.error as string) ?? res.statusText, err.traceId as string | undefined, err.details as Record<string, unknown> | undefined);
  }
  if (init.raw) return res as unknown as T;
  if (res.status === 204) return undefined as T;
  const ct = res.headers.get('content-type') ?? '';
  return (ct.includes('application/json') ? await res.json() : await res.text()) as T;
}

/** Câu tiếng Việt cho nhân viên (admin chỉ tiếng Việt — D12). Có mã tra cứu khi lỗi máy chủ. */
export function adminErrorText(err: unknown): string {
  if (!(err instanceof AdminApiError)) return 'Không kết nối được máy chủ.';
  const map: Record<string, string> = {
    INVALID_CREDENTIALS: 'Sai tên đăng nhập hoặc mật khẩu.',
    INVALID_2FA_CODE: 'Mã xác thực không đúng.',
    CHALLENGE_EXPIRED: 'Phiên đăng nhập đã quá hạn. Vui lòng nhập lại mật khẩu.',
    RATE_LIMIT_EXCEEDED: 'Thử quá nhiều lần. Vui lòng đợi một phút.',
    FORBIDDEN_ROLE: 'Tài khoản của bạn không có quyền làm việc này.',
    CSRF_HEADER_MISSING: 'Yêu cầu không hợp lệ. Hãy tải lại trang.',
    PASSWORD_TOO_WEAK: 'Mật khẩu mới phải từ 12 ký tự, không chứa tên đăng nhập và khác mật khẩu cũ.',
    WRONG_CURRENT_PASSWORD: 'Mật khẩu hiện tại không đúng.',
    VALIDATION_ERROR: 'Dữ liệu chưa hợp lệ.',
    NOT_FOUND: 'Không tìm thấy dữ liệu.',
    STORAGE_NOT_CONFIGURED: 'Chưa cấu hình kho lưu trữ R2.',
  };
  if (map[err.code]) return map[err.code];
  return err.status >= 500 ? `Lỗi máy chủ. Mã tra cứu: ${(err.traceId ?? '').replace(/^00-/, '').slice(0, 8).toUpperCase()}` : err.message || 'Có lỗi xảy ra.';
}
```
(Các task sau thêm mã vào `map` khi tạo mã lỗi mới.)

### 3.2 `context/StaffContext.tsx`
- State: `me: StaffMe | null`, `status: 'loading' | 'authenticated' | 'anonymous'`.
- `refresh()`: `adminFetch<StaffMe>('/admin/auth/me')` → authenticated; lỗi 401 → anonymous.
- `logout()`: `adminFetch('/admin/auth/logout', { method: 'POST' })` (bỏ qua lỗi) → `me=null` → `router.replace('/admin/login')`.
- `useEffect` mount: `setAdminApiHandlers({ onUnauthenticated: () => router.replace('/admin/login?expired=1'), onPasswordChangeRequired: () => router.replace('/admin/account?force=1') })`; nếu `pathname !== '/admin/login'` gọi `refresh()`.
- Export `useStaff()`.

### 3.3 `adminNav.ts` — một nguồn sự thật cho menu & quyền
```ts
import type { StaffRole } from '@/lib/adminApi';
export interface AdminNavItem { href: string; label: string; icon: string; roles: StaffRole[] }
export const ADMIN_NAV: AdminNavItem[] = [
  { href: '/admin/dashboard',   label: 'Tổng quan',          icon: 'LayoutDashboard', roles: ['Admin', 'Manager'] },
  { href: '/admin/products',    label: 'Sản phẩm',           icon: 'Package',         roles: ['Manager'] },
  { href: '/admin/characters',  label: 'Model 3D',           icon: 'Box',             roles: ['Manager'] },
  { href: '/admin/tokens',      label: 'Mã QR búp bê',       icon: 'QrCode',          roles: ['Manager'] },
  { href: '/admin/regions',     label: 'Khu vực',            icon: 'Map',             roles: ['Manager'] },
  { href: '/admin/checkpoints', label: 'Điểm check-in',      icon: 'MapPin',          roles: ['Manager'] },
  { href: '/admin/accounts',    label: 'Người dùng',         icon: 'Users',           roles: ['Admin'] },
  { href: '/admin/account',     label: 'Tài khoản của tôi',  icon: 'UserCog',         roles: ['Admin', 'Manager'] },
];
/** Trang mặc định sau đăng nhập. */
export const HOME_BY_ROLE: Record<StaffRole, string> = { Admin: '/admin/dashboard', Manager: '/admin/dashboard' };
/** Role được vào đường dẫn; trả null nếu đường dẫn không cần kiểm (login). Khớp tiền tố dài nhất. */
export function rolesForPath(pathname: string): StaffRole[] | null {
  if (pathname === '/admin/login') return null;
  const match = [...ADMIN_NAV].sort((a, b) => b.href.length - a.href.length).find(i => pathname === i.href || pathname.startsWith(i.href + '/'));
  return match ? match.roles : ['Admin', 'Manager'];
}
```
LƯU Ý `/admin/account` vs `/admin/accounts`: so khớp `pathname === href || startsWith(href + '/')` — không dùng `startsWith(href)` trần (sẽ nhầm). Test bắt buộc ở mục 4.
Các task sau (V09, V14, V16, V17) THÊM dòng vào `ADMIN_NAV` — không tạo nơi cấu hình thứ hai.

### 3.4 Layout + Shell + Guard
- `app/admin/layout.tsx` (server, KHÔNG `'use client'`):
```tsx
import type { Metadata } from 'next';
import AdminShell from '@/components/admin/AdminShell';
export const metadata: Metadata = { title: 'ViTale — Quản trị', robots: { index: false, follow: false } };
export default function AdminLayout({ children }: { children: React.ReactNode }) {
  return <AdminShell>{children}</AdminShell>;
}
```
- `AdminShell.tsx` (`'use client'`): `<StaffProvider><AdminGuard>…khung cũ (sidebar + header + main)…</AdminGuard></StaffProvider>`; trang login không có sidebar/header (giữ logic `isLoginPage`).
- `AdminGuard.tsx` (GHI ĐÈ): login page ⇒ render children. `status==='loading'` ⇒ spinner. `anonymous` ⇒ `router.replace('/admin/login?next=' + encodeURIComponent(pathname))`, render spinner.
  `me.mustChangePassword && pathname !== '/admin/account'` ⇒ `router.replace('/admin/account?force=1')`. Còn lại ⇒ `<RoleGate>{children}</RoleGate>`.
- `RoleGate.tsx`: `const roles = rolesForPath(pathname)`; `me.role` không thuộc ⇒ khung trắng bo góc giữa trang: icon khoá, "Bạn không có quyền xem trang này", dòng phụ "Trang này dành cho vai trò: Quản lý kinh doanh" (Manager) / "Quản trị kỹ thuật" (Admin), nút "Về trang tổng quan".
- `AdminSidebar.tsx`: lọc `ADMIN_NAV` theo `me.role`; khối "User panel" hiện `me.displayName` + nhãn role ("Quản trị kỹ thuật" / "Quản lý kinh doanh"), chữ viết tắt từ displayName; nút Đăng xuất gọi `logout()` của context. Xoá mọi `localStorage`/`document.cookie`.
- `AdminHeader.tsx`: bỏ ô Search giả (không có chức năng — YAGNI) và chữ "Admin" cứng; hiện `me.displayName` + đồng hồ đếm "Phiên hết hạn lúc HH:mm" từ `me.sessionExpiresAt`.
- `app/admin/page.tsx`: `useStaff()`; authenticated ⇒ `router.replace(HOME_BY_ROLE[me.role])`.

### 3.5 Trang đăng nhập (GHI ĐÈ `app/admin/login/page.tsx`)
State máy: `'credentials' | 'totp' | 'enroll' | 'recovery'`.
- **Giao diện**: nền `bg-giay-do` (màu nền site, KHÔNG nền đen/neon cũ `#0a0f14`, `#b2f822`); thẻ giữa trang `max-w-[420px] w-full rounded-2xl bg-white/80 backdrop-blur-md border border-hong-phan/50 shadow-[0_20px_60px_-20px_rgba(184,58,114,0.25)] p-8`;
  logo `/brand/vitale-mark.png` 48×48 + tiêu đề `font-heading text-2xl text-muc` "ViTale — Quản trị"; dòng phụ `text-chu-phu text-sm`.
  Input: `h-12 rounded-xl border border-stone-200 bg-white px-4 focus:outline-none focus:ring-2 focus:ring-hong-sen/40`, label luôn hiện (không chỉ placeholder).
  Nút chính: `h-12 w-full rounded-full bg-hong-sen text-white font-semibold disabled:opacity-60`. Lỗi: hộp `bg-red-50 text-do-son border border-red-200 rounded-xl p-3 text-sm` có `role="alert"`.
  Có `?expired=1` ⇒ hộp thông tin vàng nhạt "Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại."
- **credentials**: ô "Tên đăng nhập" (`autoComplete="username"`, KHÔNG placeholder "admin"), "Mật khẩu" (`autoComplete="current-password"`, nút hiện/ẩn mật khẩu có `aria-label`).
  Submit: `adminFetch('/admin/auth/login', { method: 'POST', json: { username, password } })` → lưu `challengeId`, chuyển bước theo `step`.
  Xoá mật khẩu khỏi state ngay sau khi gửi (dù thành công hay lỗi).
- **totp**: ô 6 số `inputMode="numeric" autoComplete="one-time-code" maxLength={11}` (cho phép nhập mã khôi phục), tự gửi khi đủ 6 chữ số. Link "Dùng mã khôi phục" chỉ đổi nhãn/placeholder thành "XXXXX-XXXXX".
  Gửi `adminFetch('/admin/auth/totp', …)` → `StaffMe` → `finish(me)`.
  Lỗi `CHALLENGE_EXPIRED` ⇒ quay về bước credentials.
- **enroll**: hướng dẫn 3 bước có đánh số (đây là quy trình thật): 1) cài app Google Authenticator/Authy/1Password, 2) quét mã QR, 3) nhập 6 số.
  QR: `import { QRCodeSVG } from 'qrcode.react'` — `<QRCodeSVG value={otpauthUri} size={196} includeMargin />` trong khung trắng; dưới QR là `secret` chia nhóm 4 ký tự + nút "Sao chép" (`navigator.clipboard.writeText`).
  Gửi `/admin/auth/enroll` → `{ me, recoveryCodes }` → bước `recovery`.
- **recovery**: lưới 2 cột 10 mã `font-mono`; nút "Sao chép tất cả", "Tải file .txt" (Blob `vitale-ma-khoi-phuc.txt`); checkbox "Tôi đã cất các mã này ở nơi an toàn" — bắt buộc tick mới bật nút "Tiếp tục" → `finish(me)`.
  Cảnh báo: "Mỗi mã chỉ dùng được một lần. Đây là lần duy nhất các mã được hiển thị."
- `finish(me)`: `refresh()` của context; `me.mustChangePassword` ⇒ `/admin/account?force=1`; có `?next=` hợp lệ (bắt đầu bằng `/admin/` và không chứa `//`) ⇒ tới đó; ngược lại `HOME_BY_ROLE[me.role]`.
- Mọi lỗi hiển thị `adminErrorText(err)`.

### 3.6 Trang `/admin/account`
3 khối (thẻ trắng bo góc như các trang admin hiện có):
1. **Đổi mật khẩu** — mật khẩu hiện tại / mới / nhập lại; kiểm phía client: ≥ 12 ký tự, khớp nhau; gửi `/admin/auth/change-password`; thành công ⇒ thông báo xanh + `refresh()`.
   `?force=1` ⇒ banner vàng "Bạn cần đổi mật khẩu trước khi tiếp tục" và ẩn 2 khối dưới.
2. **Phiên đăng nhập** — bảng từ GET `/admin/auth/sessions`: thiết bị (rút gọn user agent: trình duyệt + hệ điều hành bằng regex đơn giản), IP, đăng nhập lúc, hoạt động lúc; phiên hiện tại có nhãn "Phiên này"; nút "Đăng xuất phiên" (DELETE) cho phiên khác.
3. **Mã khôi phục 2FA** — nút "Tạo bộ mã mới" mở form nhập mã 6 số → POST `/admin/auth/recovery-codes` → hiện 10 mã như bước recovery.

### 3.7 Thay cách gọi API ở các trang cũ (cơ học)
Mỗi file: xoá `getHeaders()`/`localStorage`, thay
`fetch(\`${process.env.NEXT_PUBLIC_API_URL}/admin/xyz\`, { method, headers: {...getHeaders(), 'Content-Type': 'application/json'}, body: JSON.stringify(data) })` + `res.json()`
bằng `adminFetch('/admin/xyz', { method, json: data })`. Kiểm tra `res.ok` cũ ⇒ chuyển sang `try/catch` với `adminErrorText`.
`FileDropzone` / `useR2Upload`: request lấy presigned URL dùng `adminFetch`; PUT lên R2 vẫn dùng `fetch` thường (KHÔNG gửi cookie/header admin sang R2).
`accounts/page.tsx`: endpoint `/admin/accounts…` → `/admin/users…` (V05 đổi route).
`dashboard/page.tsx`: Manager gọi 3 API cũ (products, characters, dolls); Admin chỉ gọi `/admin/users?pageSize=1` và ẩn các thẻ thống kê không thuộc quyền (V17 làm lại đầy đủ).

## 4. Test
`adminApi.test.ts` (mock fetch):
- gửi đúng `credentials: 'include'` và header `X-ViTale-Staff: 1`; KHÔNG có `Authorization`.
- 401 ở `/admin/products` gọi `onUnauthenticated`; 401 ở `/admin/auth/login` KHÔNG gọi.
- 403 `PASSWORD_CHANGE_REQUIRED` gọi `onPasswordChangeRequired`.
- 204 trả `undefined`; `adminErrorText` lỗi 500 có mã 8 ký tự.
`adminNav.test.ts`:
- `rolesForPath('/admin/accounts')` = `['Admin']`; `rolesForPath('/admin/account')` = `['Admin','Manager']`; `rolesForPath('/admin/products/abc')` = `['Manager']`; `rolesForPath('/admin/login')` = null.

## 5. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `cd frontend && npx tsc --noEmit && npm run lint && npm test -- adminApi adminNav && npm run build` | PASS |
| `grep -rn "vitale_admin_token\|admin_session\|Authorization" src/app/admin src/components/admin src/hooks` | rỗng |
| `test -e src/middleware.ts && echo CON \|\| echo DA_XOA` | `DA_XOA` |
| Thủ công: `/admin/login` với `admin` / mật khẩu cũ | bước enroll có QR; quét bằng app; nhập mã; thấy 10 mã; tick → bị đưa tới đổi mật khẩu; đổi xong → dashboard |
| DevTools → Application → Cookies (domain API) | có `vitale_staff`, cột HttpOnly ✓, Path `/api/v1/admin`; Local Storage KHÔNG có khoá admin |
| Đăng nhập `manager` → mở `/admin/accounts` | màn "không có quyền", Network không có request `/admin/users` |
| Đăng nhập `admin` → menu | chỉ Tổng quan, Người dùng, Tài khoản của tôi |
| Xem nguồn trang `/admin/login` | có `<meta name="robots" content="noindex, nofollow">` |

## 6. Commit
`feat(admin-web): V06 đăng nhập 2 bước + 2FA, phiên cookie HttpOnly, menu & trang theo role, trang tài khoản`

## 7. Bẫy thường gặp
- `layout.tsx` có `'use client'` thì không export được `metadata` — phải tách Shell.
- Dev: frontend `localhost:3000`, API `localhost:5000` cùng site ⇒ SameSite=Lax chạy. Nếu dùng IP LAN (`192.168…`) cho frontend còn API `localhost` ⇒ khác site, cookie không gửi — dùng cùng một host.
- `QRCodeSVG` đã có trong deps (`qrcode.react`), không thêm thư viện.
- Không tự thêm "ghi nhớ đăng nhập", "quên mật khẩu" cho nhân viên (Admin đặt lại hộ — V15/V16).
