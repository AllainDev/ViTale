# TASK-07 — Frontend: bỏ JWT khỏi localStorage + auto-refresh khi 401

| | |
|---|---|
| **Mức độ** | 🟠 HIGH (lỗ hổng XSS) |
| **Nhóm** | Auth |
| **Phụ thuộc** | TASK-06 (bắt buộc backend đã xong) |
| **Ước lượng** | 1.5 giờ |

---

## 1. Vấn đề

`frontend/src/lib/api.ts` dòng 5–8 ghi:

```ts
// OWASP A02 + A07: NEVER read JWT from localStorage.
```

nhưng **dòng 10 làm đúng điều đó**:

```ts
const token = typeof window !== 'undefined' ? localStorage.getItem('vitale_jwt') : null;
```

`AuthContext.tsx` dòng 89 **ghi JWT vào localStorage**. `Canvas.tsx` đọc lại ở dòng 134, 168 và ghi ở 195, 302.

⇒ Bất kỳ lỗ hổng XSS nào (thư viện npm bị chèn mã, quảng cáo, `dangerouslySetInnerHTML`) đều đọc được access token. Cookie `HttpOnly` sinh ra để chống đúng việc này, nhưng tác dụng bị vô hiệu hoàn toàn.

Thêm nữa: khi access token hết hạn (15 phút), frontend **không tự refresh** — người dùng bị 401 và bị đá về màn đăng nhập.

---

## 2. File bị ảnh hưởng

| File | Thay đổi |
|---|---|
| `frontend/src/lib/api.ts` | Bỏ đọc localStorage + thêm auto-refresh khi 401 |
| `frontend/src/context/AuthContext.tsx` | Bỏ `jwt`/`setJwt`/localStorage |
| `frontend/src/components/Canvas.tsx` | Bỏ 2 chỗ đọc + 2 chỗ ghi token |

---

## 3. Các bước thực hiện

### Bước 3.1 — `frontend/src/lib/api.ts`

**BEFORE** (dòng 1–39):
```ts
// Central API client — calls ViTale REST API
const _baseUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
const BASE_URL = _baseUrl.endsWith('/api/v1') ? _baseUrl : `${_baseUrl}/api/v1`;

// OWASP A02 + A07: NEVER read JWT from localStorage. Rely solely on the
// HttpOnly `vitale_jwt` cookie issued by the server — it is automatically
// attached by the browser via `credentials: 'include'`. No client-side
// token handling means no XSS token-theft attack surface.
async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const token = typeof window !== 'undefined' ? localStorage.getItem('vitale_jwt') : null;
  const authHeader: Record<string, string> = (token && token !== 'null' && token !== 'undefined')
    ? { 'Authorization': `Bearer ${token}` }
    : {};

  const headers: HeadersInit = {
    'Content-Type': 'application/json',
    ...authHeader,
    ...(init?.headers as Record<string, string> | undefined),
  };

  const res = await fetch(`${BASE_URL}${path}`, {
    ...init,
    credentials: 'include', // sends vitale_jwt + vitale_session HttpOnly cookies
    headers,
  });

  if (!res.ok) {
    const err = await res.json().catch(() => ({ error: res.statusText }));
    throw new ApiError(res.status, err.error ?? err.errorMessage ?? 'Request failed', err.errorCode);
  }
  return res.json();
}

export class ApiError extends Error {
  constructor(public status: number, message: string, public code?: string) {
    super(message);
    this.name = 'ApiError';
  }
}
```

**AFTER**:
```ts
// Central API client — calls ViTale REST API
const _baseUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
const BASE_URL = _baseUrl.endsWith('/api/v1') ? _baseUrl : `${_baseUrl}/api/v1`;

export class ApiError extends Error {
  constructor(public status: number, message: string, public code?: string) {
    super(message);
    this.name = 'ApiError';
  }
}

// OWASP A02 + A07: token KHÔNG BAO GIỜ chạm vào JavaScript.
// Access token nằm trong cookie HttpOnly `vitale_jwt`, refresh token nằm trong
// cookie HttpOnly `vitale_refresh_token`. Trình duyệt tự gửi kèm nhờ
// `credentials: 'include'`. Không có token phía client ⇒ XSS không trộm được gì.

/** Đảm bảo nhiều request 401 cùng lúc chỉ kích hoạt MỘT lần gọi refresh. */
let refreshInFlight: Promise<boolean> | null = null;

async function refreshSession(): Promise<boolean> {
  if (!refreshInFlight) {
    refreshInFlight = fetch(`${BASE_URL}/auth/refresh`, {
      method: 'POST',
      credentials: 'include',
    })
      .then((r) => r.ok)
      .catch(() => false)
      .finally(() => {
        // Nhả khoá ở tick sau để các caller đang chờ đọc được kết quả
        setTimeout(() => { refreshInFlight = null; }, 0);
      });
  }
  return refreshInFlight;
}

async function rawRequest(path: string, init?: RequestInit): Promise<Response> {
  const headers: HeadersInit = {
    'Content-Type': 'application/json',
    ...(init?.headers as Record<string, string> | undefined),
  };
  return fetch(`${BASE_URL}${path}`, {
    ...init,
    credentials: 'include', // gửi vitale_jwt + vitale_session
    headers,
  });
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let res = await rawRequest(path, init);

  // Access token hết hạn → thử refresh đúng MỘT lần rồi gọi lại.
  // Không refresh cho chính endpoint refresh/logout để tránh vòng lặp vô hạn.
  const isAuthEndpoint = path.startsWith('/auth/refresh') || path.startsWith('/auth/logout');
  if (res.status === 401 && !isAuthEndpoint) {
    const ok = await refreshSession();
    if (ok) {
      res = await rawRequest(path, init);
    }
  }

  if (!res.ok) {
    const err = await res.json().catch(() => ({ error: res.statusText }));
    throw new ApiError(res.status, err.error ?? err.errorMessage ?? 'Request failed', err.errorCode);
  }
  return res.json();
}
```

