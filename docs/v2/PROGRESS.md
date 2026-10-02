# PROGRESS — v2

## Mẫu (thêm một mục cho mỗi task, mới nhất ở TRÊN)
```markdown
## TASK-Vxx — <tên> — ✅ / ⏸️ / ❌
- Ngày:
- Commit: <hash>
- File đã sửa / tạo / xoá:
- Kiểm chứng: (bảng lệnh | kết quả thật)
- Lệch so với task + lý do:
- FINDINGS mới:
- Việc còn treo:
- Effort đề xuất cho task kế tiếp:
```

## TASK-V00 — Khảo sát, ghi mốc, kiểm R2 — ✅
- Ngày: 2026-10-02
- Commit: <hash set-after-commit>
- File đã sửa / tạo / xoá:
  - TẠO `docs/v2/V00-REPORT.md` (báo cáo khảo sát đầy đủ 14 giả định + Baseline + R2 + công cụ)
  - TẠO `docs/v2/FINDINGS.md` (3 mục F-V001, F-V002, F-V004)
  - SỬA `docs/v2/PROGRESS.md` (entry này + đổi V00 ⬇️ → ✅ ở bảng dưới)
  - SỬA `AGENTS.md` (+4 dòng do chủ dự án thêm hôm 2026-10-02, gộp vào commit V00 theo yêu cầu)
- Kiểm chứng:
  - `powershell scripts/check-env.ps1` — 4 FAIL (3 secret lộ + Docker chưa bật lúc đầu); sau khi bật Docker còn 3 FAIL (secret) + 1 WARN
  - `powershell scripts/verify.ps1 -Baseline` — baseline PASS: `build_errors=0, test_passed=163, test_failed=0, tsc_errors=0, jest_passed=186, jest_failed=0`
  - `docker exec vitale_db psql … \d admin_users` — schema chỉ có 5 cột (id, username, password_hash, created_at) ⇒ baseline trước V03
  - `docker exec vitale_db psql … count(*)` — admin=1, token=1, model=2, doll=1, account=1
  - `python` so sánh 34 feature IDs giữa `vietnam-provinces-2025.json` và `vietnam-merged.geojson` — khớp 100%
- Lệch so với task + lý do:
  - `npm.cmd` không có ở Git Bash → dùng `powershell -NoProfile -Command` cho lệnh npm
  - `npm.cmd test -- --ci` chạy trực tiếp từ Git Bash thất bại do path expansion → đã fallback trong `verify.ps1`
- FINDINGS mới:
  - F-V001 — MSB3277 EF Core Relational 9.0.1 vs 9.0.6 trong WebApi.IntegrationTests
  - F-V002 — AI provider Groq-first thay vì MiniMax-first (check-env WARN)
  - F-V004 — `DatabaseSeeder.cs:179-200` ghi đè `model_url` mỗi lần khởi động (N-23, blocker cho V07)
- Việc còn treo (CHỦ DỰ ÁN):
  - F-001 — thu hồi 3 secret đã lộ trong `.env` (SMTP password cũ, GROQ key cũ)
  - R2 — kiểm Cloudflare Dashboard: lifecycle rules, CORS, public URL
  - Quyết định provider chính (Groq-first hay MiniMax-first?)
- Effort đề xuất cho task kế tiếp: V01 = **M**

| Task | Trạng thái | Commit |
|---|---|---|
| V00 | ✅ | <hash V00 |
| V01 | ⬜ | |
| V02 | ⬜ | |
| V03 | ⬜ | |
| V04 | ⬜ | |
| V05 | ⬜ | |
| V06 | ⬜ | |
| V07 | ⬜ | |
| V08 | ⬜ | |
| V09 | ⬜ | |
| V10 | ⬜ | |
| V11 | ⬜ | |
| V12 | ⬜ | |
| V13 | ⬜ | |
| V14 | ⬜ | |
| V15 | ⬜ | |
| V16 | ⬜ | |
| V17 | ⬜ | |
| V18 | ⬜ | |
| V19 | ⬜ | |
| V20 | ⬜ | |
| V21 | ⬜ | |
| V22 | ⬜ | |
| V23 | ⬜ | |
| V24 | ⬜ | |
| V25 | ⬜ | |