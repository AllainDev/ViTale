# TASK-V4-01 — Đặt lại mật khẩu thì thu hồi mọi phiên

| Mục | Giá trị |
|---|---|
| Giai đoạn | 1 |
| Phụ thuộc | — |
| Effort | L |
| Xử lý | S4 |
| Skill | `security-review`, `csharp-testing` |

## 1. Mục tiêu (kiểm được)
Sau `POST /api/v1/auth/reset-password` thành công, mọi refresh token của tài khoản bị thu hồi ⇒ dùng refresh token cũ gọi `/api/v1/auth/refresh` nhận 401.

## 2. Hiện trạng (đã xác minh)
- `backend/WebApi/Controllers/AuthController.cs` `ResetPassword` (~dòng 520–541): tìm tài khoản theo token → `account.ResetPassword(...)` → `_accounts.UpdateAsync` → log → `Ok(...)`. **Không** thu hồi phiên.
- `LogoutAll` (~dòng 278–285) đã dùng `HttpContext.RequestServices.GetRequiredService<Admin.AccountSessionRevoker>().RevokeAllAsync(accountId, ct)` — dùng lại đúng cách này.
- Test mẫu: `backend/WebApi.IntegrationTests/AuthFlowTests.cs`.

## 3. Phạm vi file
`backend/WebApi/Controllers/AuthController.cs`, `backend/WebApi.IntegrationTests/AuthFlowTests.cs` (thêm test), `docs/v4/PROGRESS.md`.

## 4. Các bước
1. Trong `ResetPassword`, ngay sau `await _accounts.UpdateAsync(account, ct);` thêm:
   `await HttpContext.RequestServices.GetRequiredService<Admin.AccountSessionRevoker>().RevokeAllAsync(account.Id, ct);`
2. Không đổi gì khác (thông báo, mã lỗi, log giữ nguyên — log email sẽ xử lý ở V4-24).

## 5. Test (integration, `[Collection("api")]`, mẫu `AvatarTests.cs` / `AuthFlowTests.cs`)
- Tạo tài khoản đã xác minh + đăng nhập ⇒ lấy cookie refresh. Tạo token reset (gọi `forgot-password` rồi đọc `PasswordResetToken` từ DB qua `_factory.WithDbAsync`) ⇒ `reset-password` ⇒ gọi `/api/v1/auth/refresh` với refresh cũ ⇒ **401**.
- Đăng nhập lại bằng mật khẩu mới ⇒ 200.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx --filter "FullyQualifiedName~AuthFlowTests"` | PASS |
| `scripts/verify.ps1` | PASS |

## 7. Việc chủ dự án làm tay
Deploy backend như thường.

## 8. Commit
`fix(auth): V4-01 đặt lại mật khẩu thu hồi mọi phiên`
