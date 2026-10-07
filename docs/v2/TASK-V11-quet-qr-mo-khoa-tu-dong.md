# TASK-V11 — Frontend: quét QR → mở thẳng model 3D; chưa đăng nhập thì đăng nhập xong TỰ mở khoá

| Mục | Giá trị |
|---|---|
| Giai đoạn | 2 |
| Phụ thuộc | V10, V02 |
| Effort | H |
| Xử lý | D6, N-14 |

## 1. Hành trình phải chạy được (kịch bản nghiệm thu)
| # | Bắt đầu | Hành động | Kết quả |
|---|---|---|---|
| A | Đã đăng nhập | Camera điện thoại quét thiệp | Mở `/scan` → màn "Đang mở khoá…" ≤ 2 s → hiệu ứng "Đã mở khoá {tên}" → tự vào `/?screen=assistant` với búp bê đó |
| B | Chưa đăng nhập | Quét | `/scan` → chuyển `/?screen=auth&reason=claim`, có dải thông báo "Đăng nhập hoặc tạo tài khoản để mở khoá búp bê của bạn" → đăng nhập email/mật khẩu → TỰ mở khoá → vào Trợ lý 3D (không qua màn Hồ sơ) |
| C | Chưa đăng nhập | Quét → "Tiếp tục với Google" | Sau OAuth quay về → TỰ mở khoá → Trợ lý 3D |
| D | Chưa có tài khoản | Quét → Đăng ký → mở email xác minh **trên cùng trình duyệt** → đăng nhập | TỰ mở khoá (mã chờ giữ 24 h) |
| E | Đã đăng nhập | Quét lại thiệp của mình | Thông báo "Búp bê này đã có trong bộ sưu tập của bạn" → vẫn vào Trợ lý 3D với búp bê đó |
| F | Đã đăng nhập | Quét thiệp của người khác / mã thu hồi / mã hỏng | Trang `/scan` hiện câu đơn giản (V02 `errors.*`) + nút "Liên hệ ViTale" (→ `/?screen=contact&topic=account`) + "Về trang chủ"; mã chờ bị xoá |
| G | Bất kỳ | Mất mạng giữa chừng | Thông báo `errors.network` + nút "Thử lại"; mã chờ GIỮ lại |
| H | Bất kỳ | Trong web, màn Trợ lý 3D bấm "Quét QR" (máy quét trong app) | Đọc được cả QR dạng URL mới lẫn chuỗi `VID-…` cũ, xử lý như A/E/F |

Giới hạn đã chấp nhận (ponytail): xác minh email trên **thiết bị khác** thì mã chờ không đi theo — khách quét lại thiệp. Ghi chú này vào `V11` báo cáo, không làm thêm backend.

## 2. Phạm vi file
TẠO
- `frontend/src/lib/pendingClaim.ts` (+ `__tests__/pendingClaim.test.ts`)
- `frontend/src/app/scan/page.tsx`, `frontend/src/app/scan/ScanClient.tsx`
- `frontend/src/components/dolls/PendingClaimRunner.tsx`
- `frontend/src/components/dolls/UnlockCelebration.tsx`
SỬA
- `frontend/src/app/layout.tsx` (gắn `PendingClaimRunner` bên trong `AuthProvider`)
- `frontend/src/components/Canvas.tsx`: (1) sau đăng nhập thành công KHÔNG `setActiveScreen('profile')` nếu `hasPendingClaim()`; (2) màn auth hiện dải thông báo khi `?reason=claim` hoặc có mã chờ; (3) `QRScanner.onScanSuccess` dùng `parseClaimInput` + `claimAndGo` (bỏ code V10 tạm)
- `frontend/src/app/auth/callback/page.tsx`: sau `refreshProfile()` nếu `hasPendingClaim()` ⇒ `router.push('/scan?resume=1')` thay vì `/`
- `frontend/src/lib/locales/vi.ts`, `en.ts` (nhóm `scan`)

## 3. Các bước