> Giữ nguyên phần còn lại của file (`authApi`, `chatApi`, `partnersApi`, `gamificationApi`) — **không sửa**.
> `ApiError` được chuyển lên trước `request` vì `request` dùng nó; trong TS/JS class declaration không được hoisted nên thứ tự này bắt buộc khi gọi ở module scope (ở đây an toàn cả hai cách, nhưng đặt trước là đúng chuẩn).

### Bước 3.2 — `frontend/src/context/AuthContext.tsx`

**GHI ĐÈ TOÀN BỘ FILE**:

```tsx
'use client';

import React, { createContext, useContext, useState, useEffect } from 'react';

export interface User {
  id: string;
  email: string;
  fullName?: string;
  isRegistered: boolean;
  hasPassword?: boolean;
  avatar?: string;
}

interface AuthContextType {
  user: User | null;
  isAuthenticated: boolean;
  logout: () => Promise<void>;
  refreshProfile: () => Promise<void>;
  isLoading: boolean;
}

const AuthContext = createContext<AuthContextType>({
  user: null,
  isAuthenticated: false,
  logout: async () => {},
  refreshProfile: async () => {},
  isLoading: true,
});

export const useAuth = () => useContext(AuthContext);

function apiBase(): string {
  const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
  return apiUrl.endsWith('/api/v1') ? apiUrl : `${apiUrl}/api/v1`;
}

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [isAuthenticated, setIsAuthenticated] = useState(false);
  const [isLoading, setIsLoading] = useState(true);

  // Auth hoàn toàn dựa vào cookie HttpOnly. Không đọc/ghi token trong JS.
  const refreshProfile = React.useCallback(async () => {
    const baseUrl = apiBase();

    const fetchProfile = () =>
      fetch(`${baseUrl}/auth/profile`, { credentials: 'include', cache: 'no-store' });

    try {
      let res = await fetchProfile();

      // Access token hết hạn → thử refresh một lần rồi đọc lại profile
      if (res.status === 401) {
        const refreshed = await fetch(`${baseUrl}/auth/refresh`, {
          method: 'POST',
          credentials: 'include',
        });
        if (refreshed.ok) {
          res = await fetchProfile();
        }
      }

      if (!res.ok) {
        setUser(null);
        setIsAuthenticated(false);
        return;
      }

      const data = await res.json();
      const avatarSeed = data.email || data.fullName || data.id || 'anonymous';
      setUser({
        id: data.id ?? 'unknown_id',
        email: data.email || 'Khách',
        fullName: data.fullName,
        isRegistered: data.isRegistered ?? false,
        hasPassword: data.hasPassword,
        avatar: `https://api.dicebear.com/7.x/avataaars/svg?seed=${encodeURIComponent(avatarSeed)}`,
      });
      setIsAuthenticated(data.isRegistered ?? false);
    } catch {
      setUser(null);
      setIsAuthenticated(false);
    }
  }, []);

  useEffect(() => {
    refreshProfile().finally(() => setIsLoading(false));
  }, [refreshProfile]);

  const logout = React.useCallback(async () => {
    try {
      // Server thu hồi refresh token trong DB rồi xoá vitale_jwt +
      // vitale_refresh_token + vitale_session
      await fetch(`${apiBase()}/auth/logout`, { method: 'POST', credentials: 'include' });
    } catch {
      // Lỗi mạng vẫn xoá state phía client
    }
    setUser(null);
    setIsAuthenticated(false);
  }, []);

  return (
    <AuthContext.Provider value={{ user, isAuthenticated, logout, refreshProfile, isLoading }}>
      {children}
    </AuthContext.Provider>
  );
}
```

> ⚠️ `jwt` và `setJwt` bị **xoá khỏi interface**. TypeScript sẽ báo lỗi ở mọi nơi còn dùng — đó là cơ chế bảo vệ, sửa hết các chỗ đó ở Bước 3.3.

### Bước 3.3 — `frontend/src/components/Canvas.tsx`

#### 3.3a — Bỏ `setJwt` khỏi `useAuth()` (dòng 112)

**BEFORE**:
```tsx
  const { user, logout, refreshProfile, setJwt } = useAuth();
