# TASK-11 — Tạo `frontend/Dockerfile.dev` + sửa `docker-compose.yml`

| | |
|---|---|
| **Mức độ** | 🟠 HIGH |
| **Nhóm** | Docker |
| **Phụ thuộc** | TASK-10 |
| **Ước lượng** | 45 phút |

---

## 1. Vấn đề

**1. File không tồn tại** — `docker-compose.yml` dòng 90–92:
```yaml
  web:
    build:
      context: ./frontend
      dockerfile: Dockerfile.dev
```
`frontend/Dockerfile.dev` **KHÔNG CÓ trong repo**. ⇒ `docker compose up` **fail ngay ở bước build**. Cả stack dev hiện không chạy được bằng compose.

**2. Lệch tên biến môi trường** — dòng 54 truyền `GROQ_API_KEY`, nhưng `ChatProviderChainBuilder.cs` dòng 35 đọc `GROQ_API_KEYS`. ⇒ Không provider nào được nạp ⇒ `InvalidOperationException: No chat providers configured` lúc khởi động.

**3. Backend không hot-reload** — dùng image production tĩnh, không mount volume (MEDIUM-11).

**4. Thiếu biến môi trường mới** — `DOLL_TOKEN_HMAC_SECRET`, `TRUSTED_PROXIES`, `RUN_MIGRATIONS_ON_STARTUP` chưa được truyền vào container.

**5. `version: "3.9"`** đã bị Docker Compose v2 loại bỏ, in cảnh báo mỗi lần chạy.

---

## 2. File bị ảnh hưởng

- `frontend/Dockerfile.dev` — **TẠO MỚI**
- `frontend/.dockerignore` — **TẠO MỚI**
- `docker-compose.yml` — sửa

---

## 3. Các bước thực hiện

### Bước 3.1 — TẠO `frontend/Dockerfile.dev`

```dockerfile
# syntax=docker/dockerfile:1
# Dev-only image cho Next.js. KHÔNG dùng cho production
# (production build bằng Cloudflare Pages — xem docker-compose.prod.yml).
FROM node:22-alpine

WORKDIR /app

# Cài dependency trước để tận dụng layer cache.
# Dùng `npm ci` để khoá đúng phiên bản trong package-lock.json.
COPY package.json package-lock.json ./
RUN npm ci

# Phần còn lại được bind-mount lúc chạy, nhưng vẫn copy để image chạy độc lập được.
COPY . .

ENV NODE_ENV=development \
    NEXT_TELEMETRY_DISABLED=1 \
    WATCHPACK_POLLING=true \
    CHOKIDAR_USEPOLLING=true

EXPOSE 3000
CMD ["npm", "run", "dev", "--", "--hostname", "0.0.0.0"]
```

> `WATCHPACK_POLLING` / `CHOKIDAR_USEPOLLING`: bind mount từ Windows sang container Linux **không** phát sinh inotify event; thiếu hai biến này thì hot-reload im lặng không hoạt động.
> `node:22-alpine` phù hợp với `next 16.2.9` / `react 19.2.4`.

### Bước 3.2 — TẠO `frontend/.dockerignore`

```
node_modules
.next
out
build
npm-debug.log*
.env
.env.*
!.env.example
tsconfig.tsbuildinfo
playwright-report
test-results
coverage
.git
```

> Không có file này, `COPY . .` sẽ nhét cả `node_modules` (hàng trăm MB) vào build context — build cực chậm và có thể vỡ do lệch native module giữa Windows và Alpine.

### Bước 3.3 — Sửa `docker-compose.yml`

#### 3.3a — Xoá dòng `version`

**BEFORE** (dòng 1–4):
```yaml
version: "3.9"

# ViTale Platform - Docker Compose (Development)
# For production, use docker-compose.prod.yml
```
**AFTER**:
```yaml
# ViTale Platform - Docker Compose (Development)
# For production, use docker-compose.prod.yml
```

#### 3.3b — Service `api`: dùng stage dev + mount volume + sửa biến môi trường

