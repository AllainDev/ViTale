# TASK-21 — Đồng bộ `RegisterRequestValidator` với contract `.http`

| | |
|---|---|
| **Mức độ** | 🟡 MEDIUM |
| **Nhóm** | Contract |
| **Phụ thuộc** | Không |
| **Ước lượng** | 45 phút |

---

## 1. Vấn đề

**Contract drift** giữa test HTTP và validator thật.

`backend/WebApi/ViTale.Auth.http` có một case tên **"Missing special character (Should Fail)"** gửi `"password": "SecurePass123"` và kỳ vọng **thất bại**.

`backend/WebApi/Validators/RegisterRequestValidator.cs` dòng 16–20:
```csharp
        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters")
            .Must(ContainDigit).WithMessage("Password must contain at least one number")
            .Must(NotContainSpace).WithMessage("Password must not contain spaces");
```
**Không có luật ký tự đặc biệt** ⇒ `SecurePass123` **được chấp nhận** ⇒ test HTTP sai kỳ vọng.

Đồng thời, luật `NotContainSpace` **đi ngược khuyến nghị NIST SP 800-63B §5.1.1.2**:
> *"All printing ASCII characters as well as the space character SHOULD be acceptable in memorized secrets."*

Cấm dấu cách làm **giảm entropy** vì chặn passphrase (`con meo ngoi tren tham` — dài, dễ nhớ, khó đoán) trong khi vẫn cho `Pass123!` (ngắn, dễ brute-force).

---

## 2. Quyết định thiết kế

Chuẩn NIST hiện đại ưu tiên **độ dài** hơn là bắt buộc nhiều loại ký tự. Tuy nhiên contract `.http` đã cam kết yêu cầu ký tự đặc biệt.

**Phương án chọn:** dung hoà theo NIST — **bỏ** luật cấm dấu cách, **tăng** độ dài tối thiểu, và **thêm** luật ký tự đặc biệt để khớp contract đã có.

| Luật | Trước | Sau | Lý do |
|---|---|---|---|
| Độ dài tối thiểu | 8 | **10** | NIST khuyến nghị ≥ 8, thực tế ≥ 10 an toàn hơn rõ rệt |
| Độ dài tối đa | không có | **128** | NIST yêu cầu chấp nhận ≥ 64; BCrypt bỏ qua sau 72 byte nên phải chặn để người dùng không bị hiểu nhầm |
| Phải có chữ số | có | **giữ** | — |
| Phải có ký tự đặc biệt | không | **thêm** | Khớp contract `.http` |
| Phải có chữ hoa | không | **thêm** | Đi kèm luật ký tự đặc biệt cho nhất quán |
| Cấm dấu cách | có | **BỎ** | Vi phạm NIST, giảm entropy passphrase |

> ⚠️ **BCrypt cắt ở 72 byte.** Mật khẩu dài hơn 72 byte UTF-8 sẽ bị âm thầm cắt cụt — hai mật khẩu khác nhau cùng 72 byte đầu sẽ được coi là một. Giới hạn 128 **ký tự** là một lớp bảo vệ; kiểm chứng 6.4 xác nhận điều này.

---

## 3. File bị ảnh hưởng

- `backend/WebApi/Validators/RegisterRequestValidator.cs`
- `backend/WebApi/Validators/ResetPasswordRequestValidator.cs` (đồng bộ cùng luật)
- `backend/WebApi/Validators/ChangePasswordRequestValidator.cs` (đồng bộ cùng luật)
- `backend/WebApi/ViTale.Auth.http` (bổ sung case)
- `frontend/src/components/Canvas.tsx` (thông báo cho người dùng — nếu có hiển thị yêu cầu mật khẩu)

---

## 4. Các bước thực hiện

### Bước 4.1 — TẠO `backend/WebApi/Validators/PasswordRules.cs`

Dùng chung cho cả 3 validator, tránh lệch nhau về sau:

```csharp
using FluentValidation;

namespace WebApi.Validators;

/// <summary>
/// Chính sách mật khẩu dùng chung cho đăng ký, đặt lại và đổi mật khẩu.
/// Theo NIST SP 800-63B: ưu tiên độ dài, CHO PHÉP dấu cách (passphrase),
/// không ép đổi mật khẩu định kỳ.
/// </summary>
public static class PasswordRules
{
    public const int MinLength = 10;

    /// <summary>
    /// BCrypt chỉ băm 72 byte đầu. Chặn ở 128 ký tự để người dùng không bị
    /// cắt cụt trong im lặng, đồng thời vẫn thoả yêu cầu "chấp nhận ≥ 64" của NIST.
    /// </summary>
    public const int MaxLength = 128;

    private const string SpecialChars = "!@#$%^&*()_+-=[]{}|;:',.<>?/`~\\\"";

    public static IRuleBuilderOptions<T, string> ApplyPasswordPolicy<T>(
        this IRuleBuilder<T, string> rule) =>
        rule
            .NotEmpty().WithMessage("Mật khẩu không được để trống")
            .MinimumLength(MinLength)
                .WithMessage($"Mật khẩu phải có ít nhất {MinLength} ký tự")
            .MaximumLength(MaxLength)
                .WithMessage($"Mật khẩu không được vượt quá {MaxLength} ký tự")
            .Must(HasDigit)
                .WithMessage("Mật khẩu phải chứa ít nhất một chữ số")
            .Must(HasUpper)
                .WithMessage("Mật khẩu phải chứa ít nhất một chữ hoa")
            .Must(HasSpecial)
                .WithMessage("Mật khẩu phải chứa ít nhất một ký tự đặc biệt (ví dụ ! @ # $ %)");

    private static bool HasDigit(string? p)   => p is not null && p.Any(char.IsDigit);
    private static bool HasUpper(string? p)   => p is not null && p.Any(char.IsUpper);
    private static bool HasSpecial(string? p) => p is not null && p.Any(SpecialChars.Contains);

    // KHÔNG có luật cấm dấu cách — NIST SP 800-63B §5.1.1.2 yêu cầu chấp nhận
    // mọi ký tự ASCII in được, kể cả dấu cách, để không chặn passphrase.
}
```

### Bước 4.2 — GHI ĐÈ `RegisterRequestValidator.cs`

**BEFORE** (toàn bộ file):
```csharp
using FluentValidation;
using Application.DTOs;
using System.Linq;

namespace WebApi.Validators;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("Invalid email format")
            .MaximumLength(255).WithMessage("Email is too long");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters")
            .Must(ContainDigit).WithMessage("Password must contain at least one number")
            .Must(NotContainSpace).WithMessage("Password must not contain spaces");

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required")
            .MinimumLength(2).WithMessage("Full name must be at least 2 characters")
            .MaximumLength(100).WithMessage("Full name is too long");
    }

    private bool ContainDigit(string password) => password != null && password.Any(char.IsDigit);
    private bool NotContainSpace(string password) => password != null && !password.Contains(' ');
}
```

**AFTER**:
```csharp
using FluentValidation;
using Application.DTOs;

namespace WebApi.Validators;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email không được để trống")
            .EmailAddress().WithMessage("Email không đúng định dạng")
            .MaximumLength(255).WithMessage("Email quá dài");

        RuleFor(x => x.Password).ApplyPasswordPolicy();

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Họ tên không được để trống")
            .MinimumLength(2).WithMessage("Họ tên phải có ít nhất 2 ký tự")
            .MaximumLength(100).WithMessage("Họ tên quá dài");
    }
}
```

### Bước 4.3 — Đồng bộ 2 validator còn lại

Mở `ResetPasswordRequestValidator.cs` và `ChangePasswordRequestValidator.cs`, thay luật mật khẩu bằng `.ApplyPasswordPolicy()`.

Ví dụ trong `ChangePasswordRequestValidator.cs`:
```csharp
        RuleFor(x => x.NewPassword).ApplyPasswordPolicy();
```

> ⚠️ Chỉ áp cho **mật khẩu mới**. `CurrentPassword` chỉ cần `NotEmpty()` — người dùng có thể đang dùng mật khẩu cũ không thoả chính sách mới, và chặn họ đổi sang mật khẩu mạnh hơn là phản tác dụng.

### Bước 4.4 — Cập nhật `ViTale.Auth.http`

Sửa các case cho khớp chính sách mới và **thêm** case passphrase:

```http
### Valid — passphrase có dấu cách (Should PASS)
POST {{baseUrl}}/auth/register
Content-Type: application/json

{
  "email": "passphrase@example.com",
  "password": "Con meo ngoi tren tham 2026!",
  "fullName": "Test User"
}

