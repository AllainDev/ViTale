# FINDINGS — v3 (agent ghi khi phát hiện vấn đề NGOÀI phạm vi task đang làm; KHÔNG tự sửa)

## Mẫu
```markdown
### V3-NNN — <tiêu đề ngắn>
- **Phát hiện khi làm**: TASK-V3-xx
- **File / dòng**: path/to/file:123
- **Mức độ**: 🔴 / 🟠 / 🟡 / 🟢
- **Mô tả**: <chuyện gì sai, bằng chứng (lệnh + output)>
- **Vì sao không sửa ngay**: <ngoài phạm vi / cần quyết định>
- **Đề xuất**: <nên làm gì>
- **Trạng thái**: 🆕 mới / 👀 đã báo / ✅ đã xử lý ở TASK-V3-xx / 🗑️ bỏ qua
```

## Danh sách (khảo sát của Claude ngày 2026-10-07, đọc code + gọi thử site thật)

### V3-025 — Secret cũ đã lộ vẫn nằm trong `.env` trên máy dev
- **Phát hiện khi làm**: TASK-V3-23 (`scripts/check-env.ps1` báo FAIL — script chỉ so khớp, không in giá trị; Claude không mở `.env`)
- **File / dòng**: `backend/WebApi/.env` (máy chủ dự án) — SMTP password cũ, GROQ key cũ (đã công khai trước đây); `.env` local cũng thiếu `STAFF_SECRET_KEY` nên backend dev không khởi động nếu không đặt biến này
- **Mức độ**: 🟠 — nếu các giá trị này còn hiệu lực ở nhà cung cấp thì ai cũng dùng được
- **Đề xuất**: chủ dự án xác nhận đã thu hồi (revoke) ở Brevo/Groq, xoá khỏi `.env`, thêm `STAFF_SECRET_KEY` dev (base64 32 byte) vào `.env` local.
- **Trạng thái**: 🆕 — việc tay của chủ dự án (đụng secret ⇒ Claude không tự sửa)

### V3-024 — Trợ lý: chip gợi ý của khung chat chồng lên chip demo khách
- **Phát hiện khi làm**: TASK-V3-15 (ảnh màn khoá khách 1280/375)
- **File / dòng**: `components/Chat/CompanionChatOverlay.tsx` (gợi ý sau lời chào) + `GuestDemo.tsx` (3 chip demo) — cả hai đặt tuyệt đối ở đáy khung
- **Mức độ**: 🟡
- **Mô tả**: ở chế độ khách, 6 chip gợi ý của lời chào và 3 chip demo nằm đè lên nhau (có từ V3-08, không do V3-15).
- **Vì sao không sửa ngay**: đổi bố cục khung chat ngoài phạm vi 4 màn của V3-15.
- **Đề xuất**: khách chỉ hiện 1 bộ chip (demo), hoặc xếp chip lời chào vào cùng luồng với GuestDemo. Làm ở V3-23.
- **Trạng thái**: ✅ TASK-V3-23 — khách (hoặc chưa biết quota) chỉ thấy 3 chip demo, thành viên chỉ thấy chip gợi ý thật; khung chat neo `bottom-full` trên cột chip + ô nhập ⇒ không chồng ở 1280 / 375.

### V3-001 — Có thể mọi khách đang dùng chung 1 "IP" trên Cloud Run
- **File / dòng**: `backend/WebApi/Program.cs` ~172–220 (`ForwardedHeadersOptions`)
- **Mức độ**: 🔴
- **Mô tả**: Không đặt `TRUSTED_PROXIES` ⇒ code tắt `X-Forwarded-For` và dùng IP TCP. Trên Cloud Run, IP TCP là của hạ tầng Google, không phải của khách ⇒ rate limit theo IP, lượt chat thử theo IP (D14), khoá claim sai mã (D15) có thể đang **dùng chung cho mọi người**. Chưa xác minh được giá trị env production.
- **Đề xuất**: V3-00 kiểm log; V3-03 sửa (Cloud Run: tin đúng 1 lớp `X-Forwarded-For`), V3-04 chuyển sang `X-Real-IP` do proxy ký.
- **Trạng thái**: ✅ TASK-V3-03 (Cloud Run XFF) + TASK-V3-04 (X-Real-IP qua proxy có secret) — chờ chủ dự án kiểm thật

