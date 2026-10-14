# PROGRESS — v4

## Mẫu (thêm một mục cho mỗi task, mới nhất ở TRÊN)
```markdown
## TASK-V4-xx — <tên> — ✅ / ⏸️ / ❌
- Ngày:
- Commit: <hash> (nhiều commit thì ghi đủ)
- File đã sửa / tạo / xoá:
- Kiểm chứng: (bảng lệnh | kết quả thật)
- Lệch so với task + lý do:
- FINDINGS mới:
- Việc chủ dự án phải làm tay:
- Effort đề xuất cho task kế tiếp:
```

| Task | Trạng thái | Commit |
|---|---|---|
| V4-00 | ✅ đã commit (chưa push) — chủ dự án đặt secret mục G rồi push + Run workflow | `01fbf61` |
| V4-01 | ✅ | `ae49659` |
| V4-02 | ✅ | `067db65` |
| V4-03 | ✅ | `5797de5` |
| V4-04 | ✅ | xem mục dưới |
| V4-05 … V4-28 | ⬜ chưa làm | — |

## TASK-V4-04 — Mỗi câu hỏi trừ đúng 1 lượt — ✅
- Ngày: 2026-10-15
- Commit: commit `fix(chat): V4-04 …` (hash ghi ở mục task kế tiếp)
- File đã sửa / tạo: `backend/Infrastructure/Services/ChatQuotaService.cs` (`Compute` theo `DailyCount`, `TryReserveAsync(…, limit, …)`, `RecordTokensAsync` chỉnh token thật, chú thích đầu file, **mặc định `CHAT_MEMBER_DAILY_LIMIT` 5 → 3**), `Infrastructure/Repositories/ChatQuotaUsageRepository.cs` (`limitQuestions`, `daily_count <`, bỏ chú thích `ponytail:` cũ), `Application/Interfaces/Repositories/IChatQuotaUsageRepository.cs`, `.env.example`, `docker-compose.yml` (mặc định dev 3), TẠO `WebApi.IntegrationTests/ChatQuotaPerQuestionTests.cs`, sửa `ChatLimitsTests.cs` (`LongAnswers_CostMoreUnits` ⇒ `LongAnswers_StillCostOneUnitEach`), `Repositories/ChatQuotaUsageRepositoryTests.cs` (đối số hạn mức token ⇒ số câu, assertion giữ nguyên)
- Kiểm chứng: test mới khi chưa sửa | 5/5 FAIL (limit 5, used 6) · `dotnet test --filter "ChatQuota|ChatLimits"` | 24/24 PASS (+10 Domain) · `verify.ps1` | PASS
- Lệch so với task (chủ dự án chốt 15/10):
  - **Tài khoản thường 3 câu / 24 giờ** (task ghi 5): đổi mặc định trong code + `.env.example` + `docker-compose.yml`. Test mới dùng mặc định sản phẩm (3 / 30), không ghim env.
  - Sửa 2 file test ngoài phạm vi (đã duyệt): `LongAnswers_CostMoreUnits` khẳng định quy tắc cũ ⇒ viết lại thành `LongAnswers_StillCostOneUnitEach` (ghim 3 câu, câu 4 bị 403); `ChatQuotaUsageRepositoryTests` truyền hạn mức theo số câu.
  - `RecordTokensAsync`: `tokens > 0 && tokens != Reserved` (0 = provider không báo ⇒ giữ mức ước lượng, khớp dòng ngân sách hệ thống).
