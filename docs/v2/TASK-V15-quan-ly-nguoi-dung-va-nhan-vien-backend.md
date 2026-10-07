# TASK-V15 — Backend: quản lý người dùng đầy đủ + quản lý nhân viên (role Admin)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 |
| Phụ thuộc | V05 (và V10 cho dữ liệu búp bê, V13 cho phiếu) |
| Effort | H |
| Xử lý | D1, N-01, N-17, F-015 |

## 1. Mục tiêu (kiểm được)
1. Toàn bộ endpoint `api/v1/admin/users` và `api/v1/admin/staff` đúng 01-CONTRACTS C.2, chỉ role Admin.
2. Khoá/xoá/thu hồi phiên người dùng có hiệu lực ngay với refresh token (N-17). Đặt lại mật khẩu qua email cũng thu hồi phiên (F-015).
3. Không endpoint nào trả `passwordHash`, token xác thực/đặt lại.
4. Nhân viên: tạo (mật khẩu tạm hiện 1 lần), sửa, đổi role, tắt, đặt lại mật khẩu, đặt lại 2FA, mở khoá, xem/thu hồi phiên. Không tự hạ quyền/tắt chính mình; không để hệ thống mất Admin cuối cùng.
5. Mọi thao tác ghi `staff_audit_logs`.

## 2. Phạm vi file
SỬA
- `backend/Domain/Entities/PassportAccount.cs` (thêm cột B.12 + hành vi)
- `backend/Infrastructure/Persistence/ApplicationDbContext.cs`
- `backend/WebApi/Controllers/Admin/UsersController.cs` (GHI ĐÈ — thay 4 action tạm của V05)
- `backend/WebApi/Controllers/AuthController.cs` — CHỈ: (a) `ResetPassword`: sau khi lưu ⇒ thu hồi phiên mọi traveler liên kết + `MarkEmailVerified()` nếu chưa (chứng minh sở hữu email qua link); (b) `Login`: tài khoản `DeletedAt != null` trả ĐÚNG thông báo như sai mật khẩu
TẠO
- `backend/Application/DTOs/Admin/UserAdminDtos.cs`, `StaffAdminDtos.cs`
- `backend/WebApi/Controllers/Admin/StaffController.cs`
- `backend/WebApi/Controllers/Admin/AccountSessionRevoker.cs` (helper nội bộ: thu hồi refresh token của mọi traveler có `LinkedAccountId == accountId`)
- `backend/Domain.Tests/Entities/PassportAccountAdminTests.cs`, `backend/WebApi.IntegrationTests/UserAdminTests.cs`, `StaffAdminTests.cs`
- Migration `PassportAccountAdminFields`

## 3. Domain — `PassportAccount` thêm
```csharp
public string? LockReason { get; private set; }
public DateTime? LockedAt { get; private set; }
public DateTime? DeletedAt { get; private set; }
public DateTime? AnonymizedAt { get; private set; }

public static PassportAccount CreateByAdmin(string email, string fullName)
// giống CreateWithEmailPassword nhưng PasswordHash = null, IsEmailVerified = false, KHÔNG sinh verification token; gọi GeneratePasswordResetToken() với hạn 72 giờ (thư mời đặt mật khẩu)

public void LockWithReason(string reason, DateTime nowUtc)   // reason 1–300 bắt buộc; IsLocked = true
public void UnlockAccount()                                  // DeletedAt != null ⇒ InvalidOperationException; IsLocked=false, LockReason=null, LockedAt=null
public void SoftDelete(DateTime nowUtc)                      // DeletedAt = now; IsLocked = true; LockReason ??= "deleted"
public void Restore()                                        // AnonymizedAt != null ⇒ ném; DeletedAt=null; IsLocked=false; LockReason=null
public void Anonymize(DateTime nowUtc)                       // yêu cầu DeletedAt != null; Email = $"deleted-{Id:N}@anonymized.invalid"; FullName=null; PasswordHash=null;
                                                             // OAuthProvider=null; OAuthUserId=null; mọi token = null; AnonymizedAt = now
public void ChangeEmailByAdmin(string newEmail)              // lowercase; IsEmailVerified=false; GenerateEmailVerificationToken()
```
`GeneratePasswordResetToken(TimeSpan? lifetime = null)` — thêm tham số tuỳ chọn (mặc định 2 h như cũ).
Giữ `Lock()`/`Unlock()` cũ (code khác có thể dùng) nhưng controller admin dùng hàm mới.