### V3-002 — Lô 01 (50 mã đã in) chưa có trên DB production
- **File / dòng**: trang `/admin/qr` production chỉ có 2 mã (lô `20261006-0915`, `20261006-0013`); `Claude outputs/qr-lo-01-nang-tam/noi-bo/nhap-vao-db.sql` chưa chạy trên production (D17 mục 4)
- **Mức độ**: 🔴 — khách mua hộp quét sẽ báo mã không hợp lệ
- **Đề xuất**: V3-01.
- **Trạng thái**: 👀 đã báo — công cụ nhập có ở V3-01 (`/admin/qr` → Nhập mã); chủ dự án nhập file lô 01 trên production (không tự ghi DB production).

### V3-003 — Xuất ZIP mã QR hỏng trên production
- **File / dòng**: `frontend/src/lib/adminQr.ts` `exportZip` gọi `fetch('/api/v1/admin/qr/export')` (đường dẫn tương đối)
- **Mức độ**: 🟠 — trên production gọi vào Cloudflare Pages (không có API) thay vì `api.vitale.com.vn`
- **Đề xuất**: V3-02 dùng `API_BASE_URL`; sau V3-04 đường dẫn tương đối sẽ đúng trở lại.
- **Trạng thái**: ✅ TASK-V3-02 (exportZip qua adminFetch + API_BASE_URL)

### V3-004 — Admin hiện "Không kết nối được máy chủ" cho MỌI lỗi không phải API
- **File / dòng**: `frontend/src/lib/adminApi.ts:57` (`adminErrorText`)
- **Mức độ**: 🟠 — lỗi JavaScript (vd đọc thuộc tính của `undefined`) cũng hiện như mất mạng ⇒ che nguyên nhân tab "Lô mã" lỗi trên production
- **Đề xuất**: V3-02 — ghi lỗi thật qua `clientLog`, phân biệt lỗi mạng (`TypeError: Failed to fetch`) với lỗi khác.
- **Trạng thái**: ✅ TASK-V3-02 (chỉ TypeError fetch là mất kết nối; lỗi khác có mã tra cứu + clientLog). Gốc lỗi tab Lô mã = V3-017 (thiếu cột archived_at ⇒ 500) + V3-015.

### V3-005 — SSE chat gửi thông báo lỗi kỹ thuật nguyên văn cho khách
- **File / dòng**: `backend/WebApi/Controllers/ChatController.cs` ~366, ~376 (`WriteSseEvent("error", new { message = streamError })`, `ex.Message`)
- **Mức độ**: 🟠 — trái D10
- **Đề xuất**: V3-03 — trả `{ errorCode, traceId }`, ghi chi tiết vào log.
- **Trạng thái**: ✅ TASK-V3-03

### V3-006 — `/health` công khai lộ trạng thái DB + phiên bản
- **File / dòng**: `backend/WebApi/Controllers/HealthController.cs`; kiểm thật: `GET https://api.vitale.com.vn/health` ⇒ `{"status":"healthy","timestamp":…,"database":"connected","version":"1.0.0"}`
- **Mức độ**: 🟡
- **Đề xuất**: V3-03 — chỉ trả `{ status }`, chi tiết chuyển sang `/api/v1/admin/system/health`.
- **Trạng thái**: ✅ TASK-V3-03

### V3-007 — Đăng nhập tự động `?dev=1` nằm trong bản build production
- **File / dòng**: `frontend/src/components/CanvasWrapper.tsx` (khối "Dev bypass", gửi `dev@vitale.vn` / mật khẩu cứng)
- **Mức độ**: 🟡 — tài khoản dev không seed ở production (V31) nên hiện vô hại, nhưng mật khẩu nằm trong JS công khai
- **Đề xuất**: V3-03 — chỉ chạy khi `process.env.NODE_ENV === 'development'`.
- **Trạng thái**: ✅ TASK-V3-03