- FINDINGS mới: V4-004 (modal hết lượt ghi cứng "50 câu" cho chủ búp bê, mặc định là 30)
- Việc chủ dự án phải làm tay: deploy BE. Kiểm biến Cloud Run: `gcloud run services describe vitale-api --region asia-southeast1 --format=yaml | grep -A1 "name: CHAT_"` — có `CHAT_MEMBER_DAILY_LIMIT` thì phải đặt **3** (`gcloud run services update vitale-api --region asia-southeast1 --update-env-vars CHAT_MEMBER_DAILY_LIMIT=3`), không có thì mặc định đã là 3. Thử tay: tài khoản thường hỏi 1 câu dài ⇒ đồng hồ "1 / 3".
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-03 — Thông báo lỗi đăng nhập/đăng ký EN/VI + gửi lại email xác minh — ✅
- Ngày: 2026-10-15
- Commit: `5797de5`
- File đã sửa / tạo: TẠO `frontend/src/lib/authErrors.ts` (+ `__tests__/authErrors.test.ts`), TẠO `frontend/src/components/auth/PasswordChecklist.tsx`, TẠO `frontend/src/components/__tests__/AuthScreen.test.tsx`; sửa `AuthScreen.tsx`, `ProfileScreen.tsx`, `app/auth/{callback,forgot-password,reset-password,verify-email}/page.tsx`, `callback/__tests__/page.test.tsx`, `lib/__tests__/passwordPolicy.test.ts`, `lib/locales/{en,vi}.ts` (khối `authErrors`, `auth.maxChars`, chuỗi OAuth theo bảng V4-03, bỏ `authMsg.backToLogin` trùng ⇒ dùng `auth.backToLogin`); BE `AuthController.Register` (2 mã `AUTH_EMAIL_INVALID` / `AUTH_EMAIL_DOMAIN_INVALID`), `AuthFlowTests.cs` (test email tạm thời)
- Kiểm chứng: test BE mới khi chưa sửa | FAIL (`VALIDATION_ERROR`) → PASS (AuthFlowTests 7/7) · Jest AuthScreen khi chưa sửa | 3/3 FAIL → PASS · `npm test -- authErrors passwordPolicy AuthScreen` | 37/37 PASS · tsc | 0 · eslint | 0 lỗi (6 cảnh báo có từ trước) · `verify.ps1` | PASS (487 jest)
- Lệch so với task (chủ dự án duyệt 15/10):
  - `lib/passwordPolicy.ts` **đã có** từ TASK-21 (`checkPassword` trả object, có test, `reset-password` đã hiện checklist + chặn gửi) ⇒ giữ nguyên API và khoá `t.auth.minChars/upperCase/…`, chỉ thêm `t.auth.maxChars`; thêm ca của task vào test cũ. Tách checklist thành `PasswordChecklist.tsx` (file ngoài phạm vi) dùng chung cho đăng ký / đặt lại / đổi mật khẩu.
  - Đổi mật khẩu: `AUTH_INVALID_CREDENTIALS` hiện "Mật khẩu hiện tại không đúng." (khoá `authErrors.CURRENT_PASSWORD_WRONG`) thay vì "Email hoặc mật khẩu không đúng".
  - `reset-password`: 400 `VALIDATION_ERROR` hiện câu theo trường thay vì màn "link hết hạn" (400 khác vẫn như cũ).
  - Mã OAuth chữ thường lạ ⇒ câu chung của Google/Facebook; mã chữ hoa lạ / 5xx ⇒ câu chung mục 1.4.
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: deploy BE + FE; thử tay `/en/login` và `/vi/login`: sai mật khẩu, chưa xác minh (bấm gửi lại), email đã có, mật khẩu yếu khi đăng ký, tắt mạng.
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-02 — Sửa luồng OAuth — ✅
- Ngày: 2026-10-15
- Commit: `067db65`
- File đã sửa / tạo: `Domain/Entities/PassportAccount.cs` (`ClaimByOAuth`), TẠO `Application/Interfaces/Services/IOAuthSignInService.cs` (+ record `OAuthIdentity`), TẠO `Infrastructure/Services/OAuthSignInService.cs`, `WebApi/Controllers/AuthController.cs` (`Login(provider)` chỉ nhận Google/Facebook, `Callback` gọi service + `SignOutAsync` scheme Cookies, `ClearAuthCookies` xoá `.AspNetCore.Cookies`, `MigrateAnonymousDataAsync` chuyển nguyên văn sang service), `WebApi/Program.cs` (DI + map `email_verified`), TẠO `WebApi.IntegrationTests/OAuthSignInTests.cs`, `frontend/src/app/auth/callback/page.tsx` + TẠO `__tests__/page.test.tsx`, `frontend/src/lib/locales/{en,vi}.ts` (`authMsg.oauthErrors.*`, `authMsg.backToLogin`)
- Kiểm chứng: test mới khi chưa cài đặt | 7/7 FAIL (500 / NotImplemented), Jest 2/2 FAIL · `dotnet test --filter "OAuthSignIn|AuthFlowTests"` | 13/13 PASS · `npx jest src/app/auth/callback` | 2/2 PASS · eslint | sạch · `verify.ps1` | PASS (459 jest, 0 tsc, 0 backend fail)
- Lệch so với task (chủ dự án duyệt 15/10):
  - Chọn traveler dùng **1 quy tắc chung** cho mọi nhánh (như đăng nhập email): tài khoản đã có traveler ⇒ dùng nó (traveler hiện tại ẩn danh thì chuyển dữ liệu sang); chưa có ⇒ gắn traveler hiện tại nếu ẩn danh, không thì tạo mới. Sửa thêm 2 lỗi plan không nhắc: (a) máy đang là A đăng nhập OAuth tài khoản B **đã có** ⇒ trước đây phiên vẫn là traveler của A; (c) tài khoản email đã xác minh có traveler riêng ⇒ trước đây bị gắn thêm traveler thứ 2. Thêm 2 test: `SignedInAsA_ThenOAuthExistingAccountB_GetsTravelerOfB`, `VerifiedEmailAccount_WithoutProvider_KeepsPassword_AndReusesItsTraveler`.
  - Thu hồi phiên trong service làm bằng `IRefreshTokenRepository.RevokeAllForTravelerAsync` (cùng cách `AccountSessionRevoker`) vì `Infrastructure` không tham chiếu được lớp đó ở `WebApi`.
  - Test 6 kiểm `Location` kết thúc bằng `/auth/callback?error=auth_failed`, status 302.
