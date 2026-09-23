# TASK-10 — Dockerfile: non-root, bỏ stage mồ côi, thêm stage dev

| | |
|---|---|
| **Mức độ** | 🟠 HIGH |
| **Nhóm** | Docker |
| **Phụ thuộc** | TASK-09 |
| **Ước lượng** | 1 giờ |

---

## 1. Vấn đề

`backend/Dockerfile`:

1. **Chạy bằng root** — không có chỉ thị `USER`. Thoát khỏi container hoặc RCE ⇒ quyền root. Vi phạm OWASP A05 (Security Misconfiguration).
2. **Stage `migrations` mồ côi (dòng 23–26)** — cài `dotnet-ef` nhưng stage `runtime` `COPY --from=build`, không bao giờ dùng `migrations`. Làm chậm build, gây hiểu nhầm.
3. **Không có stage dev** — `docker-compose.yml` dùng image production tĩnh cho backend, sửa code là phải rebuild cả container.
4. **Comment sai sự thật (dòng 41–43)** nói "run migrations first, then start the web server" nhưng `ENTRYPOINT` chỉ chạy `dotnet WebApi.dll`.

### ⚠️ Cạm bẫy then chốt

`Program.cs` dòng 43 cấu hình Serilog ghi file vào `/var/log/vitale/api-.log`. Thư mục này thuộc `root`. **Chuyển sang non-root mà không tạo + cấp quyền thư mục ⇒ app crash ngay khi khởi động với `UnauthorizedAccessException`.** Đây chính là kiểu lỗi phát sinh sau khi fix mà ta phải chặn.

---

## 2. File bị ảnh hưởng

- `backend/Dockerfile` — **GHI ĐÈ TOÀN BỘ**

---

## 3. Các bước thực hiện

### GHI ĐÈ TOÀN BỘ `backend/Dockerfile`

```dockerfile
# syntax=docker/dockerfile:1

# ─── Stage 1: Build ──────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution + project files trước để tận dụng layer cache
COPY backend.slnx ./
COPY Domain/Domain.csproj Domain/
COPY Application/Application.csproj Application/
COPY Infrastructure/Infrastructure.csproj Infrastructure/
COPY WebApi/WebApi.csproj WebApi/

RUN dotnet restore WebApi/WebApi.csproj

COPY . .
RUN dotnet publish WebApi/WebApi.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# ─── Stage 2: Dev (hot-reload) ───────────────────────────────
# Dùng bởi docker-compose.yml. Mount ./backend vào /src để `dotnet watch`
# biên dịch lại khi file thay đổi — không cần rebuild image.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS dev
WORKDIR /src

RUN dotnet tool install --global dotnet-ef --version 9.0.6
ENV PATH="$PATH:/root/.dotnet/tools" \
    DOTNET_USE_POLLING_FILE_WATCHER=1 \
    ASPNETCORE_URLS=http://+:5000 \
    ASPNETCORE_ENVIRONMENT=Development

EXPOSE 5000
CMD ["dotnet", "watch", "--project", "WebApi/WebApi.csproj", "run", "--urls", "http://+:5000"]

# ─── Stage 3: Runtime (production) ───────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

# curl dùng cho healthcheck của compose. Cài lúc CÒN là root.
RUN apt-get update \
 && apt-get install -y --no-install-recommends curl \
 && rm -rf /var/lib/apt/lists/*

# Tài khoản không đặc quyền
RUN addgroup --gid 1001 --system appgroup \
 && adduser  --uid 1001 --system --ingroup appgroup --disabled-password --no-create-home appuser

WORKDIR /app
COPY --from=build --chown=appuser:appgroup /app/publish .

# BẮT BUỘC: Serilog ghi vào /var/log/vitale (xem Program.cs).
# Không tạo + chown thư mục này thì app sẽ crash khi chạy non-root.
RUN mkdir -p /var/log/vitale \
 && chown -R appuser:appgroup /var/log/vitale

USER appuser

EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000 \
    DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE=false \
    DOTNET_RUNNING_IN_CONTAINER=true

# Migration KHÔNG chạy ở đây — nó là bước riêng trong pipeline deploy
# (xem scripts/migrate.sh và TASK-09).
ENTRYPOINT ["dotnet", "WebApi.dll"]
```

### Thay đổi so với bản cũ

