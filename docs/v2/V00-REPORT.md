# V00 — Báo cáo khảo sát (2026-10-02)

## Git

```
M  AGENTS.md                          (+4 dòng: chuyển hướng sang đợt docs/v2/)
?? docs/v2/                            (thư mục mới, 27 file)
```

- Branch: `main` (HEAD = `a0e18a5 feat(admin): kích hoạt tài khoản (xác thực email) hộ người dùng`)
- Working tree sạch ngoài `AGENTS.md` (file tài liệu, không phải code) — đã xin chủ dự án **gộp vào commit V00**.
- Không có file code thay đổi nào ngoài phạm vi.

## Mốc (Baseline — `verify.ps1 -Baseline`)

```
build_errors = 0
test_passed  = 163
test_failed  = 0
tsc_errors   = 0
jest_passed  = 186
jest_failed  = 0
```

- `dotnet build`: **0 Error, 1 Warning** (cảnh báo trùng version EF Core Relational 9.0.1 vs 9.0.6 ở project `WebApi.IntegrationTests` — xem F-V001).
- `dotnet test`: 163 passed qua 3 project test.
- `npx tsc --noEmit`: 0 error.
- `npm test --ci` (jest): 186 passed.
- File mốc: `docs/fix-plan/_baseline.json` (đã ghi).

## Giả định 1–14 (file inspection + DB query)

| # | Giả định | Kết quả | Bằng chứng |
|---|---|---|---|
| 1 | `AdminController.cs` 1242 dòng, có `[RequireAdminJwt]` class-level | ✅ đúng | `wc -l` = 1242; `grep -n RequireAdminJwt` = `AdminController.cs:17` |
| 2 | `GET admin/accounts` trả entity `PassportAccount` thô (lộ `passwordHash`, token) — N-01 | ✅ đúng | `AdminController.cs:765-780` — `items` là `.ToListAsync()` thẳng, không MapAccount. Ngược lại `VerifyUserEmail` (dòng 813) đã dùng `MapAccount()` |
| 3 | `Character.ProductId` còn + `Product.ModelId` có | ✅ đúng | `Character.cs:13`, `Product.cs:73` |
| 4 | `CheckinService` cộng `accuracyMeters` không giới hạn — N-04 | ✅ đúng | `CheckinService.cs:73-76` — `c.Radius + (int)Math.Ceiling(accuracyMeters.Value)` ⇒ gửi `accuracyMeters=100000` check-in ở bất kỳ đâu |
| 5 | `VietnamMap.tsx` dùng `simplemaps-vietnam.json` — N-08 | ✅ đúng | `VietnamMap.tsx:3` import `simpleMapsData` |
| 6 | `vietnam-merged.geojson` 34 feature, id khớp `vietnam-provinces-2025.json` | ✅ đúng | `count_A = 34, count_B = 34`, `in_A_not_in_B = []`, `in_B_not_in_A = []` |
| 7 | Không có `/scan`; QR admin chỉ chứa chuỗi `VID-…` — N-14 | ✅ đúng | `ls frontend/src/app/scan` không có; `admin/tokens/page.tsx:251` `<QRCodeSVG value={t.token}>` |
| 8 | Form Liên hệ chỉ hiện toast — Dolls F2 | ✅ đúng | `Canvas.tsx:392-405` — `handleContactSubmit` không gọi fetch, chỉ `setContactSubmitted(true)` + toast |
| 9 | `frontend/src/middleware.ts` tồn tại, matcher 3 route, đọc cookie JS — N-10 | ✅ đúng | `middleware.ts:26` (file 26 dòng), matcher `/admin/{dashboard,products,characters}/:path*`, cookie `admin_session` không httpOnly |
| 10 | `vitale_admin_token` dùng ở nhiều file admin | ✅ 13 file | `accounts`, `characters`, `checkpoints`, `dashboard`, `login`, `products`, `regions`, `tokens`, `AdminSidebar`, `AdminGuard`, `FileDropzone`, `useR2Upload`, `middleware` |
| 11 | `Canvas.tsx` ~1000 dòng, ~7 `activeScreen` switch | ✅ đúng | `wc -l` = 1010; `grep 'activeScreen === "'` = 7 hit (profile, assistant×2, passport×2, contact, auth) |
| 12 | Migration mới nhất | ✅ `20260929062040_EnsureRefreshTokensTable` | `ls backend/Infrastructure/Migrations | tail -1` |
| 13 | Bảng `admin_users` có những cột nào | ✅ schema baseline | `id`, `username`, `password_hash`, `created_at` — chưa có các cột B.2 của CONTRACTS (role, email, totp_*, …) ⇒ V03 sẽ migration thêm |
| 14 | Số dòng dữ liệu hiện có | ✅ 1/1/2/1/1 | `admin_users=1, doll_tokens=1, characters=2, products(Doll)=1, passport_accounts=1` — fresh seed, **không** có 3621 (F-030 đã được xử lý ở đợt cũ) |