### V3-008 — Trang Mã QR: nhãn lạ, trạng thái tiếng Anh, cột Chủ trống
- **File / dòng**: `frontend/src/app/admin/qr/page.tsx:96` (`D15`), `:99` (chip "Lọc: 44444444" khi không tìm thấy tên búp bê); `components/admin/qr/TokenTable.tsx` (in thẳng `claimed`; cột Chủ đọc `ownerEmailMasked` nhưng API danh sách trả null)
- **Mức độ**: 🟡
- **Đề xuất**: V3-02.
- **Trạng thái**: ✅ TASK-V3-02

### V3-009 — Còn chữ "AI Passport" / "Hộ chiếu AI"
- **File / dòng**: `frontend/src/lib/locales/en.ts` (dòng 13, 19, 33, 96, 172, 352, 353, 378, 379, 434, 624…), `vi.ts` tương ứng
- **Mức độ**: 🟡
- **Đề xuất**: V3-07.
- **Trạng thái**: ✅ V3-07 (đổi thành Digital Passport / Hộ chiếu số; bỏ chữ "AI" ở các câu khách khác; xoá `src/dictionaries/` không ai dùng).

### V3-010 — Bán kính check-in bị chặn 10–1000 m
- **File / dòng**: `backend/Domain/Entities/Checkpoint.cs` (`Create`, `UpdateRadius`)
- **Mức độ**: 🟡 — không đặt được 1,5 km / 3 km cho điểm đến rộng (E5)
- **Đề xuất**: V3-10.
- **Trạng thái**: ✅ V3-10 (50–5000 m + CHECK ở DB; mặc định theo loại 150/400/1500/3000).

### V3-011 — Model cũ còn trong repo
- **File / dòng**: `frontend/public/models/avatar.glb` (6,4 MB), `backend/Infrastructure/Persistence/DatabaseSeeder.cs` ~240 (nhân vật dùng `/models/avatar.glb`), chuỗi `missingModel` trong locales
- **Mức độ**: 🟢
- **Đề xuất**: V3-05.
- **Trạng thái**: ✅ TASK-V3-05

### V3-012 — Service worker có thể giữ bản cũ khi đổi URL
- **File / dòng**: `frontend/public/sw.js`
- **Mức độ**: 🟢
- **Đề xuất**: V3-06 kiểm sw.js cache gì; đổi route xong phải đảm bảo người đã vào site trước đó không kẹt bản cũ.
- **Trạng thái**: ✅ V3-06 đã xoá `public/sw.js` (V3-00: không được đăng ký ở đâu, viết cú pháp TS ⇒ không ai từng cài).

### V3-013 — `loadtest.js` ở gốc repo đặt ngưỡng không thực tế
- **File / dòng**: `loadtest.js` (k6, `p(95)<200`, bắn 50 VU vào đâu chưa rõ)
- **Mức độ**: 🟢 — chạy vào production có thể làm Cloud Run bật nhiều instance (tốn tiền)
- **Đề xuất**: V3-22 thay bằng thư mục `loadtest/`.
- **Trạng thái**: ✅ TASK-V3-22 (xoá `loadtest.js`, thay bằng `loadtest/`).

## Phát hiện khi chạy đợt 3 (Claude Code)

### V3-014 — "Tạo lô mã" ở trang Mã QR không sinh mã nào
- **Phát hiện khi làm**: TASK-V3-01
- **File / dòng**: `backend/Infrastructure/Services/QrTokenAdminService.cs:48-53` (vòng lặp placeholder rỗng), `UpdateBatchAsync` ném `NotImplementedException`
- **Mức độ**: 🟠 — `POST /admin/qr/batches` tạo lô rỗng (0 mã); mã thật chỉ sinh được ở tab QR của búp bê (`DollsController.GenerateTokens`, không gắn `BatchId`)
- **Đề xuất**: V3-02 — `CreateBatchAsync` gọi `ITokenService.GenerateTokensAsync` rồi `AssignBatch` (đã có từ V3-01).
- **Trạng thái**: ✅ TASK-V3-02

