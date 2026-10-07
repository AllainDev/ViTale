# TASK-V25 — Kiểm tra tổng: e2e, bảo mật, a11y, mobile, tài liệu

| Mục | Giá trị |
|---|---|
| Giai đoạn | 4 |
| Phụ thuộc | V00–V24 (+ P10) |
| Effort | M |
| Kiểu | Chủ yếu chạy & ghi báo cáo `docs/v2/V25-REPORT.md`; chỉ VIẾT test e2e mới; lỗi tìm thấy ⇒ FINDINGS (không sửa trong task này) |

## 1. Playwright e2e (frontend, mock API bằng `page.route` — không cần backend thật)
TẠO trong `frontend/e2e/`:
| File | Kịch bản |
|---|---|
| `scan-claim.spec.ts` | (1) chưa đăng nhập: mở `/scan#t=VID-ABCD-EFGH-JKMN` ⇒ URL thành `/?screen=auth&reason=claim`, có dải thông báo, `localStorage['vitale:pendingClaim']` có mã, thanh địa chỉ không còn `#t=` ở `/scan`. (2) mock `/auth/login` 200 + `/auth/profile` registered ⇒ đăng nhập ⇒ request `POST /me/dolls/claim` với đúng token ⇒ tới `/?screen=assistant&unlocked=…`. (3) mock claim 409 `TOKEN_CLAIMED_BY_OTHER` ⇒ thấy câu tiếng Anh đúng, không nút "Thử lại", localStorage bị xoá. |
| `admin-login.spec.ts` | mock `/admin/auth/login` ⇒ `enroll` (otpauthUri) ⇒ QR hiển thị, nhập 6 số ⇒ mock enroll trả 10 mã ⇒ nút Tiếp tục bị khoá tới khi tick ⇒ tới `/admin/account?force=1` khi `mustChangePassword`. Kiểm mọi request admin có header `X-ViTale-Staff: 1`, không có `Authorization`, localStorage không có khoá admin. |
| `admin-roles.spec.ts` | mock `/admin/auth/me` role Manager ⇒ menu không có "Người dùng"; mở `/admin/users` ⇒ thấy màn không có quyền và KHÔNG có request `/admin/users`. Role Admin ⇒ không có "Búp bê". |
| `contact-request.spec.ts` | chọn "Đặt mua búp bê" ⇒ ô Nơi nhận xuất hiện; gửi thiếu ⇒ ô lỗi có `aria-invalid`; mock 201 `{code:'VT-7K2M9Q'}` ⇒ màn cảm ơn hiện mã. Ô honeypot không thấy được và không focus được bằng Tab. |
| `passport-map.spec.ts` | mock checkpoints (HN visited) ⇒ đếm 34 `[data-province]`, thấy "Hoang Sa"/"Truong Sa"; Tab tới Hà Nội + Enter ⇒ panel mở. |
| `i18n.spec.ts` | khách mới ⇒ `<html lang="en">`; bấm VI ⇒ `lang="vi"`, tiêu đề tab đổi; F5 giữ VI. |
Giữ cấu hình Playwright hiện có (TASK-20 cũ: `/showcase`, artifacts). Chạy: `cd frontend && npx playwright test` (cần `npm run dev` hoặc `webServer` trong config — dùng đúng cách config hiện có).

## 2. Kiểm bảo mật (chạy lệnh, dán kết quả)
| # | Kiểm | Cách | Đạt khi |
|---|---|---|---|
| S1 | Cookie nhân viên | DevTools sau đăng nhập admin | `vitale_staff` HttpOnly, Secure (prod), SameSite Lax, Path `/api/v1/admin` |
| S2 | Không token trong JS/bundle | `grep -rn "vitale_admin_token\|STAFF_SECRET\|JWT_SECRET\|DOLL_TOKEN_HMAC" frontend/.next/static` sau build | rỗng |
| S3 | CSRF | `curl -X POST …/api/v1/admin/auth/logout -H "Cookie: vitale_staff=x"` | 403 `CSRF_HEADER_MISSING` |
| S4 | Phân quyền | test `StaffRoleSeparationTests` + tay: cookie Manager gọi `/admin/users`, `/admin/system/health` | 403 |
| S5 | Lỗi không lộ | gọi 1 endpoint gây 500 (tạm tắt DB) | body chỉ có `errorCode/error/traceId/timestamp` |
| S6 | Check-in gian lận | `accuracyMeters: 100000` | 422 |
| S7 | Rate limit | 6 lần login admin sai/phút; 6 phiếu/10 phút | 429 |
| S8 | Lỗ hổng gói | `cd backend && dotnet list package --vulnerable --include-transitive`; `cd frontend && npm audit --omit=dev` (CHỈ đọc, KHÔNG `audit fix`) | ghi bảng; HIGH/CRITICAL ⇒ FINDINGS |
| S9 | Header bảo mật | `curl -I` API | có `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `X-Trace-Id` |
| S10 | Mã QR không vào log | sau kịch bản scan, `select path from app_error_logs order by created_at desc limit 20` + log file | không chứa `VID-` |
| S11 | Seed | DB production-like (ASPNETCORE_ENVIRONMENT=Production, không biến bootstrap) | không tạo `admin`/`manager` mặc định |

## 3. A11y & mobile
- Lighthouse mobile (Accessibility, Best Practices) cho: trang chủ, Búp bê, chi tiết Nàng Tấm, Hộ chiếu, Trợ lý 3D, Liên hệ, Đăng nhập, `/scan`, `/admin/login` ⇒ bảng điểm (mục tiêu A11y ≥ 90).
- Bàn phím thuần: đi hết luồng đăng nhập → Hộ chiếu → chọn tỉnh → check-in (mock vị trí) → Liên hệ → gửi.
- 375 px: không cuộn ngang mọi màn (`document.documentElement.scrollWidth <= 375` trong Playwright cho từng màn — thêm vào `i18n.spec.ts` hoặc file riêng).
- `prefers-reduced-motion` & `prefers-reduced-transparency`: chụp màn hình trước/sau.

## 4. Tài liệu
- Cập nhật `README.md` gốc: mục "Quản trị" (2 role, 2FA, bootstrap admin, khôi phục khi mất điện thoại = Admin khác `reset-2fa`), mục "Mã QR búp bê" (URL `/scan#t=`, in thiệp từ admin), biến môi trường mới (01-CONTRACTS F).
- `docs/v2/PROGRESS.md`: bảng tổng V00–V25 + P10.
- `docs/v2/V25-REPORT.md`: kết quả mục 1–3, danh sách FINDINGS còn mở xếp theo mức độ, đề xuất đợt sau.

## 5. Kiểm chứng
`npx playwright test` PASS (mọi spec mới); `verify.ps1` không hồi quy; báo cáo đủ 4 mục.

## 6. Commit
`test(v2): V25 e2e luồng quét QR/admin/phiếu/bản đồ, kiểm tra bảo mật–a11y, cập nhật tài liệu`