## 4. `UsersController` (`api/v1/admin/users`, policy Admin)
Inject `ApplicationDbContext db`, `IEmailService`, `IStaffAudit`, `IRefreshTokenRepository`, `IAuthenticationService` (nếu cần hash), `ILogger`.
- **Truy vấn danh sách** — một `IQueryable` dựng từ `db.PassportAccounts`:
  - `search`: email/fullName chứa (ILike: `EF.Functions.ILike(a.Email, $"%{s}%")`).
  - `status`: `active` = !IsLocked && DeletedAt==null; `locked` = IsLocked && DeletedAt==null; `deleted` = DeletedAt!=null; `unverified` = !IsEmailVerified && DeletedAt==null.
  - `provider`: `email` = OAuthProvider==null; `google`/`facebook` = enum tương ứng.
  - `hasDoll`: tồn tại doll_token `RevokedAt == null` có `UserId` ∈ travelers `LinkedAccountId == a.Id`.
  - `from`/`to` theo `CreatedAt` (to là ngày ⇒ < to+1 ngày).
  - `sort` ∈ createdAt|lastLoginAt|email, `dir` asc|desc (khác ⇒ mặc định createdAt desc). `pageSize` ≤ 100.
  - `dollCount` tính bằng subquery `Count`.
- **GET {id}** ⇒ `UserDetail` (contract): traveler = `db.Travelers.FirstOrDefault(t => t.LinkedAccountId == id)`; xp/level/stamp/checkin từ `UserGamificationProfiles` theo `traveler.Id`;
  `activeSessionCount` = refresh_tokens của traveler chưa revoke & chưa hết hạn; `dolls` = token claimed chưa revoke join product;
  `requests` = `CustomerRequests` có `TravelerId == traveler.Id || Email == account.Email` (mới nhất 20).
- **POST** `{ email, fullName, sendInvite }`: email trùng (kể cả đã xoá) ⇒ `USER_EMAIL_TAKEN`; `CreateByAdmin`; lưu; `sendInvite` ⇒ `SendPasswordResetAsync` (link đặt mật khẩu); audit `user.created`.
- **PATCH {id}** `{ fullName?, email? }`: đã xoá ⇒ `USER_DELETED`; email mới trùng ⇒ `USER_EMAIL_TAKEN`; đổi email ⇒ `ChangeEmailByAdmin` + gửi mail xác minh + thu hồi phiên. Audit `user.updated` (summary liệt kê trường đổi, KHÔNG ghi giá trị cũ/mới của email).
- **lock** `{ reason }` ⇒ `LockWithReason` + `AccountSessionRevoker` ⇒ audit `user.locked` (summary = reason). **unlock** ⇒ audit `user.unlocked`.
- **verify-email**: đã xác thực ⇒ `USER_ALREADY_VERIFIED`; audit. **resend-verification**: đã xác thực ⇒ `USER_ALREADY_VERIFIED`; tạo token mới + gửi. **send-password-reset**: tài khoản OAuth thuần (PasswordHash null & OAuthProvider != null) vẫn cho (để đặt mật khẩu). Audit `user.reset_sent`.
- **revoke-sessions** ⇒ trả `{ revoked: n }`; audit.
- **DELETE {id}** ⇒ `SoftDelete` + thu hồi phiên; audit `user.deleted`. **restore** ⇒ audit. **anonymize** `{ confirm }` phải đúng `"XOA VINH VIEN"` (không thì `VALIDATION_ERROR`); chưa xoá mềm ⇒ `CONFLICT`; audit `user.anonymized`.
- **DELETE {id}/dolls/{tokenId}** body `{ reason }`: token phải thuộc traveler của user ⇒ `token.Revoke(reason, now)`; nếu `traveler.ActiveDollId` là búp bê đó và user không còn token khác của búp bê ⇒ `SetActiveDoll(null)`; audit `user.doll_detached`.
- **GET export.csv** cùng bộ lọc (không phân trang, tối đa 50.000 dòng): `email,fullName,provider,isEmailVerified,isLocked,isDeleted,dollCount,createdAt,lastLoginAt`, UTF-8 BOM. Audit summary "export".
- Mọi 404 dùng `NOT_FOUND`.
`AccountSessionRevoker.RevokeAsync(accountId)`: lấy mọi `travelers.Id` có `LinkedAccountId == accountId` ⇒ `RevokeAllForTravelerAsync` từng cái ⇒ trả tổng số (đếm trước khi revoke bằng truy vấn refresh token còn hiệu lực).

