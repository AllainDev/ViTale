# ViTale — Kế hoạch sửa lỗi sau Code Review

> Phiên bản: 1.0 · Ngày lập: 2026-09-21
> Đối tượng thực thi: AI coding agent (MiniMax / Claude / Cursor) hoặc developer.
> **Bắt buộc đọc `00-EXECUTION-RULES.md` trước khi mở bất kỳ TASK nào.**

---

## Cách dùng tài liệu này

0. Chạy `.\scripts\check-env.ps1` và đọc `02-PREREQUISITES.md` — đảm bảo có .NET 10, dotnet-ef 9.0.6, Docker đang chạy, Node 22, và `.env` hợp lệ.
   Rồi ghi mốc một lần: `.\scripts\verify.ps1 -Baseline`.
1. Đọc `00-EXECUTION-RULES.md` — luật bất di bất dịch, vi phạm = task fail.
2. Đọc `01-BASELINE.md` — tình trạng code hiện tại đã được xác minh bằng cách đọc source thật.
3. Làm **đúng thứ tự** `TASK-01` → `TASK-23`. Mỗi TASK có phần `Phụ thuộc` — không bỏ qua.
4. Mỗi TASK chỉ được coi là XONG khi `.\scripts\verify.ps1` không báo hồi quy **và** toàn bộ phần `## 6. Kiểm chứng (Verify)` của TASK đó chạy PASS.
5. Sau mỗi TASK: commit riêng 1 commit, message theo mẫu trong TASK.

---

## Bảng điều phối

| # | Task | Nhóm | Mức | Phụ thuộc | Trạng thái |
|---|------|------|-----|-----------|------------|
| 01 | Thu hồi & xoay vòng toàn bộ secret đã lộ | Secrets | 🔴 CRITICAL | — | ✅ (người dùng làm tay) |
| **00** | **Sửa MiniMax provider (lặp `/v1` → 404)** | Môi trường | 🟠 HIGH | — | ✅ (runtime chờ key) |
| 02 | Hợp nhất Exception types (xoá class trùng tên) | Nền tảng | 🔴 CRITICAL | — | ✅ |
| 03 | Sửa 2 unit test sai contract + 1 assert vô nghĩa | Nền tảng | 🟠 HIGH | — | ✅ |
| 04 | JwtAuthService: ValidateJwt nghiêm ngặt + ValidateExpiredJwt | Auth | 🔴 CRITICAL | 02 | ✅ |
| 05 | Entity RefreshToken + port + adapter + migration | Auth | 🔴 CRITICAL | 04 | ✅ |
| 06 | AuthController: cấp / xoay vòng / thu hồi refresh token | Auth | 🔴 CRITICAL | 05 | ✅ |
| 07 | Frontend: bỏ JWT khỏi localStorage + auto-refresh khi 401 | Auth | 🟠 HIGH | 06 | ✅ |
| 08 | ForwardedHeaders + chuyển sang RateLimiter built-in | Middleware | 🟠 HIGH | 02 | ✅ |
| 09 | Tách EF migration ra khỏi Startup | Deploy | 🟠 HIGH | — | ✅ |
| 10 | Dockerfile: non-root, bỏ stage mồ côi, thêm stage dev | Docker | 🟠 HIGH | 09 | ✅ |
| 11 | Tạo frontend/Dockerfile.dev + sửa docker-compose | Docker | 🟠 HIGH | 10 | ✅ |
| 12 | CollectionsController bỏ DbContext | Kiến trúc | 🟠 HIGH | 02 | ✅ |
| 13 | GamificationService → tầng Application | Kiến trúc | 🟠 HIGH | 12 | ✅ |
| 14 | CheckinService → tầng Application | Kiến trúc | 🟠 HIGH | 13 | ✅ (check-in hỏng sẵn — F-024/25/26) |
| 15 | UUIDv7 cho PK + bỏ HasMaxLength (varchar → text) | Database | 🟠 HIGH | 05 | ✅ |
| 16 | Squash migrations + dọn file SQL thủ công | Database | 🟡 MEDIUM | 15 | ✅ |
| 17 | Testcontainers cho HanoiKnowledgeServiceTests | Test | 🟠 HIGH | 03 | ⬜ |
| 18 | FluentAssertions 7.0.0 cho Application.Tests | Test | 🟡 MEDIUM | 17 | ⬜ |
| 19 | Xoá UnitTest1 + dựng WebApplicationFactory thật | Test | 🟢 LOW | 09 | ⬜ |
| 20 | Playwright: route /showcase, data-testid, artifacts | Test | 🟡 MEDIUM | — | ⬜ |
| 21 | Đồng bộ RegisterRequestValidator với contract .http | Contract | 🟡 MEDIUM | — | ⬜ |
| 22 | DollToken:HmacSecret bắt buộc từ biến môi trường | Config | 🟡 MEDIUM | — | ⬜ |
| 23 | Dọn frontend: React keys, a11y label, Suspense, dead code | Frontend | 🟡/🟢 | — | ⬜ |
| 24 | Sửa lỗi đăng nhập cross-site Vercel (SameSite + CORS) | Auth/Config | 🔴 CRITICAL | 06, 08 | ✅ |
| **25** | **Admin kích hoạt tài khoản (xác thực email) hộ người dùng** | Admin | 🟠 HIGH | 02 | ✅ |

Cập nhật cột **Trạng thái** (`⬜` → `✅`) ngay sau khi verify PASS.

---

## Nhóm chạy song song được

Nếu có nhiều người/agent làm cùng lúc, các nhánh sau **không đụng file của nhau**:

- Nhánh A (Auth): 04 → 05 → 06 → 07
- Nhánh B (Hạ tầng): 09 → 10 → 11, và 08
- Nhánh C (Test/Frontend): 20, 21, 23
- Nhánh D (Kiến trúc): 12 → 13 → 14

**TASK-01, 00, 02, 03 phải xong trước khi mở bất kỳ nhánh nào.**
Thứ tự thực tế khi bắt đầu: **01** (thu hồi secret, làm tay) → **00** (MiniMax provider) → **02** → **03**.
TASK-15, 16 phải chạy **sau cùng** trong nhóm database vì chúng regenerate migration.