### 3.1 `lib/pendingClaim.ts`
```ts
const KEY = 'vitale:pendingClaim';
const TTL_MS = 24 * 60 * 60 * 1000;
const TOKEN_RE = /^VID-[0-9A-Z-]{8,120}$/;

/** Lấy mã từ: URL đầy đủ (…/scan#t=VID-…, …/scan?t=VID-…), chuỗi "t=VID-…", hoặc mã thô. Trả null nếu không giống mã. */
export function parseClaimInput(input: string | null | undefined): string | null {
  if (!input) return null;
  let s = input.trim();
  try {
    if (/^https?:\/\//i.test(s)) {
      const u = new URL(s);
      s = new URLSearchParams(u.hash.replace(/^#/, '')).get('t') ?? u.searchParams.get('t') ?? '';
    } else if (s.startsWith('#') || s.startsWith('t=')) {
      s = new URLSearchParams(s.replace(/^#/, '')).get('t') ?? '';
    }
  } catch { return null; }
  s = decodeURIComponent(s).trim().toUpperCase();
  return TOKEN_RE.test(s) ? s : null;
}

export function savePendingClaim(token: string): void {
  try { localStorage.setItem(KEY, JSON.stringify({ token, savedAt: Date.now() })); } catch { /* chế độ riêng tư */ }
}
export function getPendingClaim(): string | null {
  try {
    const raw = localStorage.getItem(KEY);
    if (!raw) return null;
    const v = JSON.parse(raw) as { token?: string; savedAt?: number };
    if (!v.token || !v.savedAt || Date.now() - v.savedAt > TTL_MS) { localStorage.removeItem(KEY); return null; }
    return v.token;
  } catch { return null; }
}
export function hasPendingClaim(): boolean { return getPendingClaim() !== null; }
export function clearPendingClaim(): void { try { localStorage.removeItem(KEY); } catch { /* ignore */ } }

/** Mã lỗi mà thử lại cũng vô ích ⇒ xoá mã chờ. */
export const TERMINAL_CLAIM_ERRORS = new Set(['TOKEN_INVALID', 'TOKEN_CLAIMED_BY_OTHER', 'TOKEN_REVOKED', 'TOKEN_EXPIRED']);
```
Kiểm tra lại regex với token thật: mở `TokenService.cs` xem định dạng (`VID-` + nhóm Crockford cách nhau `-`) và chuỗi demo `VID-DEV`; nếu `VID-DEV` không khớp `{8,120}` thì regex vẫn đúng ý (mã demo không in QR). Nếu định dạng thật khác ⇒ DỪNG, ghi FINDINGS.

### 3.2 Hàm dùng chung `claimAndGo` (đặt trong `PendingClaimRunner.tsx`, export)
```ts
export type ClaimOutcome =
  | { kind: 'ok'; alreadyOwned: boolean; doll: OwnedDoll; bonusXp: number }
  | { kind: 'login' }
  | { kind: 'error'; err: unknown; terminal: boolean };

export async function claimToken(token: string): Promise<ClaimOutcome> {
  try {
    const r = await dollsApi.claim(token);
    clearPendingClaim();
    return { kind: 'ok', alreadyOwned: r.alreadyOwned, doll: r.doll, bonusXp: r.retroactiveBonusXp };
  } catch (err) {
    if (err instanceof ApiError && (err.code === 'LOGIN_REQUIRED' || err.status === 401)) { savePendingClaim(token); return { kind: 'login' }; }
    const terminal = err instanceof ApiError && !!err.code && TERMINAL_CLAIM_ERRORS.has(err.code);
    if (terminal) clearPendingClaim();
    else if (!(err instanceof ApiError) || err.status >= 500) reportClientError({ message: `claim failed: ${String(err)}`, traceId: (err as ApiError)?.traceId });
    return { kind: 'error', err, terminal };
  }
}
```
Điều hướng tới Trợ lý 3D: `window.location.assign('/?screen=assistant&unlocked=' + encodeURIComponent(doll.productId))` (dùng full navigation để `CanvasWrapper` đọc lại `?screen=` — đúng cơ chế hiện có).