**BEFORE** (dòng 39–78):
```yaml
  api:
    build:
      context: ./backend
      dockerfile: Dockerfile
    container_name: vitale_api
    restart: unless-stopped
    depends_on:
      db:
        condition: service_healthy
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      ASPNETCORE_URLS: http://+:5000
      DB_CONNECTION_STRING: "Host=db;Port=5432;Database=vitale_db;Username=postgres;Password=${DB_PASSWORD:-vitale_dev_password};Pooling=true;Minimum Pool Size=1;Maximum Pool Size=20"
      JWT_SECRET: ${JWT_SECRET}
      GROQ_API_KEY: ${GROQ_API_KEY}
      AZURE_TTS_KEY: ${AZURE_TTS_KEY}
```
**AFTER** (chỉ đổi khối `build`, thêm `volumes`, và sửa/bổ sung biến — giữ nguyên các dòng khác):
```yaml
  api:
    build:
      context: ./backend
      dockerfile: Dockerfile
      target: dev              # stage hot-reload (xem TASK-10)
    container_name: vitale_api
    restart: unless-stopped
    depends_on:
      db:
        condition: service_healthy
    volumes:
      - ./backend:/src         # hot-reload: dotnet watch theo dõi thư mục này
      - /src/WebApi/bin        # giữ bin/obj trong container, tránh đụng build Windows
      - /src/WebApi/obj
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      ASPNETCORE_URLS: http://+:5000
      RUN_MIGRATIONS_ON_STARTUP: "true"
      DB_CONNECTION_STRING: "Host=db;Port=5432;Database=vitale_db;Username=postgres;Password=${DB_PASSWORD:-vitale_dev_password};Pooling=true;Minimum Pool Size=1;Maximum Pool Size=20"
      JWT_SECRET: ${JWT_SECRET}
      DOLL_TOKEN_HMAC_SECRET: ${DOLL_TOKEN_HMAC_SECRET}
      TRUSTED_PROXIES: ${TRUSTED_PROXIES:-}
      GROQ_API_KEYS: ${GROQ_API_KEYS}
      GROQ_MODEL: ${GROQ_MODEL:-llama-3.1-8b-instant}
      AZURE_TTS_KEY: ${AZURE_TTS_KEY}
```

> ⚠️ Đổi `GROQ_API_KEY` → **`GROQ_API_KEYS`** (số nhiều) ở **cả hai vế**. Đây là sửa lỗi B5.
> Hai volume ẩn danh `/src/WebApi/bin` và `/src/WebApi/obj` là bắt buộc — nếu không, artifact biên dịch từ Windows sẽ đè lên artifact Linux trong container gây lỗi khó hiểu.

#### 3.3c — Service `web`: mount thêm các thư mục cần watch

**BEFORE** (dòng 103–104):
```yaml
    volumes:
      - ./frontend/src:/app/src   # hot-reload in dev
```
**AFTER**:
```yaml
    volumes:
      - ./frontend/src:/app/src
      - ./frontend/public:/app/public
      - ./frontend/next.config.ts:/app/next.config.ts
      - ./frontend/tsconfig.json:/app/tsconfig.json
      - /app/node_modules          # giữ node_modules của container
      - /app/.next
```

#### 3.3d — Service `web`: sửa `NEXT_PUBLIC_API_URL`

**BEFORE** (dòng 97–100):
```yaml
    environment:
      NEXT_PUBLIC_API_URL: http://localhost:5000
      NEXT_PUBLIC_GOOGLE_CLIENT_ID: ${OAUTH_GOOGLE_CLIENT_ID}
      NEXT_PUBLIC_APPLE_CLIENT_ID: ${OAUTH_APPLE_CLIENT_ID}
```
**AFTER**:
```yaml
    environment:
      # Biến NEXT_PUBLIC_* chạy trong TRÌNH DUYỆT của người dùng, nên phải là
      # localhost (máy host), KHÔNG phải tên service "api" trong mạng docker.
      NEXT_PUBLIC_API_URL: http://localhost:5000/api/v1
      NEXT_PUBLIC_GOOGLE_CLIENT_ID: ${OAUTH_GOOGLE_CLIENT_ID}
      NEXT_PUBLIC_APPLE_CLIENT_ID: ${OAUTH_APPLE_CLIENT_ID}
      NEXT_PUBLIC_FACEBOOK_APP_ID: ${NEXT_PUBLIC_FACEBOOK_APP_ID}
```