### V3-015 — `adminQr.ts` gọi API bằng `request` của site khách, không phải `adminFetch`
- **Phát hiện khi làm**: TASK-V3-01
- **File / dòng**: `frontend/src/lib/adminQr.ts` (mọi hàm trừ `importPreview/importCommit`)
- **Mức độ**: 🔴 — thiếu header `X-ViTale-Staff` ⇒ mọi thao tác ghi (thu hồi, in, chuyển, tạo lô) bị 403 `CSRF_HEADER_MISSING`; lỗi là `ApiError` chứ không phải `AdminApiError` ⇒ `adminErrorText` luôn hiện "Không kết nối được máy chủ" (gốc của V3-004 trên trang QR).
- **Đề xuất**: V3-02 chuyển toàn bộ sang `adminFetch` (V3-01 đã dùng `adminFetch` cho 2 hàm nhập mã).
- **Trạng thái**: ✅ TASK-V3-02

### V3-016 — `QrController` đọc sai claim nhân viên ⇒ staffId luôn `Guid.Empty`
- **Phát hiện khi làm**: TASK-V3-01
- **File / dòng**: `backend/WebApi/Controllers/Admin/QrController.cs` `GetCurrentStaffId` (đọc `tid`/`tenantid`, đúng ra `StaffClaims.StaffId`)
- **Mức độ**: 🟠 — event/lô ghi người tạo rỗng; preview nhập mã không ràng buộc được nhân viên
- **Trạng thái**: ✅ TASK-V3-01 (claim) + TASK-V3-02 (thêm [RequirePasswordChanged])

### V3-017 — Migration V27 thiếu cột `doll_token_batches.archived_at`
- **Phát hiện khi làm**: TASK-V3-01
- **File / dòng**: `backend/Infrastructure/Migrations/20261003154215_QrBatchesEventsClaimFailures.cs` (SQL viết tay)
- **Mức độ**: 🔴 — mọi INSERT lô lỗi `42703 column "archived_at" does not exist` (500) trên DB tạo bằng migration (production)
- **Trạng thái**: ✅ migration `QrImportPreviews` thêm `ADD COLUMN IF NOT EXISTS archived_at` + khai báo FK `doll_token_events → doll_tokens` trong model (EF chèn đúng thứ tự).

### V3-018 — Jest không có alias `@/`
- **Phát hiện khi làm**: TASK-V3-01
- **File / dòng**: `frontend/jest.config.js` (không có `moduleNameMapper`)
- **Mức độ**: 🟢 — component import `@/…` không test được bằng jest; phải dùng đường dẫn tương đối
- **Đề xuất**: thêm `moduleNameMapper: { '^@/(.*)$': '<rootDir>/src/$1' }` khi có task đụng jest config.
- **Trạng thái**: 👀 đã báo — đề xuất task nhỏ kế tiếp (thêm `moduleNameMapper` vào `jest.config.js`); chưa task nào cần.

### V3-019 — ZIP xuất mã QR không có ảnh QR, không đánh dấu "đã xuất"
- **Phát hiện khi làm**: TASK-V3-02
- **File / dòng**: `backend/Infrastructure/Services/QrExportService.cs` (chỉ `manifest.csv` + `print-sheet.html` có ô "QR" giả; không gọi `MarkExported`)
- **Mức độ**: 🟠 — E8 coi "ZIP PNG/SVG + manifest" là đủ để gửi bên thiết kế, nhưng thực tế ZIP chưa có ảnh QR nào; `isExported` không bao giờ bật ⇒ luật "đã xuất thì không xoá cứng" không có hiệu lực
- **Vì sao không sửa ngay**: sinh SVG QR ở server cần thư viện QR (backend chưa có, không được tự thêm package)
- **Đề xuất**: chủ dự án quyết: (a) thêm package `QRCoder` (MIT, miễn phí) để sinh SVG/PNG trong ZIP; hoặc (b) cho bên thiết kế dùng cột `qrUrl` trong `manifest.csv` để tự sinh QR. Dù chọn gì cũng nên gọi `MarkExported` khi xuất.
- **Trạng thái**: ✅ chủ dự án chọn (a). ZIP giờ có `svg/`, `png/` (~1080 px, ECC Q — cùng quy cách lô 01), `HUONG-DAN-DESIGNER.txt`, print-sheet nhúng QR thật; xuất xong gọi `MarkExported`. Test `QrExportZip_HasPngSvgAndGuide`.