```
**AFTER**:
```tsx
  const { user, logout, refreshProfile } = useAuth();
```

#### 3.3b — Bỏ đọc localStorage khi fetch profile (khoảng dòng 132–141)

**BEFORE**:
```tsx
          const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
          const baseUrl = apiUrl.endsWith('/api/v1') ? apiUrl : `${apiUrl}/api/v1`;
          const token = typeof window !== 'undefined' ? localStorage.getItem('vitale_jwt') : null;
          const authHeaders: HeadersInit = (token && token !== 'null' && token !== 'undefined')
            ? { 'Authorization': `Bearer ${token}` }
            : {};
          const res = await fetch(`${baseUrl}/auth/profile`, {
            credentials: 'include',
            headers: authHeaders
          });
```
**AFTER**:
```tsx
          const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
          const baseUrl = apiUrl.endsWith('/api/v1') ? apiUrl : `${apiUrl}/api/v1`;
          const res = await fetch(`${baseUrl}/auth/profile`, {
            credentials: 'include',
          });
```

#### 3.3c — Bỏ đọc localStorage khi cập nhật profile (khoảng dòng 166–181)

**BEFORE**:
```tsx
      const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
      const baseUrl = apiUrl.endsWith('/api/v1') ? apiUrl : `${apiUrl}/api/v1`;
      const token = typeof window !== 'undefined' ? localStorage.getItem('vitale_jwt') : null;
      const authHeaders: Record<string, string> = (token && token !== 'null' && token !== 'undefined')
        ? { 'Authorization': `Bearer ${token}` }
        : {};
      const res = await fetch(`${baseUrl}/auth/profile`, {
        method: 'POST',
        credentials: 'include',
        headers: { 
          'Content-Type': 'application/json',
          ...authHeaders
        },
        body: JSON.stringify({ fullName: profileFullName })
      });
```
**AFTER**:
```tsx
      const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
      const baseUrl = apiUrl.endsWith('/api/v1') ? apiUrl : `${apiUrl}/api/v1`;
      const res = await fetch(`${baseUrl}/auth/profile`, {
        method: 'POST',
        credentials: 'include',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ fullName: profileFullName })
      });
```

#### 3.3d — Bỏ `setJwt(data.token)` sau khi cập nhật profile (khoảng dòng 194–198)

**BEFORE**:
```tsx
      setUpdateProfileMessage({ text: t.profile_alt?.infoUpdated || "Cập nhật thành công", type: "success" });
      if (data.token) {
        setJwt(data.token);
      } else {
        await refreshProfile();
      }
```
**AFTER**:
```tsx
      setUpdateProfileMessage({ text: t.profile_alt?.infoUpdated || "Cập nhật thành công", type: "success" });
      await refreshProfile();