> `src/lib/api.ts` tự thêm `/api/v1` nếu thiếu, nên cả hai giá trị đều chạy — nhưng ghi rõ `/api/v1` cho khớp với `.env.example` và tránh nhầm lẫn.

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Quên volume ẩn danh `/app/node_modules` | Bind mount đè lên `node_modules` của container ⇒ `next: not found` | Giữ đúng Bước 3.3c |
| Quên `/src/WebApi/bin` và `/src/WebApi/obj` | Artifact Windows lẫn vào container ⇒ lỗi loader khó hiểu | Giữ đúng Bước 3.3b |
| Thiếu `WATCHPACK_POLLING` | Hot-reload im lặng không chạy trên Windows | Giữ trong Dockerfile.dev |
| Đặt `NEXT_PUBLIC_API_URL: http://api:5000` | Trình duyệt không phân giải được tên `api` | Dùng `localhost` |
| Đổi `GROQ_API_KEYS` chỉ một vế | Vẫn không nạp được provider | Sửa cả tên biến lẫn `${...}` |
| Dùng `Dockerfile.dev` cho production | Image dev, không tối ưu, không an toàn | `prod.yml` không đụng tới |
| Quên `.dockerignore` | Build context hàng trăm MB, cực chậm | Bước 3.2 |

---

## 5. Rollback

```powershell
git checkout -- docker-compose.yml
Remove-Item frontend/Dockerfile.dev, frontend/.dockerignore
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Cấu hình compose hợp lệ

```powershell
cd C:\Users\Admin\Desktop\ViTale
docker compose config
# → in ra YAML đã resolve, KHÔNG có cảnh báo "version is obsolete"

docker compose config | Select-String "GROQ_API_KEY"
# → chỉ thấy GROQ_API_KEYS, KHÔNG thấy GROQ_API_KEY (số ít) đứng một mình
```

### 6.2 Cả stack khởi động

```powershell
docker compose build
docker compose up -d
Start-Sleep -Seconds 60
docker compose ps
```
KỲ VỌNG: cả 3 service `vitale_db`, `vitale_api`, `vitale_web` đều `Up` và `healthy`.

```powershell
docker compose logs api --tail 40
# → có "ViTale API started", KHÔNG có "No chat providers configured"
```

### 6.3 Endpoint sống

```powershell
curl.exe -i http://localhost:5000/health    # → 200
curl.exe -i http://localhost:3000           # → 200
```

### 6.4 Hot-reload backend (MEDIUM-11)

Mở `backend/WebApi/Controllers/HealthController.cs`, thêm tạm một comment, lưu lại.
```powershell
docker compose logs -f api
```
KỲ VỌNG: thấy `dotnet watch` phát hiện thay đổi và biên dịch lại **mà không cần** `docker compose build`. Xoá comment sau khi xác nhận.

### 6.5 Hot-reload frontend

Sửa một chuỗi hiển thị trong `frontend/src/app/page.tsx`, lưu.
KỲ VỌNG: trình duyệt ở `localhost:3000` tự cập nhật trong vài giây.

### 6.6 Dọn dẹp

```powershell
docker compose down
```

---

## 7. Commit

```
build(docker): add the missing frontend dev image and fix compose wiring

docker-compose.yml referenced frontend/Dockerfile.dev, which did not exist,
so `docker compose up` failed at build time. It also passed GROQ_API_KEY
while ChatProviderChainBuilder reads GROQ_API_KEYS, which made the API
throw "No chat providers configured" on startup.

- Add frontend/Dockerfile.dev (node:22-alpine, polling watchers for
  bind mounts) and frontend/.dockerignore
- Rename GROQ_API_KEY -> GROQ_API_KEYS
- Point the api service at the new `dev` stage and bind-mount ./backend
  for hot reload, with anonymous volumes for bin/obj
- Pass DOLL_TOKEN_HMAC_SECRET, TRUSTED_PROXIES and
  RUN_MIGRATIONS_ON_STARTUP through to the container
- Drop the obsolete `version` key

Refs: MEDIUM-11, BASELINE B4, BASELINE B5
```