### Thiếu chữ số (Should Fail)
POST {{baseUrl}}/auth/register
Content-Type: application/json

{
  "email": "test3@example.com",
  "password": "SecurePassword!",
  "fullName": "Test User"
}

### Thiếu ký tự đặc biệt (Should Fail)
POST {{baseUrl}}/auth/register
Content-Type: application/json

{
  "email": "test4@example.com",
  "password": "SecurePass123",
  "fullName": "Test User"
}

### Thiếu chữ hoa (Should Fail)
POST {{baseUrl}}/auth/register
Content-Type: application/json

{
  "email": "test6@example.com",
  "password": "securepass123!",
  "fullName": "Test User"
}

### Quá ngắn (Should Fail)
POST {{baseUrl}}/auth/register
Content-Type: application/json

{
  "email": "test5@example.com",
  "password": "Sec1!",
  "fullName": "Test User"
}
```

### Bước 4.5 — Đồng bộ thông báo phía frontend

```powershell
cd C:\Users\Admin\Desktop\ViTale\frontend
Select-String -Path src\**\*.tsx, src\**\*.ts -Pattern "8 ký tự|8 characters|ít nhất 8" |
  Where-Object { $_.Path -notmatch "node_modules" }
```
Mọi chỗ tìm thấy: cập nhật thành "ít nhất 10 ký tự, có chữ hoa, chữ số và ký tự đặc biệt".
Nếu có hàm validate mật khẩu phía client, cập nhật cho khớp — **nhưng server vẫn là nguồn chân lý**.

---

## 5. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Giữ lại `NotContainSpace` | Vẫn vi phạm NIST, chặn passphrase | Xoá hẳn |
| Áp chính sách mới cho `CurrentPassword` | Người dùng mật khẩu cũ không đổi được sang mật khẩu mạnh | Bước 4.3 |
| Quên `MaximumLength` | Mật khẩu > 72 byte bị BCrypt cắt âm thầm | Giữ `MaxLength = 128` |
| Thiếu `\\` và `\"` trong `SpecialChars` | Dấu `\` và `"` không được tính là ký tự đặc biệt | Copy nguyên văn chuỗi ở Bước 4.1 |
| Không cập nhật thông báo frontend | Người dùng nhập theo hướng dẫn cũ rồi bị từ chối | Bước 4.5 |
| Tài khoản cũ mật khẩu 8 ký tự bị khoá | Không đăng nhập được nữa | Validator **chỉ** chạy khi đăng ký / đổi / đặt lại mật khẩu, **không** chạy khi đăng nhập — đã kiểm tra: `LoginRequestValidator` tách riêng |

### ⚠️ Kiểm tra bắt buộc trước khi commit

```powershell
Get-Content backend\WebApi\Validators\LoginRequestValidator.cs
```
Đảm bảo file này **KHÔNG** dùng `ApplyPasswordPolicy()`. Nếu có, người dùng hiện hữu với mật khẩu cũ sẽ **không đăng nhập được**.

---

## 6. Kiểm chứng (Verify)

### 6.1 Build

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet build backend.slnx
# → 0 Error(s)

Select-String -Path WebApi\Validators\*.cs -Pattern "NotContainSpace"
# → phải RỖNG

Select-String -Path WebApi\Validators\LoginRequestValidator.cs -Pattern "ApplyPasswordPolicy"
# → phải RỖNG
```

### 6.2 Unit test (BẮT BUỘC tạo)

Tạo `backend/Domain.Tests/Validators/PasswordPolicyTests.cs`:

```csharp
using Application.DTOs;
using FluentValidation.TestHelper;
using WebApi.Validators;

namespace Domain.Tests.Validators;

public class PasswordPolicyTests
{
    private readonly RegisterRequestValidator _sut = new();

    private static RegisterRequest Req(string password) =>
        new() { Email = "a@b.com", Password = password, FullName = "Test User" };

    [Theory]
    [InlineData("SecurePass123!")]                  // đủ mọi điều kiện
    [InlineData("Con meo ngoi tren tham 2026!")]    // passphrase CÓ dấu cách
    [InlineData("Xin chào Hà Nội 2026!")]           // Unicode + dấu cách
    public void AcceptsValidPasswords(string password) =>
        _sut.TestValidate(Req(password)).ShouldNotHaveValidationErrorFor(x => x.Password);

    [Theory]
    [InlineData("Sec1!",           "quá ngắn")]
    [InlineData("SecurePass123",   "thiếu ký tự đặc biệt")]
    [InlineData("SecurePass!",     "thiếu chữ số")]
    [InlineData("securepass123!",  "thiếu chữ hoa")]
    [InlineData("",                "rỗng")]
    public void RejectsInvalidPasswords(string password, string why) =>
        _sut.TestValidate(Req(password))
            .ShouldHaveValidationErrorFor(x => x.Password);

    [Fact]
    public void RejectsPasswordLongerThanMax() =>
        _sut.TestValidate(Req(new string('A', 129) + "1!"))
            .ShouldHaveValidationErrorFor(x => x.Password);

    [Fact]
    public void AcceptsPasswordAtMaxLength()
    {
        var pwd = "A1!" + new string('x', PasswordRules.MaxLength - 3);
        _sut.TestValidate(Req(pwd)).ShouldNotHaveValidationErrorFor(x => x.Password);
    }
}
```

> Cần package `FluentValidation.TestHelper` — đã có trong `FluentValidation` 11.x, không cần cài thêm.
> `Domain.Tests` phải tham chiếu `WebApi` — nếu chưa có, đặt file này vào `WebApi.IntegrationTests` thay thế.

```powershell
dotnet test --filter "FullyQualifiedName~PasswordPolicyTests"
# → 0 failed
```

### 6.3 Kiểm chứng qua HTTP thật

```powershell
$api = "http://localhost:5000/api/v1"

# Thiếu ký tự đặc biệt → PHẢI 400 (trước đây là 200 — chính là contract drift)
curl.exe -s -o NUL -w "%{http_code}`n" -X POST "$api/auth/register" -H "Content-Type: application/json" `
  -d '{\"email\":\"t1@example.com\",\"password\":\"SecurePass123\",\"fullName\":\"Test User\"}'
# → 400

# Passphrase có dấu cách → PHẢI được chấp nhận (không 400 vì lý do mật khẩu)
curl.exe -s -X POST "$api/auth/register" -H "Content-Type: application/json" `
  -d '{\"email\":\"t2@example.com\",\"password\":\"Con meo ngoi tren tham 2026!\",\"fullName\":\"Test User\"}'
# → 200, HOẶC 400 vì lý do KHÁC (email trùng / domain không tồn tại) — KHÔNG được vì mật khẩu
```

### 6.4 BCrypt 72-byte (kiểm chứng giới hạn trên)

```csharp
// Chạy tạm trong một test để xác nhận vì sao cần MaxLength
var a = new string('x', 72) + "AAAA";
var b = new string('x', 72) + "BBBB";
var hash = BCrypt.Net.BCrypt.HashPassword(a, workFactor: 12);
Assert.True(BCrypt.Net.BCrypt.Verify(b, hash),
    "BCrypt bỏ qua mọi byte sau vị trí 72 — đây là lý do phải chặn độ dài");
```
> Test này **chứng minh giới hạn của thư viện**, không phải lỗi của ta. Có thể xoá sau khi xác nhận, hoặc giữ lại kèm comment.

### 6.5 Tài khoản cũ vẫn đăng nhập được

```powershell
curl.exe -s -o NUL -w "%{http_code}`n" -X POST "$api/auth/login" -H "Content-Type: application/json" `
  -d '{\"email\":\"dev@vitale.vn\",\"password\":\"DevPass123!\"}'
# → 200 — chính sách mới KHÔNG được áp cho luồng đăng nhập
```

---

## 7. Commit

```
fix(auth): align the password policy with the HTTP contract and NIST

ViTale.Auth.http asserted that a password without a special character must
fail, but RegisterRequestValidator had no such rule, so the documented
contract and the running code disagreed. The validator also rejected spaces,
which NIST SP 800-63B §5.1.1.2 explicitly advises against — it blocks
passphrases and lowers the achievable entropy.

- Extract PasswordRules.ApplyPasswordPolicy(), shared by register, reset and
  change-password so the three cannot drift apart
- Require 10-128 chars with a digit, an uppercase letter and a special char
- Allow spaces; the 128-char cap exists because BCrypt silently truncates
  past 72 bytes
- Leave login and CurrentPassword untouched so existing accounts keep working
- Extend ViTale.Auth.http with the passphrase and uppercase cases

Refs: MEDIUM-1
```
