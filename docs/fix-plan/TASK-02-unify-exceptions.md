# TASK-02 — Hợp nhất Exception types (xoá class trùng tên)

| | |
|---|---|
| **Mức độ** | 🔴 CRITICAL |
| **Nhóm** | Nền tảng |
| **Phụ thuộc** | Không |
| **Ước lượng** | 30 phút |

---

## 1. Vấn đề

`backend/WebApi/Middleware/ExceptionHandlingMiddleware.cs`:
- Dòng 4: `using Domain.Exceptions;`
- Dòng 90–102: **định nghĩa lại** 5 class trùng tên trong `namespace WebApi.Middleware`.

Theo quy tắc phân giải tên của C#, các khối `catch` ở dòng 29–50 bind vào class **nội bộ** (`WebApi.Middleware.*`) vì cùng namespace, không phải `Domain.Exceptions.*`.

Hệ quả: bất kỳ exception `Domain.Exceptions.ValidationException` nào ném từ tầng Domain/Application/Infrastructure sẽ **không được bắt**, rơi xuống `catch (Exception)` → **HTTP 500** thay vì 400.

Ngoài ra `Domain/Exceptions/RateLimitExceededException.cs` dòng 6 **thiếu dấu `$`** nên message trả về nguyên văn `{retryAfterSeconds}`.

> 📌 Xem `01-BASELINE.md` mục A1 — hiện tại controller *đang* ném đúng class nhờ `using WebApi.Middleware;`. Vì thế **nếu chỉ xoá class trùng tên mà không sửa 4 file phụ thuộc, build sẽ FAIL ngay.**

---

## 2. File bị ảnh hưởng

| File | Loại thay đổi |
|---|---|
| `backend/WebApi/Middleware/ExceptionHandlingMiddleware.cs` | Xoá dòng 89–102 |
| `backend/Domain/Exceptions/RateLimitExceededException.cs` | Thêm dấu `$` |
| `backend/WebApi/Controllers/BaseController.cs` | Sửa 1 dòng fully-qualified |
| `backend/WebApi/Controllers/AuthController.cs` | Thêm 1 `using` |
| `backend/WebApi/Controllers/ChatController.cs` | Thêm 1 `using` |
| `backend/WebApi/Controllers/GamificationController.cs` | Thêm 1 `using` |

**Không sửa file nào khác.**

---

## 3. Các bước thực hiện

### Bước 3.1 — Sửa `Domain/Exceptions/RateLimitExceededException.cs`

**BEFORE** (toàn bộ file, 9 dòng):
```csharp
using System;

namespace Domain.Exceptions;

public class RateLimitExceededException(int retryAfterSeconds)
    : Exception("Rate limit exceeded, retry in {retryAfterSeconds}s")
{
    public int RetryAfterSeconds { get; } = retryAfterSeconds;
}
```

**AFTER** (ghi đè toàn bộ file):
```csharp
using System;

namespace Domain.Exceptions;

public class RateLimitExceededException(int retryAfterSeconds)
    : Exception($"Rate limit exceeded, retry in {retryAfterSeconds}s")
{
    public int RetryAfterSeconds { get; } = retryAfterSeconds;
}
```

> Khác biệt duy nhất: `Exception("` → `Exception($"`.

---

### Bước 3.2 — Xoá class trùng tên trong `ExceptionHandlingMiddleware.cs`

Mở file. **Xoá toàn bộ** từ dòng 89 tới hết file (dòng 102). Tức là xoá đúng khối này:

**BEFORE** (phần cuối file, sau dấu `}` đóng class `ExceptionHandlingMiddleware`):
```csharp


// ── WebApi-layer Exception Types ───────────────────────────────────────────
// These are thrown by controllers and handled by this middleware.
// AiServiceException is defined in Domain.Exceptions (used by Infrastructure).
public class ValidationException(string message) : Exception(message);
public class NotFoundException(string message) : Exception(message);
public class ConflictException(string message) : Exception(message);
public class UnauthorizedException(string message) : Exception(message);

public class RateLimitExceededException(int retryAfterSeconds)
    : Exception($"Rate limit exceeded, retry in {retryAfterSeconds}s")
{
    public int RetryAfterSeconds { get; } = retryAfterSeconds;
}
```

**AFTER**: khối trên **không còn**. File kết thúc bằng dòng `}` đóng class `ExceptionHandlingMiddleware` (dòng 87 cũ).

Dòng 1–87 **giữ nguyên tuyệt đối**, bao gồm cả `using Domain.Exceptions;` ở dòng 4.

---

### Bước 3.3 — Sửa `BaseController.cs`

Đây là chỗ duy nhất dùng tên đầy đủ.

**BEFORE** (dòng 36–37):
```csharp
            return (HttpContext.Items["CurrentTraveler"] as Traveler)
                   ?? throw new WebApi.Middleware.UnauthorizedException("Unauthorized. Please log in.");
```

**AFTER**:
```csharp
            return (HttpContext.Items["CurrentTraveler"] as Traveler)
                   ?? throw new Domain.Exceptions.UnauthorizedException("Unauthorized. Please log in.");
```

> Không cần thêm `using` vì đang dùng tên đầy đủ.

---

### Bước 3.4 — Thêm `using Domain.Exceptions;` vào 3 controller

Với **từng** file dưới đây, thêm đúng **một** dòng `using Domain.Exceptions;` vào cuối khối `using`, **ngay trước** dòng trống phía trên `namespace WebApi.Controllers;`.

#### `WebApi/Controllers/AuthController.cs`

**BEFORE** (dòng 1–12):
```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Application.DTOs;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using WebApi.Middleware;

namespace WebApi.Controllers;
```

