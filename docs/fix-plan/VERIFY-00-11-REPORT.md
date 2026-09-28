# Kiểm tra lại TASK-00 → TASK-11 bằng chạy thật (2026-09-28)

Môi trường: bản sao repo ở commit `c7bc414` (+ ba52310), Docker thật, `docker compose up` đủ 3 dịch vụ (db, api, web),
.NET 10, Node 22, PostgreSQL 16 + PostGIS. Biến môi trường là giá trị giả (không dùng .env thật).
Ghi chú môi trường kiểm tra: máy kiểm tra đi mạng qua proxy nên có thêm file override build/network CHỈ ở bản sao — không đụng repo.

| TASK | Nội dung | Kết quả | Bằng chứng |
|---|---|---|---|
| 00 | MiniMax provider | ✅ tĩnh | Không còn `PostAsync("v1/`, không còn `minimax.chat` / `MiniMax-Text-01`; compose truyền đủ 4 biến MINIMAX_*. Gọi API MiniMax thật cần key — chưa thử. |
| 01 | Secret | ✅ | `.env` không bị git theo dõi; `.env.example` chỉ còn placeholder (`gsk_key1`). |
| 02 | Exception thống nhất | ✅ | Không còn class trùng; `POST /chat/message {"message":""}` → **400 VALIDATION_ERROR**; `POST /auth/refresh` không cookie → **401 UNAUTHORIZED**. |
| 03 | Test hỏng | ✅ | `dotnet test`: **157/157 PASS** (Application 35, Domain 79, WebApi.IntegrationTests 43 — kể cả test Testcontainers). |
| 04 | JWT nghiêm ngặt | ✅ | Không còn `RefreshWindowDays`; AdminAuthFilter không dùng `ValidateExpiredJwt`; test JwtAuthService pass. |
| 05 | Refresh token trong DB | ✅ | Migration áp đủ; thêm migration thử `TempCheck` ⇒ **0 thay đổi** (model khớp DB). |
| 06 | Xoay vòng refresh | ✅ | login 200 → refresh 200 (token ĐỔI) → refresh 200 → dùng lại token cũ **401 "Session revoked"** → token hiện tại cũng bị thu hồi **401** (phát hiện dùng lại đúng). Logout xoá 3 cookie, refresh sau logout 401. |
| 07 | Cookie-only auth | ⚠️ | ✅ localStorage không có `vitale_jwt`; cookie `vitale_jwt`, `vitale_refresh_token` (Path `/api/v1/auth`) đều HttpOnly. ❌ **Tự làm mới phiên không chạy** — xem **F-039**. |
| 08 | Rate limit | ✅ | 8 lần login sai: `401×5, 429×3`; giả `X-Forwarded-For` vẫn 429 từ lần 6; header `Retry-After: 60` + body đúng; 20 request song song: **5×401, 15×429** (không race). |
| 09 | Migration ra khỏi startup | ✅ | Dev: log "Migrations complete → Seed complete". Hạ 1 migration + `RUN_MIGRATIONS_ON_STARTUP=false` ⇒ API **từ chối chạy** ("1 migration(s) pending"); cập nhật lại ⇒ "Database schema is up to date (4 migrations applied)". |
| 10 | Dockerfile | ✅ | Build `runtime` + `dev` OK; chạy bằng `uid=1001(appuser)`; `/var/log/vitale` ghi được; không còn stage `migrations`; container runtime `/health` **200**. (Lệnh `id` trong TASK cần `--entrypoint` — F-041.) |
| 11 | Compose + Dockerfile.dev | ✅ | `docker compose config` không cảnh báo `version`; chỉ có `GROQ_API_KEYS`; build + up: db healthy, api healthy (`ViTale API started`, không có "No chat providers"), web 200; sửa file backend ⇒ `dotnet watch` bắt được thay đổi. ⚠️ Thiếu biến OAuth trong `.env` ⇒ mọi request 500 — xem **F-040**. |

Ngoài ra: frontend `tsc` 0 lỗi · `eslint` 0 error · `jest` **186/186** · `next build` thành công.

## Việc cần quyết định
- **F-039** (HIGH): khách bị đăng xuất sau 15 phút dù còn refresh token. Đề xuất sửa ở `AuthContext.tsx`.
- **F-040** (MEDIUM): thiếu biến OAuth ⇒ API trả 500. Đề xuất sửa 4 dòng ở `Program.cs`.
