# TASK-V3-00 — Khảo sát, ghi mốc, kiểm 3 lỗi nghiêm trọng (KHÔNG sửa code)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 0 |
| Phụ thuộc | — |
| Effort | L |
| Xử lý | chuẩn bị cho mọi task; FINDINGS V3-001, V3-002, V3-012 |

## 1. Mục tiêu (kiểm được)
1. `docs/v3/V3-00-REPORT.md` có: mốc build/test, trạng thái `git`, xác nhận các "Hiện trạng" mà các task v3 dựa vào, kết luận cho V3-001/002.
2. Không file code nào thay đổi.

## 2. Hiện trạng (Claude đã xác minh 07/10 — agent kiểm lại, lệch thì ghi báo cáo)
- Frontend: Next.js 16.3.8, `output: 'export'` (static) cho Cloudflare Pages; toàn bộ site khách là 1 trang `app/page.tsx` → `CanvasWrapper` → `Canvas`, đổi màn bằng state + `?screen=` (`ActiveScreen` trong `src/types.ts`).
- API base: `src/lib/apiBase.ts` đọc `NEXT_PUBLIC_API_URL`.
- Backend: .NET 10, rate limiter có sẵn trong `WebApi/Program.cs`; `TRUSTED_PROXIES` quyết định có tin `X-Forwarded-For` không.
- Thuật toán check-in V18: `Application/Services/CheckinService.cs` + `Domain/Constants/GamificationConstants.cs`.
- Bản đồ 34 tỉnh: `src/data/vnMap34.json` (dùng ở `components/passport/PassportMap.tsx`); bản đồ trang chủ `components/journey/VietnamInkMap.tsx` (GSAP, 9 điểm cố định trong locales).
- Chat SSE đã có: `POST /api/v1/chat/stream` (`ChatController.cs`), client đọc stream ở `context/ChatContext.tsx`.
- QR: `Admin/QrController.cs` (V27), UI `app/admin/qr/page.tsx` + `components/admin/qr/*` (V28).

## 3. Phạm vi file
TẠO `docs/v3/V3-00-REPORT.md`. SỬA `docs/v3/PROGRESS.md`, `docs/v3/FINDINGS.md` (cập nhật trạng thái). Không gì khác.

## 4. Các bước
1. `git status` (ghi lại; working tree có file `.claude/*`, `docs/fix-plan/*` đang sửa dở của chủ dự án → **không đụng**, không stash).
2. `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1` → ghi số build/test/tsc/jest làm mốc v3.
3. Kiểm từng mục "Hiện trạng" ở mục 2 bằng `grep`/`ls`, ghi ✅/❌.
4. **V3-001 (IP trên Cloud Run)** — viết hướng dẫn để chủ dự án kiểm (agent không có quyền GCP):
   ```
   gcloud run services describe <tên-service> --region <region> --format="value(spec.template.spec.containers[0].env)"
   ```
   → có `TRUSTED_PROXIES` không? Và trong Cloud Logging tìm log rate limit/guest quota: các request khác người có cùng IP không?
5. **V3-002 (Lô 01 trên production)** — viết câu SQL CHỈ ĐỌC để chủ dự án chạy trên Neon SQL Editor:
   ```sql
   SELECT count(*) FROM doll_tokens WHERE token IN ('VID-4TP0C-RY7JN-YSMF1-83GME-9FSBV-6YDRCE','VID-69J9A-YVBEQ-PYDZM-R82ZW-RBH4J-8RCE1X');
   ```
   (mã đầu của lô + mã KIỂM THỬ). 0 ⇒ chưa nhập.
6. Kiểm Cloudflare Pages deploy kiểu gì (Q-24): có `frontend/wrangler.toml`/workflow không; ghi "chưa rõ" nếu không thấy.
7. Đọc `frontend/public/sw.js`: nó cache những URL nào (V3-012).
8. Liệt kê các file `functions/` (Pages Functions) — dự kiến chưa có.

## 5. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `git diff --stat -- backend frontend` | rỗng (không sửa code) |
| `test -e docs/v3/V3-00-REPORT.md` | có |

## 6. Commit
`docs(v3): V3-00 khảo sát + mốc đợt 3`

## 7. Việc chủ dự án
Chạy lệnh ở bước 4 và câu SQL ở bước 5, gửi kết quả lại cho agent ghi vào báo cáo.