### V3-023 — Dữ liệu dev: 32 điểm seed chưa gắn khu vực / tỉnh
- **Phát hiện khi làm**: TASK-V3-18 (`scripts/audit-locations.sql` trên DB dev)
- **Mức độ**: 🟢 dev; ❓ production chưa kiểm
- **Mô tả**: DB dev có 0 khu vực, 32 điểm seed (Hà Nội, TP.HCM, Đà Nẵng) chỉ có cột chữ cũ `region`, `region_id` null, không ảnh/câu chuyện, `sort_order` đều 0. Sau "Đồng bộ 34 tỉnh" vẫn phải gắn tỉnh cho từng điểm (form sửa) hoặc xoá.
- **Đề xuất**: chủ dự án chạy `scripts/audit-locations.sql` (chỉ SELECT) trên production để biết dữ liệu thật trước khi bấm đồng bộ.
- **Trạng thái**: 👀 chủ dự án chạy `scripts/audit-locations.sql` (chỉ SELECT) trên production trước khi bấm "Đồng bộ 34 tỉnh".

### V3-022 — PATCH điểm check-in bỏ qua `latitude`/`longitude`
- **Phát hiện khi làm**: TASK-V3-18
- **File / dòng**: `PatchCheckpointRequest.cs`, `ContentController.PatchCheckpoint`
- **Mức độ**: 🟠 — admin sửa tọa độ, báo thành công nhưng không lưu
- **Trạng thái**: ✅ đã xử lý ở TASK-V3-18 (thêm 2 trường, bắt buộc gửi cùng nhau, kiểm khung VN qua `UpdateCoordinates`).

### V3-021 — Lỗi khi stream chat chưa bao giờ đọc `errorCode`
- **Phát hiện khi làm**: TASK-V3-08.1
- **File / dòng**: frontend/src/context/ChatContext.tsx (nhánh `!res.ok`)
- **Mức độ**: 🟠
- **Mô tả**: lỗi ném ra chỉ có `HTTP <status>`, không mang `code` ⇒ nhánh `CHAT_LOGIN_REQUIRED` / `CHAT_DAILY_LIMIT_REACHED` không bao giờ chạy.
- **Trạng thái**: ✅ đã xử lý ở TASK-V3-08.1 (đọc JSON lỗi, hiện câu theo mã).

### V3-020 — `npm run build` và `next dev` dùng chung `.next` ⇒ dev server hỏng manifest
- **File / dòng**: `frontend/playwright.config.ts` (`webServer: npm run dev`)
- **Mức độ**: 🟢 — chỉ ảnh hưởng chạy e2e trên máy dev
- **Triệu chứng**: chạy `npm run build` rồi `npx playwright test` ⇒ `SyntaxError: Unexpected non-whitespace character after JSON` từ dev server, trang trả 500 ngẫu nhiên. Lần biên dịch đầu của `next dev` khi nhiều worker gọi song song cũng thỉnh thoảng trả 500.
- **Cách tránh**: xoá `frontend/.next` trước khi chạy e2e sau một lần build; lần chạy đầu có thể lỗi, chạy lại PASS.
- **Đề xuất**: e2e chạy trên bản static (`out/`) giống production — cần một static server hiểu `/en` ⇒ `en.html` (chưa có trong package; không tự thêm).
- **Trạng thái**: 👀 đã báo — V3-23 gặp lại: lần chạy đầu khi Playwright tự bật dev server (biên dịch nguội) `chat-stability` thỉnh thoảng lỗi `Unable to capture screenshot`; chạy lại / dùng dev server đang chạy ⇒ PASS. Đề xuất giữ nguyên (chỉ ảnh hưởng máy dev).
