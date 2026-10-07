# PROGRESS — v3

## Mẫu (thêm một mục cho mỗi task, mới nhất ở TRÊN)
```markdown
## TASK-V3-xx — <tên> — ✅ / ⏸️ / ❌
- Ngày:
- Commit: <hash>
- File đã sửa / tạo / xoá:
- Kiểm chứng: (bảng lệnh | kết quả thật)
- Lệch so với task + lý do:
- FINDINGS mới:
- Việc chủ dự án phải làm tay:
- Effort đề xuất cho task kế tiếp:
```

| Task | Trạng thái | Commit |
|---|---|---|
| V3-00 | ✅ | b3c11c4 |
| V3-01 | ✅ | (commit V3-01) |

## TASK-V3-01 — Nhập mã QR đã in — ✅
- Ngày: 2026-10-07
- Commit: xem `git log --grep "V3-01"`
- File: BE tạo `Domain/Entities/QrImportPreview.cs`, `Application/Services/QrImportCsvParser.cs`, `Application/DTOs/Admin/QrImportDtos.cs`, `Application/Interfaces/Services/IQrImportService.cs`, `Infrastructure/Services/QrImportService.cs`, migration `QrImportPreviews`, test `QrImportCsvParserTests` (7), `QrImportTests` (6); sửa `DollToken.cs` (+`AssignBatch`), `ApplicationDbContext.cs`, `QrController.cs`, `Program.cs`, `StaffAuditActions.cs` (`qr.import`). FE tạo `ImportDialog.tsx` + test (4); sửa `adminQr.ts`, `adminApi.ts` (2 câu lỗi), `app/admin/qr/page.tsx`.
- Kiểm chứng: verify.ps1 PASS (build 0 lỗi; BE 378/378; tsc 0; jest 330/330); `npm run build` PASS; migration áp lên DB dev OK; `Claude outputs/` không bị add.
- Lệch so với task + lý do:
  - Không dùng `ITokenService.cs` mới — hàm `HasValidSignature` đã có sẵn (V10).
  - Sửa thêm ngoài danh sách: `DollToken.cs` (cần hàm gắn lô), `StaffAuditActions.cs`, `adminApi.ts` (câu lỗi tiếng Việt), `GetCurrentStaffId` của `QrController` (V3-016 — đọc sai claim, cần cho luật "preview của chính nhân viên").
  - Migration thêm cột `archived_at` thiếu từ V27 + FK events→tokens trong model (V3-017) — không sửa thì commit lô bị 500.
  - `existsSameBatch` = mã cùng búp bê đã thuộc một lô bất kỳ; `conflict` = mã thuộc búp bê khác (lúc xem trước chưa biết tên lô).
  - Kiểm tay qua UI (chạy `nhap-vao-db.sql` rồi nhập qua dialog, quét mã KIỂM THỬ) **chưa làm** — integration test phủ cùng luồng trên Postgres thật. File `danh-sach-ma.csv` có 50 dòng mã (không thấy dòng thứ 51 "KIỂM THỬ" như task ghi) ⇒ xem trước sẽ là **50 mới**, không phải 51.
- FINDINGS mới: V3-014, V3-015 (🔴), V3-016 (✅), V3-017 (✅), V3-018.
- Việc chủ dự án: deploy backend (bật `RUN_MIGRATIONS_ON_STARTUP=true` 1 lần cho migration `QrImportPreviews`) + frontend; Neon tạo branch backup; nhập file theo mục 8 của task (mong đợi 50 mới); quét thử mã KIỂM THỬ rồi thu hồi.
- Effort task kế: V3-02 = M.

## TASK-V3-00 — Khảo sát + mốc đợt 3 — ✅
- Ngày: 2026-10-07
- Commit: xem `git log --grep "V3-00"`
- File: tạo `docs/v3/V3-00-REPORT.md`; sửa `PROGRESS.md`, `FINDINGS.md` (V3-012). Đưa cả thư mục `docs/v3/` vào git.
- Kiểm chứng: verify.ps1 PASS (build 0 lỗi, BE 365/365, tsc 0, jest 326/326); `git diff --stat -- backend frontend` rỗng.
- Lệch so với task: không.
- Việc chủ dự án: chạy lệnh `gcloud` (§4) và SQL (§5) trong báo cáo; xem Cloudflare Pages có Git integration không (§6).
- Effort task kế: V3-01 = H.