### 3.3 Trang `/scan`
- `app/scan/page.tsx` (server): `export const metadata = { robots: { index: false, follow: false }, title: 'ViTale' }`; render `<Suspense><ScanClient /></Suspense>`.
- `ScanClient.tsx` (`'use client'`), máy trạng thái `'reading' | 'claiming' | 'success' | 'error' | 'empty'`:
  1. Mount: `token = parseClaimInput(window.location.href) ?? (search.get('resume') ? getPendingClaim() : null) ?? getPendingClaim()`.
     Ngay lập tức `history.replaceState(null, '', '/scan')` (xoá mã khỏi thanh địa chỉ — tránh lộ khi chụp màn hình/chia sẻ).
     Không có mã ⇒ `'empty'`: "Không tìm thấy mã QR. Hãy quét lại thẻ trong hộp búp bê." + nút "Mở máy quét" (→ `/?screen=assistant&scan=1`).
  2. Đợi `useAuth().isLoading === false`. `!isAuthenticated` ⇒ `savePendingClaim(token)` ⇒ `window.location.assign('/?screen=auth&reason=claim')`.
  3. `'claiming'` ⇒ `claimToken(token)`:
     - ok ⇒ `'success'` hiện `UnlockCelebration` 1.600 ms (hoặc nút "Gặp {tên} ngay") rồi điều hướng (3.2). `alreadyOwned` ⇒ dòng chữ `scan.alreadyOwned`.
     - login ⇒ như bước 2.
     - error ⇒ `'error'`: tiêu đề `scan.errorTitle`, câu `userMessage(err, t)`, nút "Thử lại" (chỉ khi `!terminal`), "Liên hệ ViTale", "Về trang chủ".
- Bố cục: nền `bg-giay-do` + `AppBackground` (import component có sẵn), khối giữa `max-w-md` kính mờ (`bg-white/70 backdrop-blur-md rounded-3xl border border-white/60 shadow-[...] p-8 text-center`);
  logo; trạng thái `claiming` dùng `BrandLoader` có sẵn (kiểm props). Font tiêu đề `font-heading`. V19 sẽ chuẩn hoá class kính — ở đây viết class Tailwind trực tiếp.
- `UnlockCelebration`: ảnh bìa búp bê (`coverImageUrl`) tròn 160 px, vòng con dấu `HeritageStamp` (component có sẵn) "đóng" xuống (scale 1.15→1, 200 ms — đúng chuyển động đặc biệt của brief), tên búp bê (`nameVi` khi VI, `nameEn` khi EN), dòng `scan.unlocked`. Tôn trọng `prefers-reduced-motion`.

### 3.4 `PendingClaimRunner` (gắn toàn cục)
```tsx
export default function PendingClaimRunner() {
  const { isAuthenticated, isLoading } = useAuth();
  const running = useRef(false);
  useEffect(() => {
    if (isLoading || !isAuthenticated || running.current) return;
    if (window.location.pathname.startsWith('/scan') || window.location.pathname.startsWith('/admin')) return; // /scan tự xử lý
    const token = getPendingClaim();
    if (!token) return;
    running.current = true;
    window.location.assign('/scan?resume=1');   // dùng chung UI/luồng của trang /scan
  }, [isAuthenticated, isLoading]);
  return null;
}
```
Gắn vào `layout.tsx` ngay trong `<AuthProvider>` (cạnh children).

### 3.5 Canvas
- Đăng nhập thành công (khối `if (authMode === 'login')`): thay `setActiveScreen('profile');` bằng `if (!hasPendingClaim()) setActiveScreen('profile');` (Runner sẽ chuyển trang).
- Màn auth: đọc `new URLSearchParams(window.location.search).get('reason') === 'claim' || hasPendingClaim()` (trong `useEffect`, lưu state) ⇒ dải thông báo trên form: icon quà + `t.scan.loginToUnlock`.
  Sau ĐĂNG KÝ thành công mà có mã chờ ⇒ thêm câu `t.scan.verifyThenLogin` dưới thông báo đăng ký.