```

#### 3.3e — Bỏ `setJwt(receivedToken)` sau khi đăng nhập (khoảng dòng 299–306)

**BEFORE**:
```tsx
      if (authMode === 'login') {
        const receivedToken = data.token || data.jwt;
        if (receivedToken) {
          setJwt(receivedToken);
        } else {
          await refreshProfile();
        }
        if (data.user) {
```
**AFTER**:
```tsx
      if (authMode === 'login') {
        // Cookie HttpOnly đã được server set trong chính response này.
        // Không lưu token vào JS — chỉ nạp lại profile.
        await refreshProfile();
        if (data.user) {
```

#### 3.3f — Quét sạch phần còn lại

```powershell
cd C:\Users\Admin\Desktop\ViTale\frontend
Select-String -Path src\**\*.tsx, src\**\*.ts -Pattern "vitale_jwt|setJwt" | Where-Object { $_.Path -notmatch "node_modules" }
```
Mọi kết quả còn lại phải được xử lý theo cùng nguyên tắc: **xoá phần đọc/ghi token, giữ `credentials: 'include'`**.

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Bỏ `credentials: 'include'` ở bất kỳ `fetch` nào | Cookie không được gửi ⇒ 401 toàn bộ | Mọi `fetch` tới API **phải** có |
| Làm TASK-07 trước TASK-06 | Người dùng bị đăng xuất sau 15 phút | Backend phải xong trước |
| Refresh đệ quy vô hạn khi `/auth/refresh` trả 401 | Vòng lặp fetch, treo trình duyệt | `isAuthEndpoint` guard ở Bước 3.1 |
| Nhiều request 401 cùng lúc → nhiều refresh song song | Rotation đua nhau ⇒ token reuse giả ⇒ **bị đăng xuất toàn bộ** | `refreshInFlight` ở Bước 3.1. Đây là bẫy nguy hiểm nhất của TASK này |
| Giữ `jwt` trong AuthContext "cho chắc" | Token quay lại JS, lỗ hổng chưa được vá | Xoá hẳn khỏi interface |
| `localStorage.removeItem('vitale_jwt')` bị xoá luôn | Token cũ còn kẹt ở máy user | Xem mục dọn dẹp dưới đây |

### Dọn token cũ còn sót ở máy người dùng

Thêm vào `frontend/src/app/layout.tsx`, bên trong `<head>`, đoạn script chạy một lần (có thể xoá sau 1–2 tháng):

```tsx
<script
  dangerouslySetInnerHTML={{
    __html: `try{localStorage.removeItem('vitale_jwt')}catch(e){}`,
  }}
/>
```

### ⚠️ CORS ở môi trường production

`SameSite=None` (backend đặt khi không phải Development) **bắt buộc** `Secure=true` ⇒ frontend và backend đều phải chạy HTTPS, và `CORS_ORIGINS` phải liệt kê chính xác origin của frontend. `AllowCredentials()` đã có sẵn trong `Program.cs` dòng 170. Nếu test ở production thấy 401, kiểm tra 3 thứ này trước.

---

## 5. Rollback

```powershell
git checkout -- frontend/src/lib/api.ts frontend/src/context/AuthContext.tsx frontend/src/components/Canvas.tsx
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Tĩnh

```powershell
cd C:\Users\Admin\Desktop\ViTale\frontend
npx tsc --noEmit
# → 0 error

Select-String -Path src\**\*.ts, src\**\*.tsx -Pattern "localStorage.*vitale_jwt" | Where-Object { $_.Path -notmatch "node_modules" }
# → chỉ còn (nếu có) dòng removeItem trong layout.tsx

npm run build
# → Compiled successfully

npm test
# → số test failed KHÔNG tăng so với _baseline-jest.txt
```

### 6.2 Kiểm chứng trên trình duyệt (BẮT BUỘC làm đủ)

Chạy backend + frontend, mở Chrome DevTools:

1. **Đăng nhập** → tab *Application → Local Storage*: **không có** khoá `vitale_jwt`.
2. Tab *Application → Cookies*: có `vitale_jwt` (HttpOnly ✓) và `vitale_refresh_token` (HttpOnly ✓, Path `/api/v1/auth`).
3. Trong Console gõ `localStorage.getItem('vitale_jwt')` → `null`.
4. Tab *Network*: request tới `/auth/profile` **không** có header `Authorization`, nhưng có `Cookie`.
5. **Kiểm tra auto-refresh**: trong *Application → Cookies*, xoá thủ công cookie `vitale_jwt` (giữ `vitale_refresh_token`), rồi bấm vào mục Profile trong app.
   - KỲ VỌNG: thấy `/auth/profile` → **401**, ngay sau đó `/auth/refresh` → **200**, rồi `/auth/profile` → **200**. Người dùng **không** bị đá ra màn đăng nhập.
6. **Kiểm tra chống refresh song song**: xoá cookie `vitale_jwt`, rồi tải lại trang ở màn hình có nhiều request cùng lúc (Passport).
   - KỲ VỌNG: trong Network chỉ có **ĐÚNG MỘT** request `POST /auth/refresh`. Nếu thấy ≥2 → `refreshInFlight` sai, sửa lại; nếu không sẽ bị thu hồi toàn bộ phiên do bị hiểu nhầm là token reuse.
7. **Logout** → cookie `vitale_jwt` và `vitale_refresh_token` biến mất khỏi tab Cookies.

---

## 7. Commit

```
fix(web): stop storing the access token in localStorage

api.ts carried a comment saying the JWT must never be read from
localStorage while doing exactly that, and AuthContext wrote it there, so
any XSS could lift a valid access token and the HttpOnly cookie gave no
protection at all.

- Drop every localStorage read/write of vitale_jwt; auth is cookie-only
- Remove jwt/setJwt from AuthContext so the pattern cannot come back
- Add a single-flight 401 -> POST /auth/refresh -> retry interceptor so a
  15-minute access token no longer logs the user out, without firing
  concurrent refreshes (which rotation would treat as token reuse)
- One-off cleanup of the stale localStorage key in layout.tsx

Refs: BASELINE B1, CRITICAL-1
```