## R2 — cấu hình

Prefix `tts/` được dùng trong `AzureTtsService.cs:75` (`data:audio/mpeg;base64,…` — local data URI, không ghi R2).
Các hàm `UploadAsync(` ở `R2StorageService.cs:43` + `AdminController.cs:89,118` — key do Controller dev pass, cần output là gì chưa rõ (xem R2 thật).

**CẦN CHỦ DỰ ÁN KIỂM (nguyên văn từ task V00 mục 3.3):**

> Vào Cloudflare Dashboard → R2 → bucket `vitale-assets` (hoặc tên trong `CLOUDFLARE_R2_BUCKET_ASSETS`) → **Settings**:
> 1. **Object lifecycle rules**: chụp màn hình. Nếu có rule xoá object sau N ngày mà KHÔNG giới hạn prefix (áp cho toàn bucket) → phải sửa rule chỉ áp cho prefix `tts/` (hoặc prefix audio đang dùng). Nếu không, model 3D sẽ bị xoá tự động.
> 2. **CORS policy**: dán nội dung hiện tại vào chat.
> 3. **Public access**: domain công khai đang dùng (giá trị `CLOUDFLARE_R2_PUBLIC_URL`) còn hoạt động không.

**Quan trọng cho V07/V08:** `DatabaseSeeder.cs:179-200` chạy `'ON CONFLICT (id) DO UPDATE SET model_url = EXCLUDED.model_url'` mỗi lần khởi động — **sẽ ghi đè bất kỳ file `nangtam.glb` nào Manager upload lên R2 về `/models/*.glb`** (xem F-V004/N-23). Cần xử lý ở V07.

## Công cụ & package

| Tool | Phiên bản |
|---|---|
| .NET SDK | 10.0.102 |
| dotnet-ef | 9.0.6 |
| Node.js | 22.20.0 |
| npm | 10.9.3 |
| Docker | 29.6.1 (daemon đã bật, `vitale_db` healthy) |
| Git | 2.51.0.windows.1 |
| PowerShell | 7.5.4 |
| Playwright | 7 trình duyệt trong cache |

**Frontend packages (đủ cho V02–V25):**
- `d3-geo@3.1.1`
- `topojson-client@3.1.0`
- `qrcode.react@4.2.0`
- `recharts@3.9.2`
- `html5-qrcode@2.3.8`

**AI provider (env):** `MINIMAX_BASE_URL=https://api.minimax.io/v1`, `MINIMAX_MODEL=MiniMax-M3.1-Flash-Preview`. **Cảnh báo:** `appsettings` đang có CẢ Groq (thử TRƯỚC) + MiniMax (dự phòng). Cần user xác nhận provider chính (xem F-V002).

## Rủi ro / việc cần hỏi trước V01

1. **🔴 V-003** (≈ F-001 đợt cũ, chủ dự án tự làm): 3 secret đã lộ trong `.env` — SMTP password cũ, GROQ key cũ. `check-env.ps1` đã in độ dài. **Tôi không đụng `.env` theo AGENTS.md.**
2. **🟠 V-002**: Groq provider thử trước MiniMax — chọn provider chính nào? Nếu MiniMax-first, comment 3 dòng `GROQ_*` trong `backend/WebApi/.env`.
3. **🟡 V-001**: MSB3277 EF Core Relational 9.0.1 vs 9.0.6 conflict trong `WebApi.IntegrationTests` — cảnh báo cũ, không chặn, để V01 trở đi xem xét.
4. **🟠 V-004 (≈ N-23)**: `DatabaseSeeder.cs:179-200` ghi đè `model_url` mỗi lần khởi động — sẽ xử lý ở V07.
5. **No priority**: Trước **V03** cần chạy trên môi trường thật: đặt `ADMIN_BOOTSTRAP_USERNAME`, `ADMIN_BOOTSTRAP_PASSWORD` (xem AGENTS.md README "VII. Chủ dự án tự làm").
7. **Tab `frontend/AGENTS.md`**: Next.js 16 có breaking changes — đọc `node_modules/next/dist/docs/` trước khi viết route/handler mới (V11+).

---

**Trạng thái**: ✅ Hoàn thành V00. Sẵn sàng V01.