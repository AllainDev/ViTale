# TASK-V20 — Tách & làm lại màn Đăng nhập/Đăng ký, Hồ sơ, Liên hệ và các trang `/auth/*` theo phong cách D9

| Mục | Giá trị |
|---|---|
| Giai đoạn | 4 |
| Phụ thuộc | V19, V14 (V11 đã sửa luồng sau đăng nhập — giữ nguyên hành vi đó) |
| Effort | H |
| Xử lý | Yêu cầu user #2 (giao diện thống nhất homepage), #3 (song ngữ), #6 (lỗi đơn giản) |

## 1. Mục tiêu (kiểm được)
1. `Canvas.tsx` không còn JSX của màn `auth` và `profile` — tách thành `components/account/AuthScreen.tsx`, `ProfileScreen.tsx` (state + handler đi theo). `Canvas.tsx` giảm ≥ 300 dòng.
2. 3 màn + 5 trang `/auth/*` dùng chung font homepage (Fraunces tiêu đề, Nunito nội dung, dòng viết tay Dancing Script dưới tiêu đề — chỉ ở bản EN theo quy tắc song ngữ), chất liệu V19, nền `AppBackground`.
3. Backend auth trả mã lỗi `AUTH_*` (contract A.1); frontend hiển thị theo mã — bỏ `translateAuthError` so khớp chuỗi tiếng Anh.
4. Không còn chữ cứng EN/VI trong các file này (mọi chữ qua `t.*`).

## 2. Phạm vi file
TẠO: `frontend/src/components/account/AuthScreen.tsx`, `ProfileScreen.tsx`, `AuthPageShell.tsx`, `PasswordField.tsx` (ô mật khẩu có nút hiện/ẩn + gợi ý chính sách), `SocialButtons.tsx` (bọc 2 nút Google/Facebook có sẵn theo style neu),
`frontend/src/components/account/__tests__/AuthScreen.test.tsx`
SỬA: `frontend/src/components/Canvas.tsx`, `frontend/src/components/contact/ContactScreen.tsx` (chỉ giao diện), `frontend/src/app/auth/forgot-password/page.tsx`, `reset-password/page.tsx`, `verify-email/page.tsx`, `callback/page.tsx`, `facebook/callback/page.tsx`,
`frontend/src/lib/locales/vi.ts`, `en.ts`, `frontend/src/lib/passwordPolicy.ts` (chỉ nếu cần export thêm hàm kiểm từng luật),
`backend/WebApi/Controllers/AuthController.cs` (CHỈ các nhánh trả lỗi của: register, login, verify-email, forgot-password, reset-password, resend-verification, change-password — đổi `return BadRequest/Unauthorized(new { error = … })` thành `throw new AppException(code, status, sameEnglishMessage)`),
test backend `AuthFlowTests.cs` (cập nhật assertion đọc `errorCode` — KHÔNG nới lỏng)
XOÁ: hàm `translateAuthError` (và file của nó nếu chỉ chứa hàm này) sau khi không còn chỗ dùng.

## 3. Backend: bảng mã lỗi auth
| Endpoint & tình huống | Mã |
|---|---|
| login: không có tài khoản / sai mật khẩu / tài khoản OAuth không có mật khẩu / đã xoá | `AUTH_INVALID_CREDENTIALS` 401 |
| login: `IsLocked` (chưa xoá) | `AUTH_ACCOUNT_LOCKED` 403 |
| login: chưa xác minh email | `AUTH_EMAIL_NOT_VERIFIED` 403 |
| register: email đã có | `AUTH_EMAIL_TAKEN` 409 |
| verify-email / reset-password: token sai/hết hạn | `AUTH_TOKEN_INVALID` 400 |
| change-password: mật khẩu cũ sai | `WRONG_CURRENT_PASSWORD` 400 (dùng lại) |
| validator FluentValidation (nếu có) | giữ `VALIDATION_ERROR` + `details.fields` của V01 |
forgot-password và resend-verification giữ phản hồi 200 chung chung (chống dò email) — KHÔNG thêm mã lỗi.
Kiểm: thứ tự kiểm ở login phải là (1) tài khoản tồn tại & chưa xoá (2) mật khẩu đúng (3) khoá (4) xác minh — kiểm khoá SAU mật khẩu để không lộ tài khoản bị khoá cho người không biết mật khẩu. Ghi rõ comment.