| # | Thay đổi | Lý do |
|---|---|---|
| 1 | Xoá stage `migrations` | Mồ côi, không ai dùng (MEDIUM-10) |
| 2 | Thêm stage `dev` với `dotnet watch` | Hot-reload cho compose (MEDIUM-11) |
| 3 | Thêm `appuser` uid/gid 1001 + `USER appuser` | Non-root (HIGH-7) |
| 4 | `COPY --chown=appuser:appgroup` | File thuộc về user chạy app |
| 5 | `mkdir -p /var/log/vitale && chown` | **Chặn crash Serilog** khi chạy non-root |
| 6 | Sửa comment `ENTRYPOINT` cho đúng sự thật | Comment cũ nói dối |
| 7 | `DOTNET_USE_POLLING_FILE_WATCHER=1` ở stage dev | Bind mount từ Windows không phát sinh inotify event |
| 8 | `--no-create-home` cho appuser | Giảm bề mặt tấn công |

> `docker-compose.prod.yml` đã có `target: runtime` (dòng 44) — vẫn đúng, không cần sửa.
> `docker-compose.yml` sẽ được trỏ vào `target: dev` ở **TASK-11**.

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Quên `mkdir -p /var/log/vitale && chown` | App crash ngay: `UnauthorizedAccessException` khi Serilog mở file | Giữ nguyên khối `RUN mkdir` |
| Đặt `USER appuser` **trước** `apt-get install curl` | Build fail: không có quyền cài gói | Giữ đúng thứ tự trong file trên |
| Bind port < 1024 (ví dụ 80) | Non-root không bind được | Giữ cổng **5000** |
| Xoá `curl` cho "gọn" | Healthcheck compose fail → container báo unhealthy | Giữ lại |
| Đổi uid 1001 sang số khác | Lệch quyền nếu có volume mount | Giữ 1001 |
| Dùng stage `dev` cho production | Image có SDK, phình to, kém an toàn | `prod.yml` phải giữ `target: runtime` |

---

## 5. Rollback

```powershell
git checkout -- backend/Dockerfile
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Build được cả hai stage

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
docker build --target runtime -t vitale-api:verify .
# → Successfully built

docker build --target dev -t vitale-api:dev-verify .
# → Successfully built
```

### 6.2 Container chạy non-root

```powershell
docker run --rm vitale-api:verify id
# KỲ VỌNG: uid=1001(appuser) gid=1001(appgroup)
# ❌ Nếu thấy uid=0(root) → TASK chưa xong
```

### 6.3 Thư mục log ghi được (đây là chỗ dễ vỡ nhất)

```powershell
docker run --rm vitale-api:verify sh -c "touch /var/log/vitale/probe.log && echo WRITABLE"
# KỲ VỌNG: WRITABLE
# ❌ Permission denied → thiếu bước chown
```

### 6.4 App khởi động thật trong container non-root

```powershell
cd C:\Users\Admin\Desktop\ViTale
docker compose up -d db
Start-Sleep -Seconds 12

docker run --rm --network vitale_vitale_net `
  -e "DB_CONNECTION_STRING=Host=vitale_db;Port=5432;Database=vitale_db;Username=postgres;Password=vitale_dev_password" `
  -e "JWT_SECRET=local-verify-secret-at-least-32-characters-long" `
  -e "ASPNETCORE_ENVIRONMENT=Development" `
  -e "GROQ_API_KEYS=dummy-key-for-startup" `
  -p 5001:5000 vitale-api:verify
```
KỲ VỌNG: log có `ViTale API started` và **không** có `UnauthorizedAccessException`.
Ở cửa sổ khác:
```powershell
curl.exe -i http://localhost:5001/health
# → HTTP/1.1 200 OK
```

> Tên network có thể khác — kiểm tra bằng `docker network ls | Select-String vitale`.

### 6.5 Stage mồ côi đã biến mất

```powershell
Select-String -Path backend\Dockerfile -Pattern "AS migrations"
# → phải RỖNG
```

### 6.6 Dọn dẹp

```powershell
docker rmi vitale-api:verify vitale-api:dev-verify
```

---

## 7. Commit

```
build(docker): run the API as a non-root user and drop the orphan stage

The runtime image ran as root with no USER directive, and the `migrations`
stage installed dotnet-ef but was never referenced by any build target.

- Add appuser/appgroup (1001) and switch to it after installing curl
- Create and chown /var/log/vitale so the Serilog file sink still works
  under the unprivileged user
- Remove the orphan `migrations` stage
- Add a `dev` stage running `dotnet watch` for docker-compose hot reload
- Correct the ENTRYPOINT comment: migrations are a separate deploy step

Refs: HIGH-7, MEDIUM-10, MEDIUM-11
```
