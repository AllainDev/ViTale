# TASK-V00 — Khảo sát, ghi mốc, kiểm tra R2 (KHÔNG sửa code)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 0 |
| Phụ thuộc | — |
| Effort | L |
| Kiểu | Đọc + chạy lệnh, ghi báo cáo `docs/v2/V00-REPORT.md` |

## 1. Mục tiêu
Xác nhận mọi giả định mà các task V01–V25 dựa vào, ghi mốc build/test, và phát hiện sớm rủi ro R2 (lifecycle xoá file).
Kết thúc task: có `V00-REPORT.md`, `PROGRESS.md` cập nhật, 1 commit chỉ chứa 2 file đó.

## 2. Phạm vi file
- TẠO: `docs/v2/V00-REPORT.md`
- SỬA: `docs/v2/PROGRESS.md`
- Không sửa file code nào.

## 3. Các bước

### 3.1 Trạng thái git
```bash
git status --short | grep -v '^ M' | head -50
git diff --ignore-cr-at-eol --stat | tail -5
git log --oneline -5
```
- Nếu có file code thay đổi THẬT chưa commit (không chỉ CRLF) → ghi danh sách vào báo cáo và **DỪNG, hỏi chủ dự án** commit trước
  (bài học F1 của đợt Dolls: commit sau sẽ gom nhầm thay đổi cũ).

### 3.2 Ghi mốc
```bash
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/check-env.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1 -Baseline
```
Chép bảng kết quả (build error, test pass/fail theo project, tsc, jest) vào báo cáo mục "Mốc".
Nếu Docker chưa bật: `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/dev-up.ps1` rồi chạy lại.
Chạy thêm integration test (cần Docker):
```bash
cd backend && dotnet test WebApi.IntegrationTests/WebApi.IntegrationTests.csproj 2>&1 | tail -5
```

### 3.3 Kiểm tra R2 (rủi ro N-19) — CHỈ đọc cấu hình, không in secret
Agent không có quyền vào Cloudflare dashboard → ghi vào báo cáo mục "Cần chủ dự án kiểm" đúng nguyên văn:
> Vào Cloudflare Dashboard → R2 → bucket `vitale-assets` (hoặc tên trong `CLOUDFLARE_R2_BUCKET_ASSETS`) → **Settings**:
> 1. **Object lifecycle rules**: chụp màn hình. Nếu có rule xoá object sau N ngày mà KHÔNG giới hạn prefix (áp cho toàn bucket)
>    → phải sửa rule chỉ áp cho prefix `tts/` (hoặc prefix audio đang dùng). Nếu không, model 3D sẽ bị xoá tự động.
> 2. **CORS policy**: dán nội dung hiện tại vào chat.
> 3. **Public access**: domain công khai đang dùng (giá trị `CLOUDFLARE_R2_PUBLIC_URL`) còn hoạt động không.
Agent tìm prefix audio TTS đang dùng:
```bash
grep -rn "UploadAsync(\|\$\"tts\|audio/" backend/Infrastructure backend/WebApi --include=*.cs | grep -v obj
```
Ghi các prefix tìm được (vd `tts/`, `characters/`, `products/`, `images/`, `models/`).

### 3.4 Xác nhận giả định code (mỗi dòng ghi ĐÚNG/SAI + số dòng thật)
| # | Giả định | Lệnh gợi ý |
|---|---|---|
| 1 | `AdminController.cs` 1242 dòng, có `[RequireAdminJwt]` ở class | `wc -l`, `grep -n RequireAdminJwt` |
| 2 | `GET admin/accounts` trả entity `PassportAccount` thô (N-01) | đọc dòng ~764–780 |
| 3 | `Character` còn cột `ProductId`; `Product` có `ModelId` | `grep -n "ProductId\|ModelId" backend/Domain/Entities/Character.cs backend/Domain/Entities/Product.cs` |
| 4 | `CheckinService` cộng `accuracyMeters` không giới hạn (N-04) | đọc `backend/Application/Services/CheckinService.cs` bước 2 |
| 5 | `VietnamMap.tsx` dùng `simplemaps-vietnam.json` | `grep -n simplemaps frontend/src/components/VietnamMap.tsx` |
| 6 | `public/data/vietnam-merged.geojson` có 34 feature, `properties.id` khớp `vietnam-provinces-2025.json` | `node -e "const g=require('./frontend/public/data/vietnam-merged.geojson');console.log(g.features.length, g.features.map(f=>f.properties.id).join(','))"` (đổi tên file sang .json tạm nếu node không đọc được — hoặc dùng `python -c`) |
| 7 | Không có trang `/scan`, QR admin chỉ chứa chuỗi token | `ls frontend/src/app`, `grep -n QRCodeSVG frontend/src/app/admin/tokens/page.tsx` |
| 8 | Form Liên hệ chỉ hiện toast (`handleContactSubmit`) | `grep -n -A8 "handleContactSubmit = " frontend/src/components/Canvas.tsx` |
| 9 | `frontend/src/middleware.ts` tồn tại, matcher 3 route | `cat frontend/src/middleware.ts` |
| 10 | Admin token key `vitale_admin_token` dùng ở những file nào | `grep -rln vitale_admin_token frontend/src` |
| 11 | Số dòng `Canvas.tsx` và các `activeScreen` đang render | `wc -l`, `grep -n 'activeScreen === "' frontend/src/components/Canvas.tsx` |
| 12 | Migration mới nhất | `ls backend/Infrastructure/Migrations | tail -4` |
| 13 | Bảng `admin_users` có những cột nào | `docker exec vitale_db psql -U postgres -d vitale_db -c "\d admin_users"` |
| 14 | Số dòng dữ liệu hiện có | `docker exec vitale_db psql -U postgres -d vitale_db -c "select (select count(*) from admin_users) admins,(select count(*) from doll_tokens) tokens,(select count(*) from characters) models,(select count(*) from products where product_type='Doll' or product_type='0') dolls,(select count(*) from passport_accounts) accounts;"` (nếu `product_type` lưu kiểu khác, ghi kiểu thật) |

### 3.5 Kiểm tra công cụ
```bash
node -v; npm -v; dotnet --version; docker --version
cd frontend && npm ls d3-geo topojson-client qrcode.react recharts html5-qrcode 2>&1 | head -20
```

## 4. Mẫu `V00-REPORT.md`
```markdown
# V00 — Báo cáo khảo sát (2026-10-xx)
## Git
## Mốc (build/test/tsc/jest/integration)
## Giả định 1–14 (bảng ĐÚNG/SAI + ghi chú)
## R2: prefix đang dùng + CẦN CHỦ DỰ ÁN KIỂM (lifecycle, CORS, public URL)
## Công cụ & package
## Rủi ro / việc cần hỏi trước V01
```

## 5. Kiểm chứng
- `git diff --name-only HEAD` sau commit: chỉ `docs/v2/V00-REPORT.md`, `docs/v2/PROGRESS.md`.

## 6. Commit
`docs(v2): V00 khảo sát hiện trạng và ghi mốc`

## 7. Bẫy thường gặp
- Đừng "tiện tay" sửa lỗi thấy được — chỉ ghi.
- Không `cat .env`. `check-env.ps1` đã in độ dài biến.
- `verify.ps1 -Baseline` chỉ chạy MỘT lần trong cả đợt v2.