## 4. Giao diện (spec đo được)
### 4.1 `AuthPageShell` (dùng cho 5 trang `/auth/*` và có thể bọc nội dung `AuthScreen`)
Nền `AppBackground` (fixed) + khung giữa `min-h-[100svh] grid place-items-center px-5 py-16`; logo `/brand/vitale-logo.png` cao 40 px link về `/`; `LanguageSwitch` có sẵn ở góc phải trên;
nội dung trong `GlassCard strong padding="lg"` rộng `max-w-[440px] w-full`; tiêu đề `font-heading text-[28px] sm:text-[34px] text-muc leading-tight`; dòng phụ `text-chu-phu`.
### 4.2 `AuthScreen` (màn `?screen=auth`)
- Bỏ ảnh `lh3.googleusercontent` lớp phủ cũ.
- Bố cục ≥ lg: 2 cột trong container 1100 px — trái: ảnh búp bê Nàng Tấm (`/images/dolls/nang-tam/nang-tam-non-quai-thao.webp`, `next/image`, khung kính `glass-tint-pink`, bo 32 px) + câu `t.auth.sideTitle` (Fraunces) + 3 lợi ích có icon (mở khoá trò chuyện 3D · sưu tầm tem Hộ chiếu · lưu búp bê của bạn); phải: form. Mobile: chỉ form, ảnh thu nhỏ 96 px tròn ở đầu.
- `SegmentedControl` Đăng nhập | Tạo tài khoản. Dải thông báo mở khoá (V11) giữ ở đầu form, style `glass-tint-pink rounded-2xl p-3 flex gap-3`.
- `SocialButtons` (Google, Facebook) dạng `Button variant="neu"` full width, icon thương hiệu chuẩn, trên form email; dải phân cách "hoặc" (`t.auth.or`).
- Field: Họ tên (chỉ đăng ký) · Email (`type="email" autoComplete="email" inputMode="email"`) · `PasswordField` (`autoComplete` = `current-password` / `new-password`). Đăng ký: hiện checklist chính sách mật khẩu cập nhật theo từng phím (✓ xanh ngọc / • xám) lấy luật từ `passwordPolicy.ts`.
- Link "Quên mật khẩu?" → `/auth/forgot-password`.
- Nút chính `Button variant="primary"` full width, trạng thái loading có spinner + chữ `t.ui.loading`.
- Lỗi: hộp `role="alert"` nền `bg-[#FDECEC] text-do-son rounded-2xl p-3` với câu theo mã: map `AUTH_INVALID_CREDENTIALS` ⇒ `t.auth.errInvalid`, `AUTH_ACCOUNT_LOCKED` ⇒ `t.auth.errLocked` (kèm link Liên hệ topic=account), `AUTH_EMAIL_NOT_VERIFIED` ⇒ `t.auth.errNotVerified` + nút "Gửi lại email xác minh" (gọi resend), `AUTH_EMAIL_TAKEN` ⇒ `t.auth.errEmailTaken` + nút chuyển sang Đăng nhập; còn lại `userMessage`.
  Thêm các key này vào `errors` hoặc `auth` (chọn `auth`, đủ EN/VI).
- Đăng ký thành công: thay form bằng khối xác nhận (icon phong bì, `format(t.auth.checkEmail, { email })`, nút "Gửi lại", nút "Về đăng nhập").
### 4.3 `ProfileScreen`
- Đầu: avatar (giữ dicebear hiện có) + tên + email + chip nguồn đăng nhập.
- Lưới thẻ kính (≥ md 2 cột): **Búp bê của tôi** (danh sách từ `dollsApi.mine()`: ảnh, tên, ngày mở khoá, nút "Trò chuyện" ⇒ chọn active + sang assistant; rỗng ⇒ hướng dẫn quét thiệp) · **Hộ chiếu** (cấp, XP — dùng `XpProgressBar` có sẵn, số tem, link sang Hộ chiếu) · **Thông tin tài khoản** (sửa họ tên) · **Đổi mật khẩu** (`PasswordField` ×2; tài khoản OAuth không có mật khẩu ⇒ thay bằng nút "Đặt mật khẩu qua email" gọi forgot-password) · **Đăng xuất** (nút neu).
- Mọi thông báo thành công/lỗi theo mã + i18n.
### 4.4 `ContactScreen` — chỉ đổi giao diện (logic V14 giữ nguyên)
Cột trái thông tin liên hệ thành `GlassCard tint="pink"`; form trong `GlassCard strong`; chọn loại = `SegmentedControl` (mobile cuộn ngang) có icon; kênh liên hệ = `Chip` (radio); ô = `NeuInput/NeuTextarea/NeuSelect` + `Field`; số lượng = 2 nút `neu` tròn 44 px + số giữa.
### 4.5 Trang `/auth/*`
`forgot-password`, `reset-password` (dùng `PasswordField` + checklist), `verify-email` (trạng thái đang xác minh/thành công/thất bại với icon lớn), `callback`, `facebook/callback` (spinner thương hiệu `BrandLoader`) — tất cả bọc `AuthPageShell`; màu cũ `stone-50`, `orange-500` bị thay hết.
Thông báo lỗi theo `AUTH_TOKEN_INVALID` ⇒ `t.auth.errLinkInvalid` + nút "Gửi lại link".

## 5. Test
`AuthScreen.test.tsx` (mock fetch): lỗi `AUTH_INVALID_CREDENTIALS` ⇒ hiện đúng câu EN và VI; `AUTH_EMAIL_NOT_VERIFIED` ⇒ có nút gửi lại; đăng ký ⇒ hiện khối "kiểm tra email"; ô có `label` liên kết (`getByLabelText`).
Backend `AuthFlowTests`: assertion `errorCode` cho sai mật khẩu, chưa xác minh, trùng email, link sai; thứ tự kiểm khoá-sau-mật-khẩu (tài khoản khoá + mật khẩu sai ⇒ `AUTH_INVALID_CREDENTIALS`, không phải LOCKED).

## 6. Kiểm chứng
| Thao tác | Mong đợi |
|---|---|
| backend test + frontend tsc/lint/test/build | PASS |
| `wc -l frontend/src/components/Canvas.tsx` | giảm ≥ 300 so với V00 |
| `grep -rn "translateAuthError\|lh3.googleusercontent\|stone-50\|orange-500" frontend/src/app/auth frontend/src/components/account frontend/src/components/contact` | rỗng |
| 375 px, 768 px, 1280 px (DevTools) cho 3 màn + 5 trang | không cuộn ngang, nút ≥ 44 px, chữ không chạm mép |
| Chế độ EN | không câu tiếng Việt (trừ tên riêng + dòng viết tay); VI ngược lại |
| Luồng V11 kịch bản B, C | vẫn tự mở khoá sau đăng nhập |

## 7. Commit
`feat(web): V20 làm lại Đăng nhập/Hồ sơ/Liên hệ và trang /auth theo phong cách kính mờ, lỗi auth theo mã`