**AFTER**:
```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Application.DTOs;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Infrastructure.Persistence;
using WebApi.Middleware;

namespace WebApi.Controllers;
```

#### `WebApi/Controllers/ChatController.cs`

**BEFORE** (dòng 9–14):
```csharp
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Services;
using Infrastructure.Services.Providers;
using WebApi.Middleware;
using ChatMessage = Application.Interfaces.Services.ChatMessage;
```

**AFTER**:
```csharp
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Infrastructure.Services;
using Infrastructure.Services.Providers;
using WebApi.Middleware;
using ChatMessage = Application.Interfaces.Services.ChatMessage;
```

#### `WebApi/Controllers/GamificationController.cs`

**BEFORE** (dòng 1–7):
```csharp
using Application.DTOs;
using Application.Interfaces.Services;
using Application.Interfaces.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using WebApi.Middleware;
```

**AFTER**:
```csharp
using Application.DTOs;
using Application.Interfaces.Services;
using Application.Interfaces.Persistence;
using Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using WebApi.Middleware;
```

> **Giữ lại** `using WebApi.Middleware;` ở cả 3 file — nó còn cần cho `RequireAdminJwtAttribute`.

---

### Bước 3.5 — `AdminController.cs`: KHÔNG sửa

`AdminController.cs` có `using WebApi.Middleware;` nhưng **không ném exception nào** trong nhóm này (đã kiểm tra bằng grep). Để nguyên.

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Xoá class trùng tên nhưng quên `BaseController.cs` dòng 37 | `CS0234: namespace 'Middleware' does not contain 'UnauthorizedException'` | Làm đủ Bước 3.3 |
| Xoá luôn `using WebApi.Middleware;` ở controller | `CS0246: RequireAdminJwtAttribute not found` | Chỉ **thêm** using, không xoá |
| Xoá nhầm cả dòng `}` đóng class ở dòng 87 | `CS1513: } expected` | Đếm kỹ: giữ dòng 1–87, xoá 88–102 |
| Thêm `using FluentValidation;` vào controller | Xung đột tên `ValidationException` | Không thêm |
| Sửa nội dung `WriteErrorAsync` hoặc thứ tự `catch` | Đổi hành vi API ngoài phạm vi | Chỉ xoá khối cuối file |

**Thứ tự `catch` phải giữ nguyên**: `ValidationException` → `NotFoundException` → `ConflictException` → `UnauthorizedException` → `RateLimitExceededException` → `AiServiceException` → `Exception`. Vì tất cả đều kế thừa trực tiếp `Exception` (không phân cấp lẫn nhau), thứ tự không gây lỗi biên dịch, nhưng giữ nguyên để không đổi hành vi.

---

## 5. Rollback

```powershell
git checkout -- backend/WebApi/Middleware/ExceptionHandlingMiddleware.cs `
                backend/Domain/Exceptions/RateLimitExceededException.cs `
                backend/WebApi/Controllers/BaseController.cs `
                backend/WebApi/Controllers/AuthController.cs `
                backend/WebApi/Controllers/ChatController.cs `
                backend/WebApi/Controllers/GamificationController.cs
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Build & test

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet build backend.slnx
# → Build succeeded. 0 Error(s)

dotnet test Domain.Tests/Domain.Tests.csproj
# → số test fail KHÔNG được tăng so với _baseline-test.txt
```

### 6.2 Kiểm tra tĩnh — không còn class trùng tên

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
Select-String -Path WebApi\Middleware\ExceptionHandlingMiddleware.cs -Pattern "public class (Validation|NotFound|Conflict|Unauthorized|RateLimitExceeded)Exception"
# → phải RỖNG

Select-String -Path WebApi\**\*.cs -Pattern "WebApi\.Middleware\.(Validation|NotFound|Conflict|Unauthorized)Exception"
# → phải RỖNG
```

### 6.3 Kiểm tra động — exception ánh xạ đúng HTTP status

Khởi động API (`dotnet run --project WebApi`), rồi:

```powershell
# ValidationException → 400
curl.exe -i -X POST http://localhost:5000/api/v1/chat/message `
  -H "Content-Type: application/json" -d '{\"message\":\"\"}'
# → HTTP/1.1 400 Bad Request
# → body chứa "errorCode":"VALIDATION_ERROR"

# UnauthorizedException → 401
curl.exe -i -X POST http://localhost:5000/api/v1/auth/refresh
# → HTTP/1.1 401 Unauthorized
# → body chứa "errorCode":"UNAUTHORIZED"
```

Nếu nhận **500** ở bất kỳ lệnh nào → TASK chưa xong.

### 6.4 Kiểm tra message rate-limit đã nội suy

Thêm tạm một test vào `Domain.Tests` (xoá sau khi xác nhận), hoặc chạy trong `dotnet script` / LINQPad:
```csharp
new Domain.Exceptions.RateLimitExceededException(60).Message
// → phải là "Rate limit exceeded, retry in 60s"
// → KHÔNG phải "Rate limit exceeded, retry in {retryAfterSeconds}s"
```

---

## 7. Commit

```
fix(api): unify exception types on Domain.Exceptions

The WebApi.Middleware namespace redefined ValidationException,
NotFoundException, ConflictException, UnauthorizedException and
RateLimitExceededException, so catch blocks bound to the local types and
any Domain.Exceptions.* thrown from lower layers fell through to the
generic handler and returned HTTP 500 instead of 400/401/404/409/429.

- Remove the duplicate exception declarations from ExceptionHandlingMiddleware
- Point BaseController at Domain.Exceptions.UnauthorizedException
- Add `using Domain.Exceptions;` to Auth/Chat/Gamification controllers
- Fix missing $ interpolation in Domain RateLimitExceededException message

Refs: CRITICAL-2
```