## 5. `StaffController` (`api/v1/admin/staff`, policy Admin)
- GET ⇒ `StaffListItem[]` (`isLockedOut` = `IsLockedOut(now)`), sắp role rồi username.
- POST `{ username, displayName, email?, role }`: username regex `^[a-z0-9._-]{3,32}$` (sau lowercase) ⇒ không khớp `VALIDATION_ERROR`; trùng username/email ⇒ `STAFF_USERNAME_TAKEN`;
  `temp = StaffTokens.NewTemporaryPassword()`; `AdminUser.Create(..., PasswordHasher.Hash(temp), mustChangePassword: true)`; trả 201 `{ staff, temporaryPassword = temp }`; audit `staff.created` (KHÔNG ghi mật khẩu).
- PATCH `{ displayName?, email?, role?, isActive? }`: `id == CurrentStaffId` và (đổi role hoặc `isActive == false`) ⇒ `CANNOT_MODIFY_SELF`;
  làm Admin active cuối cùng mất quyền (đổi sang Manager hoặc tắt) ⇒ `LAST_ADMIN`; tắt ⇒ thu hồi mọi phiên của người đó; audit `staff.updated`.
- reset-password ⇒ `SetTemporaryPassword` + thu hồi phiên ⇒ `{ temporaryPassword }`; audit `staff.password_reset`. Không tự làm cho chính mình (dùng trang tài khoản) ⇒ `CANNOT_MODIFY_SELF`.
- reset-2fa ⇒ `ResetTotp`, xoá recovery codes, thu hồi phiên; audit `staff.2fa_reset`. Chính mình ⇒ `CANNOT_MODIFY_SELF`.
- unlock ⇒ `ClearLockout`; audit `staff.updated` summary "unlock".
- GET `{id}/sessions` (phiên còn hiệu lực), POST `{id}/revoke-sessions` (dùng `IStaffAuthService.RevokeAllSessionsAsync`; nếu là chính mình thì trừ phiên hiện tại).

## 6. Test
Domain `PassportAccountAdminTests`: lock thiếu lý do ném; unlock tài khoản đã xoá ném; anonymize khi chưa xoá ném; anonymize xoá email/hash/token; `CreateByAdmin` có reset token hạn ~72 h.
Integration `UserAdminTests` (StaffTestAuth Admin; user tạo qua đăng ký thật như các test cũ):
1. `List_FilterLocked_SortEmail` 2. `Detail_HasNoSecrets` (body không chứa `passwordHash`, `Token`) 3. `Lock_RevokesRefreshTokens` — user đăng nhập (có cookie refresh) ⇒ admin lock ⇒ user gọi `/auth/refresh` ⇒ 401
4. `SoftDelete_ThenLogin_SameErrorAsWrongPassword` 5. `Anonymize_RequiresConfirmText` 6. `CreateByAdmin_SendsInvite` (fake email ghi nhận) 7. `ResetPasswordViaEmail_RevokesSessions` (F-015)
8. `DetachDoll_RevokesToken_ClearsActive` 9. `ExportCsv_RespectsFilter` 10. `Manager_Forbidden` (một endpoint bất kỳ ⇒ 403).
`StaffAdminTests`: tạo nhân viên ⇒ temp password đăng nhập được bước 1 (qua service để khỏi tốn rate limit) & `mustChangePassword`; `CannotDemoteSelf`; `LastAdmin` (DB chỉ còn 1 Admin active ⇒ đổi sang Manager ⇒ 409); `Reset2fa_RevokesSessions`; trùng username ⇒ 409.

## 7. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `cd backend && dotnet build backend.slnx && dotnet test backend.slnx` | PASS / ≤ mốc |
| `grep -rn "passwordHash\|PasswordResetToken" backend/WebApi/Controllers/Admin/UsersController.cs` | chỉ xuất hiện trong logic, KHÔNG trong object trả về |

## 8. Commit
`feat(users): V15 quản lý người dùng đầy đủ (lọc, khoá có lý do, xoá mềm/khôi phục/ẩn danh, phiên, búp bê) và quản lý nhân viên`