- FINDINGS mới: V4-003 (`/auth/link-account` không tồn tại, trang `auth/facebook/callback` là code chết)
- Việc chủ dự án phải làm tay: deploy BE + FE; trên production thử đăng nhập Google, Facebook; đăng xuất rồi mở `https://api.vitale.com.vn/api/v1/auth/callback` ⇒ phải ra `error=auth_failed`.
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-01 — Đặt lại mật khẩu thu hồi mọi phiên — ✅
- Ngày: 2026-10-15
- Commit: `ae49659`
- File đã sửa: `backend/WebApi/Controllers/AuthController.cs` (1 dòng `RevokeAllAsync` sau `UpdateAsync`), `backend/WebApi.IntegrationTests/AuthFlowTests.cs` (test `ResetPassword_RevokesAllSessions`)
- Kiểm chứng: test mới khi chưa sửa | FAIL (refresh cũ 200) · `dotnet test --filter AuthFlowTests` | 6/6 PASS · `verify.ps1` | PASS (591+1 backend, 457 jest, 0 tsc)
- Lệch so với task: test sinh token đặt lại bằng `GeneratePasswordResetToken()` trong DB thay vì gọi `forgot-password` — endpoint đó giới hạn 5 lần/10 phút/IP, dùng chung bộ đếm với `LoadHardeningTests` ⇒ 429 khi chạy cả bộ.
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: deploy backend như thường.
- Effort đề xuất cho task kế tiếp: M

## TASK-V4-00 — Workflow sức khoẻ gọi thẳng API, 12 giờ/lần — ✅ (chờ push)
- Ngày: 2026-10-15
- Commit: `01fbf61`
- File đã sửa: `.github/workflows/health-snapshot.yml` (đã sửa sẵn từ trước, chỉ kiểm)
- Kiểm chứng: `git diff` đúng 3 chỗ (chú thích, cron `17 */12 * * *`, URL `api.vitale.com.vn`) | khớp · `grep -nP '[^\x00-\x7F]'` | rỗng
- Lệch so với task: không
- FINDINGS mới: không
- Việc chủ dự án phải làm tay: mục G `00-KIEM-KE-VA-KE-HOACH.md` (đặt `HEALTH_SNAPSHOT_SECRET` ở Cloud Run + GitHub, kèm `--max-instances=1`) → push → Actions → health-snapshot → Run workflow
- Effort đề xuất cho task kế tiếp: L
