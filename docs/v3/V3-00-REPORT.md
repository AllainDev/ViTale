# V3-00 — Báo cáo khảo sát & mốc đợt 3

Ngày: 2026-10-07 · Người làm: Claude Code (Opus 5.5)

## 1. Git
- `main...origin/main` — không có commit mới trên remote (fetch 07/10).
- Working tree: sửa dở của chủ dự án `.claude/commands/task*.md`, `.claude/settings.json`, `AGENTS.md`; chưa track `docs/LESSONS.md`, `docs/QUY-TRINH.md`, `docs/v3/`. Không đụng vào file `.claude/*`, `AGENTS.md`.
- Commit V3-00 đưa thư mục `docs/v3/` (plan) vào git cùng báo cáo này, để PROGRESS các task sau có chỗ commit.

## 2. Mốc kiểm chứng (`scripts/verify.ps1`)
| Hạng mục | Kết quả |
|---|---|
| dotnet build | 0 error, 11 warning |
| dotnet test | 365 passed, 0 failed (3 project) |
| tsc --noEmit | 0 error |
| jest | 326 passed, 0 failed |

## 3. Xác nhận "Hiện trạng"
| Mục | Kết quả |
|---|---|
| Next.js 16.3.8, `output: 'export'` | ✅ (`frontend/package.json:31`, `next.config.ts:7`) |
| Site khách = 1 trang `app/page.tsx` → `CanvasWrapper`; `ActiveScreen` trong `src/types.ts:34` | ✅ |
| `src/lib/apiBase.ts` đọc `NEXT_PUBLIC_API_URL` | ✅ |
| `ForwardedHeadersOptions` + `TRUSTED_PROXIES` trong `WebApi/Program.cs:172–220` | ✅ (rỗng ⇒ `ForwardedHeaders.None`, dùng IP TCP) |
| `CheckinService.cs`, `GamificationConstants.cs` | ✅ |
| `vnMap34.json` dùng ở `PassportMap.tsx` (+ `PassportView.tsx`); `VietnamInkMap.tsx` | ✅ |
| `POST /chat/stream`, client ở `context/ChatContext.tsx:209` | ✅ |
| `Admin/QrController.cs`, `app/admin/qr/page.tsx`, `components/admin/qr/*` (6 file) | ✅ |
| Pages Functions (`functions/`, `frontend/functions/`) | ❌ chưa có (đúng dự kiến) |

## 4. V3-001 — IP trên Cloud Run (chủ dự án kiểm)
1. ```
   gcloud run services describe vitale-api --region asia-southeast1 --format="value(spec.template.spec.containers[0].env)"
   ```
   (tên service/region theo V31 §6.4; đổi nếu khác). Tìm `TRUSTED_PROXIES` trong kết quả.
2. Log khởi động Cloud Run: có dòng `TRUSTED_PROXIES is not set` ⇒ xác nhận lỗi.
3. Admin → `/admin/system/audit`: cột IP lần đăng nhập gần nhất có phải IP mạng nhà bạn không (V31 §6.5).
**Kết luận tạm:** code xác nhận khi thiếu biến ⇒ dùng IP TCP (IP hạ tầng Google) ⇒ rate limit/quota IP dùng chung. V3-03 xử lý trong code (tin 1 lớp `X-Forwarded-For` trên Cloud Run), V3-04 chuyển qua proxy.

## 5. V3-002 — Lô 01 trên production (chủ dự án chạy trên Neon SQL Editor, CHỈ ĐỌC)
```sql
SELECT count(*) FROM doll_tokens WHERE token IN ('VID-4TP0C-RY7JN-YSMF1-83GME-9FSBV-6YDRCE','VID-69J9A-YVBEQ-PYDZM-R82ZW-RBH4J-8RCE1X');
```
0 ⇒ chưa nhập ⇒ dùng công cụ V3-01 sau khi deploy.

## 6. Q-24 — Cloudflare Pages deploy kiểu gì
Repo không có `wrangler.toml`, không có `.github/workflows`. V31 §6.6 hướng dẫn "Connect GitHub repo, root `frontend`, build `npm ci && npm run build`, output `out`" ⇒ **khả năng cao Pages tự build khi push `main`** (Git integration). Chưa xác minh được từ repo — chủ dự án xem Cloudflare → Pages → project → Settings → Builds.
Hệ quả cho V3-04: Pages Functions phải nằm ở `frontend/functions/` (thư mục gốc của project Pages).

## 7. V3-012 — `frontend/public/sw.js`
- File viết cú pháp TypeScript (`declare const`, chú thích kiểu) — trình duyệt không parse được.
- **Không có chỗ nào đăng ký** (`grep serviceWorker|sw.js` trong `frontend/src`, `next.config.ts` rỗng) ⇒ hiện không có SW nào chạy ⇒ đổi URL ở V3-06 **không** bị kẹt cache. Danh sách precache cũ (`/activate`, `/explore`, `/chat`, `/partners`) đều là route không còn tồn tại.
- Đề xuất: V3-06 xoá `sw.js` (hoặc thay bằng SW tự huỷ nếu sau này phát hiện có máy đã đăng ký từ bản rất cũ).

## 8. Khác
- `loadtest.js` (gốc repo): k6, 50 VU, `p(95)<200` — giữ nguyên tới V3-22 (FINDINGS V3-013).
- Dev bypass `?dev=1` ở `CanvasWrapper.tsx:58` — đúng như FINDINGS V3-007.
