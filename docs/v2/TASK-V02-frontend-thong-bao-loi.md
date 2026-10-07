# TASK-V02 — Frontend: thông báo lỗi đơn giản, gửi log lỗi, trang lỗi/404, sửa tự làm mới phiên

| Mục | Giá trị |
|---|---|
| Giai đoạn | 0 |
| Phụ thuộc | V01 |
| Effort | M |
| Xử lý | D10, F-039 |

## 1. Mục tiêu (kiểm được)
1. Khách KHÔNG BAO GIỜ thấy chữ kỹ thuật/nguyên văn server. Mọi lỗi hiện câu ngắn theo ngôn ngữ + mã tra cứu 8 ký tự khi là lỗi máy chủ.
2. Lỗi JS không bắt được (`window.onerror`, `unhandledrejection`, React error boundary) gửi về `POST /api/v1/client-logs`.
3. Có `app/error.tsx`, `app/global-error.tsx`, `app/not-found.tsx` song ngữ, dùng font/màu site.
4. F-039: cookie `vitale_jwt` hết hạn ⇒ tự gọi `/auth/refresh` một lần, không bị "đăng xuất giả".

## 2. Phạm vi file
TẠO: `frontend/src/lib/userError.ts`, `frontend/src/lib/clientLog.ts`, `frontend/src/components/site/ClientErrorReporter.tsx`,
`frontend/src/app/error.tsx`, `frontend/src/app/global-error.tsx`, `frontend/src/app/not-found.tsx`,
`frontend/src/lib/__tests__/userError.test.ts`, `frontend/src/lib/__tests__/clientLog.test.ts`
SỬA: `frontend/src/lib/api.ts` (ApiError thêm `traceId`, đọc `X-Trace-Id`), `frontend/src/lib/locales/vi.ts`, `frontend/src/lib/locales/en.ts`
(thêm nhóm `errors`), `frontend/src/app/layout.tsx` (gắn `ClientErrorReporter`), `frontend/src/context/AuthContext.tsx` (F-039),
`frontend/src/components/Canvas.tsx` (CHỈ 3 chỗ dòng ~204, ~245, ~993), `frontend/src/components/PassportView.tsx` (CHỈ chỗ ~181, ~250),
`frontend/src/app/auth/facebook/callback/page.tsx` (dòng ~42), `frontend/src/components/ErrorBoundary.tsx` (gọi `reportClientError` trong `componentDidCatch`).

## 3. Các bước

### 3.1 `ApiError` mang `traceId` (api.ts)
```ts
export class ApiError extends Error {
  constructor(public status: number, message: string, public code?: string, public traceId?: string, public details?: Record<string, unknown>) {
    super(message);
    this.name = 'ApiError';
  }
}
```
Trong `request<T>` khi `!res.ok`:
```ts
const err = await res.json().catch(() => ({} as Record<string, unknown>));
throw new ApiError(
  res.status,
  (err.error as string) ?? (err.errorMessage as string) ?? 'Request failed',
  (err.errorCode as string) ?? undefined,
  (err.traceId as string) ?? res.headers.get('X-Trace-Id') ?? undefined,
  (err.details as Record<string, unknown>) ?? undefined,
);
```
Export thêm `export { BASE_URL as API_BASE_URL };` (dùng cho clientLog).