- `QRScanner.onScanSuccess(code)`: `const token = parseClaimInput(code); if (!token) { triggerToast(t.errors.TOKEN_INVALID); return; }` ⇒ `claimToken(token)` ⇒ ok: `window.location.assign('/?screen=assistant&unlocked=' + productId)`; login: `setActiveScreen('auth')`; error: `triggerToast(userMessage(err, t))`.
- Có `?scan=1` khi vào màn assistant ⇒ tự mở QRScanner (dùng cho nút "Mở máy quét" của `/scan`).

### 3.6 Bản dịch nhóm `scan`
| key | vi | en |
|---|---|---|
| `claiming` | Đang mở khoá búp bê của bạn… | Unlocking your doll… |
| `unlocked` | Đã mở khoá! Cùng trò chuyện với nàng nhé. | Unlocked! Come and say hello. |
| `alreadyOwned` | Búp bê này đã có trong bộ sưu tập của bạn. | This doll is already in your collection. |
| `meetNow` | Gặp {name} ngay | Meet {name} now |
| `loginToUnlock` | Đăng nhập hoặc tạo tài khoản để mở khoá búp bê của bạn. | Sign in or create an account to unlock your doll. |
| `verifyThenLogin` | Xác minh email rồi đăng nhập trên trình duyệt này — búp bê sẽ tự mở khoá. | Verify your email, then sign in on this browser — your doll will unlock automatically. |
| `errorTitle` | Chưa mở khoá được | We couldn't unlock this doll |
| `emptyTitle` | Không tìm thấy mã QR | No QR code found |
| `emptyBody` | Hãy quét lại thẻ câu chuyện trong hộp búp bê. | Please scan the story card inside your doll's box again. |
| `openScanner` | Mở máy quét | Open scanner |
| `contact` | Liên hệ ViTale | Contact ViTale |

## 4. Test
`pendingClaim.test.ts`:
- `parseClaimInput('https://vitale.vn/scan#t=VID-ABCD-EFGH-JKMN')` = `VID-ABCD-EFGH-JKMN`; dạng `?t=`; chữ thường ⇒ in hoa; `'hello'` ⇒ null; URL không có t ⇒ null; `#t=vid-…`.
- save → get trả mã; giả `Date.now` +25 h ⇒ null và khoá bị xoá; localStorage ném lỗi (mock) ⇒ không ném ra ngoài.
Thêm test component cho `ScanClient` (mock `dollsApi.claim`, `useAuth`):
- chưa đăng nhập ⇒ `savePendingClaim` gọi + `location.assign('/?screen=auth&reason=claim')`.
- 409 `TOKEN_CLAIMED_BY_OTHER` ⇒ hiện câu tiếng Việt/Anh đúng, mã chờ bị xoá, không có nút "Thử lại".
- `TypeError` mạng ⇒ có nút "Thử lại", mã chờ còn.
(Mock `window.location.assign` bằng `Object.defineProperty(window, 'location', { value: { ...window.location, assign: jest.fn(), href: '…' } })`.)

## 5. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| `cd frontend && npx tsc --noEmit && npm run lint && npm test -- pendingClaim ScanClient && npm run build` | PASS |
| Kịch bản A–H ở mục 1 (dev, QR sinh từ V09; dùng điện thoại cùng mạng LAN, `FrontendUrl` trỏ IP máy) | đúng bảng |
| Sau A: DevTools Network | URL `/scan` không còn `#t=`; request `client-logs` (nếu có) không chứa mã |
| `grep -rn "claim-doll" frontend/src` | rỗng |

## 6. Commit
`feat(web): V11 quét QR mở thẳng trang model 3D, tự mở khoá sau đăng nhập/đăng ký/Google/Facebook`

## 7. Bẫy thường gặp
- Đọc `window.location.hash` CHỈ trong `useEffect` (SSR không có `window`).
- Không lưu mã vào `sessionStorage` (OAuth/email xác minh có thể mở tab mới) — dùng `localStorage` có TTL.
- Không gọi claim 2 lần do React StrictMode chạy effect 2 lần ở dev: dùng `useRef` cờ đã chạy.
- `isAuthenticated` của AuthContext = `isRegistered` — khách ẩn danh là `false` ⇒ đúng ý.
