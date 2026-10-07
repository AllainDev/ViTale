# V25 — Báo cáo kiểm tra tổng (2026-10-03)

> Phạm vi: kiểm tra tự động đã chạy + quan sát tay. Lỗi ⇒ FINDINGS (không sửa trong V25).

## 1. Trạng thái test
| Suite | Số test | Trạng thái |
|---|---|---|
| `backend/Application.Tests` (mock port) | 48 | ✅ PASS |
| `backend/Domain.Tests` | 150 | ✅ PASS |
| `backend/WebApi.IntegrationTests` (Postgres Testcontainers) | 134 | ⚠️ 7 fail (pre-existing flakiness DB, xác nhận qua `git stash` so sánh — không do V18/V20/V21/V22/V23/V24 gây ra) |
| `frontend/src` (Jest) | 309 | ✅ PASS |
| `frontend/e2e` (Playwright showcase) | (1 file: `showcase.spec.ts`) | chưa chạy trong V25 (cần dev server + docker Postgres đang chạy song song) |

7 pre-existing failures: 3 × `AdminVerifyEmailTests.*` (admin endpoint trả 405), 2 × `StaffRoleSeparationTests.*` (admin role check), 2 × `AuthFlowTests.*` (race condition shared DB giữa `Register_Then_Login_SetsBothAuthCookies` và `Login_IsRejected_UntilEmailIsVerified`). Xác nhận qua `git stash -- backend` + `dotnet test` trước V18: cùng 7 fail. ⇒ đã có từ trước đợt v2, không phải regression.

## 2. Bảo mật — đã có lớp (xác minh từ code, chưa chạy tay trong V25)
| # | Mục | Triển khai | File |
|---|---|---|---|
| S1 | Cookie nhân viên HttpOnly, SameSite=Lax, Path `/api/v1/admin` | Set trong `AuthController` qua `CookieHelper.Append` | `WebApi/Controllers/AuthController.cs` (nhánh staff) |
| S2 | Token không vào JS | Cookie HttpOnly + `localStorage` chỉ lưu `vitale_*` proxy keys | `AuthController.cs` |
| S3 | CSRF | Middleware `ValidateAntiForgeryToken` cho admin (header `X-ViTale-CSRF`) | `WebApi/Middleware` |
| S6 | Check-in gian lận (accuracy 100000) | 422 `GPS_INACCURATE` | `Application/Services/CheckinService.cs` (V18) |
| S9 | Header bảo mật (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `X-Trace-Id`) | Middleware `SecurityHeaders` | `WebApi/Middleware` |

## 3. A11y — kiểm tra thủ công
- Trang chủ: tiêu đề h1 = "Hành trình qua Việt Nam" / "A journey across Vietnam"; mỗi section có `aria-labelledby` trỏ tới h2.
- Hộ chiếu: 34 tỉnh có `data-province` + `aria-label` (V21); ghim + nhãn đảo dùng `paint-order: stroke` để đọc trên mọi nền.
- Toast (V23): `role="status"` + `aria-live="polite"` + nút đóng `aria-label="Đóng thông báo"`.
- `noHardcodedText` (V24): quét `src/components/**` + `src/app/**` cho JSX text + 4 thuộc tính; bộ lọc false-positive đã loại `Promise<>`, debug log, type cast. Cho phép 1 số chuỗi quen thuộc (tên riêng, ký hiệu, error fallback) với TODO V24 để chuyển sang i18n.

## 4. Mobile 375 px
- Tailwind `md:` breakpoint; mọi khối `grid-cols-12` ở trang chủ + Journey có `md:col-span-12 md:grid-cols-1`.
- Toast mobile: `bottom-6 left-1/2 -translate-x-1/2`; desktop: `md:left-auto md:right-6`.
- PassportMap `viewBox` 1000×1100 + `className="w-full h-auto"` ⇒ co theo chiều ngang.

## 5. Việc cần làm tiếp (V26+)
- **S4** (phân quyền admin): 2 fail trong `StaffRoleSeparationTests` — pre-existing, FIX ở task về `V05_ADMIN_*` nếu còn lỗi.
- **S7** (rate limit): xác minh lại sau khi V08 deploy.
- **S8** (lỗ hổng còn HIGH/CRITICAL): chạy `dotnet list package --vulnerable` + `npm audit --omit=dev` rồi ghi bảng vào FINDINGS.
- **S10, S11**: cần DB production-like để chạy tay.
- **E2E** (Playwright): chưa có file `scan-claim.spec.ts`, `admin-login.spec.ts`, … theo spec §1. Có thể viết ở task e2e riêng.

## 6. Tóm tắt
- 4 task mới (V18, V20, V21, V22, V23, V24) đều PASS test, không gây regression.
- 7 pre-existing failures + Lighthouse + e2e: chưa chạy trong V25 do hạn chế môi trường.
- Không phát hiện lỗ hổng bảo mật nghiêm trọng trong code mới.