### 3.2 Bản dịch nhóm `errors` (vi.ts trước, en.ts theo kiểu `Messages`)
Thêm khối `errors` ở cấp cao nhất. Danh sách key BẮT BUỘC (đúng tên mã lỗi trong 01-CONTRACTS, viết y nguyên chữ hoa):
| key | vi | en |
|---|---|---|
| `generic` | Có lỗi xảy ra. Vui lòng thử lại. | Something went wrong. Please try again. |
| `withTrace` | Có lỗi xảy ra. Mã tra cứu: {code} | Something went wrong. Reference: {code} |
| `network` | Không kết nối được. Kiểm tra mạng và thử lại. | Can't connect. Check your connection and try again. |
| `VALIDATION_ERROR` | Thông tin chưa hợp lệ, vui lòng kiểm tra lại. | Some details aren't valid. Please check and try again. |
| `UNAUTHORIZED` | Vui lòng đăng nhập để tiếp tục. | Please sign in to continue. |
| `LOGIN_REQUIRED` | Vui lòng đăng nhập để mở khoá búp bê. | Please sign in to unlock your doll. |
| `RATE_LIMIT_EXCEEDED` | Bạn thao tác hơi nhanh. Đợi một chút rồi thử lại nhé. | You're going a bit fast. Wait a moment and try again. |
| `NOT_FOUND` | Không tìm thấy nội dung này. | We couldn't find that. |
| `TOKEN_INVALID` | Mã QR không hợp lệ. | This QR code isn't valid. |
| `TOKEN_CLAIMED_BY_OTHER` | Mã QR này đã được tài khoản khác sử dụng. | This QR code is already linked to another account. |
| `TOKEN_REVOKED` | Mã QR này đã bị vô hiệu. Hãy liên hệ ViTale. | This QR code is no longer active. Please contact ViTale. |
| `TOKEN_EXPIRED` | Mã QR này đã hết hạn. Hãy liên hệ ViTale. | This QR code has expired. Please contact ViTale. |
| `DOLL_NOT_READY` | Búp bê này đang được chuẩn bị. Vui lòng thử lại sau. | This doll isn't ready yet. Please try again later. |
| `DOLL_NOT_OWNED` | Bạn chưa sở hữu búp bê này. | You don't own this doll yet. |
| `GPS_INACCURATE` | Vị trí chưa đủ chính xác. Hãy ra chỗ thoáng và thử lại. | Your location isn't precise enough. Step outside and try again. |
| `OUT_OF_RANGE` | Bạn đang ở cách điểm này khoảng {distance} m. Lại gần hơn nhé. | You're about {distance} m away. Move a little closer. |
| `MOVING_TOO_FAST` | Vị trí thay đổi quá nhanh. Vui lòng thử lại sau. | Your location changed too quickly. Please try again later. |
| `ALREADY_COMPLETED` | Bạn đã nhận đủ phần thưởng ở đây. | You've already collected everything here. |
| `NO_XP_AVAILABLE` | Bạn đã check-in ở đây rồi. | You've already checked in here. |
| `INVALID_COORDS` | Không đọc được vị trí của bạn. | We couldn't read your location. |
| `AI_SERVICE_UNAVAILABLE` | Nàng Tấm đang nghỉ một chút. Thử lại sau nhé. | Nàng Tấm is taking a short break. Please try again soon. |
| `INTERNAL_ERROR` | Có lỗi xảy ra. Mã tra cứu: {code} | Something went wrong. Reference: {code} |
| `notFoundTitle` | Không tìm thấy trang | Page not found |
| `notFoundBody` | Trang bạn tìm không tồn tại hoặc đã được chuyển đi. | The page you're looking for doesn't exist or has moved. |
| `backHome` | Về trang chủ | Back to home |
| `tryAgain` | Thử lại | Try again |
| `crashTitle` | Trang gặp sự cố | This page ran into a problem |
Xoá `ui.errorWithMessage` ở cả 2 file SAU KHI thay hết chỗ dùng (grep phải rỗng).

### 3.3 `lib/userError.ts` (TẠO)
```ts
import { ApiError } from './api';
import type { Messages } from './locales/vi'; // dùng đúng tên kiểu đang export ở vi.ts (kiểm bằng grep "export type")
import { format } from './i18n';

type ErrorKey = keyof Messages['errors'];

/** Mã tra cứu ngắn cho khách đọc qua điện thoại: 8 ký tự hex đầu của trace id (bỏ tiền tố "00-"). */
export function shortTrace(traceId?: string): string | undefined {
  if (!traceId) return undefined;
  const core = traceId.startsWith('00-') ? traceId.slice(3) : traceId;
  return core.replace(/[^a-zA-Z0-9]/g, '').slice(0, 8).toUpperCase() || undefined;
}

/** Câu thông báo an toàn cho khách. KHÔNG BAO GIỜ trả err.message. */
export function userMessage(err: unknown, t: Messages): string {
  const e = t.errors;
  if (err instanceof ApiError) {
    if (err.code === 'OUT_OF_RANGE') {
      const d = Number((err.details as { distanceMeters?: number } | undefined)?.distanceMeters);
      return Number.isFinite(d) ? format(e.OUT_OF_RANGE, { distance: Math.round(d) }) : e.generic;
    }
    if (err.code && err.code in e && err.code !== 'INTERNAL_ERROR') return e[err.code as ErrorKey] as string;
    const code = shortTrace(err.traceId);
    return err.status >= 500 && code ? format(e.withTrace, { code }) : e.generic;
  }
  if (err instanceof TypeError) return e.network; // fetch lỗi mạng ném TypeError
  return e.generic;
}
```

### 3.4 `lib/clientLog.ts` (TẠO)
```ts
import { API_BASE_URL } from './api';

const MAX_PER_PAGE = 10;
let sent = 0;
const seen = new Set<string>();

/** Gửi lỗi về server. Không bao giờ ném. Bỏ query + hash khỏi URL (hash /scan chứa mã QR). */
export function reportClientError(input: { message: string; stack?: string; traceId?: string; errorCode?: string; level?: 'error' | 'warning' }): void {
  try {
    if (typeof window === 'undefined' || sent >= MAX_PER_PAGE) return;
    const key = `${input.message}|${input.stack?.slice(0, 200) ?? ''}`;
    if (seen.has(key)) return;
    seen.add(key);
    sent++;
    const body = JSON.stringify({
      level: input.level ?? 'error',
      message: input.message.slice(0, 2000),
      stack: input.stack?.slice(0, 8000),
      url: window.location.origin + window.location.pathname,
      traceId: input.traceId,
      errorCode: input.errorCode,
    });
    fetch(`${API_BASE_URL}/client-logs`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body, keepalive: true, credentials: 'include' })
      .catch(() => {});
  } catch { /* nuốt lỗi — log hỏng không được làm hỏng trang */ }
}

/** Chỉ dùng cho test. */
export function __resetClientLogForTest() { sent = 0; seen.clear(); }
```
Quy tắc gọi: lỗi API **5xx** hoặc lỗi không phải ApiError → gọi `reportClientError`; lỗi 4xx nghiệp vụ (mã QR sai, ngoài bán kính) KHÔNG gửi.

### 3.5 `ClientErrorReporter.tsx` (TẠO, `'use client'`)
`useEffect` đăng ký `window.addEventListener('error', …)` và `('unhandledrejection', …)`, gọi `reportClientError({ message, stack })`;
cleanup gỡ listener. Render `null`. Gắn vào `layout.tsx` bên trong `<body>` (trước `{children}`), ngoài mọi Provider cũng được.

### 3.6 Trang lỗi
- `app/error.tsx` (`'use client'`, props `{ error, reset }`): `useEffect(() => reportClientError({ message: error.message, stack: error.stack }), [error])`.
  Dùng `useLanguage()` + `getTranslation`. Hiển thị `t.errors.crashTitle`, `t.errors.generic`, nút `t.errors.tryAgain` (gọi `reset()`) và link `t.errors.backHome` → `/`.
  Nếu `error.digest` có: hiện dòng nhỏ `format(t.errors.withTrace, { code: error.digest.slice(0, 8).toUpperCase() })`.
- `app/global-error.tsx`: thay cả root layout ⇒ KHÔNG có provider. Tự render `<html><body>`; đọc ngôn ngữ bằng
  `typeof window !== 'undefined' && localStorage.getItem('vitale_language') === 'vi' ? 'vi' : 'en'` bọc try/catch; dùng `tr(lang)`.
  Style inline tối thiểu (nền `#F5F3EF`, chữ `#2B2723`, nút nền `#B83A72` chữ trắng).
- `app/not-found.tsx`: server component được; nhưng ngôn ngữ nằm ở localStorage ⇒ làm client component nhỏ dùng `useLanguage()`.
  Nội dung: `notFoundTitle`, `notFoundBody`, nút `backHome`. Class dùng token hiện có (`text-muc`, `bg-hong-sen`, `font-heading`…).
  V19 sẽ đổi sang kính mờ — ở đây chỉ cần gọn, đúng màu.

### 3.7 Thay các chỗ hiện lỗi thô (CHỈ những dòng liệt kê ở mục 2)
- Canvas ~204, ~245: `getErrorMessage(err) || t.profile_alt.authError` → `userMessage(err, t)`.
- Canvas ~993 (QRScanner): `format(t.ui.errorWithMessage, { message: getErrorMessage(e) })` → `userMessage(e, t)`; thêm
  `if (!(e instanceof ApiError) || e.status >= 500) reportClientError({ message: String(e), traceId: (e as ApiError).traceId });`
- PassportView ~181: `setFetchError(userMessage(caught, dict))` (đọc file để biết biến dictionary tên gì — `dict` hay `t`).
- PassportView ~250: giữ nhánh `err.code` cũ nhưng nhánh mặc định đổi thành `userMessage(caught, …)`; KHÔNG dùng `err.message`.
  (V18 sẽ viết lại khối này; ở đây chỉ chặn lộ chữ server.)
- facebook callback ~42: thay `setServerMsg(e.message)` bằng thông báo `t.errors.generic` (giữ nguyên biến state).
- Bỏ import `getErrorMessage` khỏi file nào không còn dùng. **Không đụng** `src/app/admin/**` (admin là nội bộ — V06 lo).

### 3.8 F-039 (AuthContext.refreshProfile)
Sau khi `res.ok`, đọc `data`; nếu `data.isRegistered === false` VÀ chưa thử refresh trong lần gọi này:
```ts
if (data.isRegistered === false && !triedRefresh) {
  triedRefresh = true;
  if (await refreshSession()) {
    const again = await fetchProfile();
    if (again.ok) data = await again.json();
  }
}
```
(`let triedRefresh = false` khai báo đầu hàm; đổi `const data` thành `let data`.) Refresh không có cookie ⇒ 401 vô hại, không vòng lặp.

## 4. Test
`userError.test.ts`:
- ApiError(409,'x','TOKEN_CLAIMED_BY_OTHER') → đúng câu VI và EN.
- ApiError(500,'Npgsql exception at …','INTERNAL_ERROR','00-4f2a9c1b8e…') → chứa `4F2A9C1B`, KHÔNG chứa `Npgsql`.
- ApiError(404,'x','OUT_OF_RANGE',undefined,{distanceMeters:412.4}) → chứa `412`.
- `new TypeError('Failed to fetch')` → `errors.network`.
- `new Error('boom')` → `errors.generic`.
- Mọi mã lỗi trong 01-CONTRACTS bảng A.1 mà khách có thể gặp (liệt kê ở 3.2) đều có key ở cả `vi` và `en`.
`clientLog.test.ts` (mock `global.fetch = jest.fn().mockResolvedValue({})`):
- gửi 1 lần → body không chứa `#` hay `?`, có `level`.
- gửi trùng message 2 lần → fetch gọi 1 lần.
- gửi 15 lỗi khác nhau → fetch gọi 10 lần.
- fetch reject → không ném.
Test `i18n.test.ts` có sẵn phải vẫn xanh (đủ key 2 bản, EN không chứa tiếng Việt — câu `AI_SERVICE_UNAVAILABLE` có tên riêng "Nàng Tấm": nếu test chặn, thêm "Nàng Tấm" vào danh sách tên riêng được phép của test, KHÔNG đổi câu).

## 5. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `cd frontend && npx tsc --noEmit` | 0 lỗi |
| `npm test -- userError clientLog i18n` | PASS |
| `npm run lint` | 0 error |
| `npm run build` | PASS |
| `grep -rn "errorWithMessage" src` | rỗng |
| `grep -rn "getErrorMessage" src --include=*.tsx \| grep -v "src/app/admin\|components/admin"` | rỗng |
| Thủ công: chạy dev, tắt backend, vào màn Hộ chiếu | thấy câu `errors.network`, không thấy "Failed to fetch" |
| Thủ công: mở `/khong-co-trang-nay` | trang 404 song ngữ |
| Thủ công F-039: đăng nhập, DevTools xoá cookie `vitale_jwt`, F5 | vẫn đăng nhập (Network có 1 POST `/auth/refresh` 200) |

## 6. Commit
`feat(web): V02 thông báo lỗi đơn giản theo mã, gửi log lỗi client, trang lỗi/404, sửa tự làm mới phiên (F-039)`

## 7. Bẫy thường gặp
- `Messages` có thể tên khác (vd `Translations`) — đọc `vi.ts`/`i18n.ts` để dùng đúng kiểu, không tạo kiểu mới.
- `global-error.tsx` không được import Provider/Context.
- Không gửi log trong vòng lặp render; chỉ trong effect/handler.
