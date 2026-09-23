# 01 — BASELINE: Tình trạng thật của code (đã xác minh bằng cách đọc source)

Tài liệu này đính chính báo cáo `code_review_report.md`. **Tin tài liệu này, không tin report gốc** khi hai bên mâu thuẫn.

---

## A. Những điểm report mô tả SAI hoặc THIẾU CHÍNH XÁC

### A1. `[CRITICAL-2]` Exception Middleware — mô tả sai một nửa

Report nói *"Toàn bộ validation domain bị vô hiệu hóa, server trả 500"*. **Không đúng ở thời điểm hiện tại.**

Sự thật:
- `ExceptionHandlingMiddleware.cs` định nghĩa lại 5 class exception trùng tên trong `namespace WebApi.Middleware` (dòng 90–102).
- Các khối `catch` bind vào **class nội bộ** `WebApi.Middleware.*`.
- **Nhưng** `AuthController.cs`, `ChatController.cs`, `GamificationController.cs`, `AdminController.cs` đều có `using WebApi.Middleware;` → chúng ném đúng class mà middleware bắt. Hiện tại vẫn trả 400/401 đúng.
- `AiServiceException` **không** bị định nghĩa lại, nên `ChatProviderChain` (ném `Domain.Exceptions.AiServiceException`) vẫn được bắt đúng → 503.

Rủi ro thật: **bẫy tiềm ẩn**. Ngay khi bất kỳ code nào trong `Domain` / `Application` / `Infrastructure` ném `Domain.Exceptions.ValidationException`, nó sẽ rơi xuống `catch (Exception)` → **500**. Bắt buộc phải sửa, nhưng phải sửa **đúng cách** (xem TASK-02) — nếu chỉ xoá class trùng tên mà không sửa các file phụ thuộc thì **build sẽ fail ngay**.

**Các điểm phụ thuộc bắt buộc phải sửa kèm:**

| File | Dòng | Nội dung |
|---|---|---|
| `WebApi/Controllers/BaseController.cs` | 37 | `throw new WebApi.Middleware.UnauthorizedException(...)` — fully-qualified, sẽ vỡ |
| `WebApi/Controllers/AuthController.cs` | 174, 178 | `throw new UnauthorizedException(...)` |
| `WebApi/Controllers/ChatController.cs` | 55 | `throw new ValidationException(...)` |
| `WebApi/Controllers/GamificationController.cs` | 51, 389, 391 | `throw new ValidationException(...)` |

### A2. `[MEDIUM-3]` `merge.sql` — **FILE KHÔNG TỒN TẠI**

Đã tìm toàn repo: không có `merge.sql` ở bất kỳ đâu. Issue này là rác, **bỏ hoàn toàn**. Không có TASK tương ứng.

### A3. `[CRITICAL-3]` và `[CRITICAL-4]` — nghiêm trọng hơn report mô tả

- Repo `github.com/AllainDev/ViTale` đang ở chế độ **PUBLIC**.
- `.env` **không** bị commit (đã có trong `.gitignore`) — điểm này report nói đúng một phần.
- **Nhưng** `.env.example` **CÓ** trong git và chứa secret thật. Secret còn nằm trong **git history**:

| Secret | Commit chứa | File |
|---|---|---|
| `SMTP_PASSWORD=qtroxjwm` | `4c90201` | `.env.example` |
| `GROQ_API_KEYS=gsk_...` | `4c90201`, `2fb43aa` | `.env.example` |
| `GROQ_API_KEYS=gsk_...` | `639bd61` | `docs/superpowers/specs/2026-07-14-hanoi-ai-guide-design.md` |
| `GROQ_API_KEYS=gsk_...` | `e77f552` | `docs/superpowers/plans/2026-07-14-hanoi-ai-guide.md` |
| `GROQ_API_KEYS=gsk_...` | `4d225ce` | `.superpowers/sdd/workspace/task-19-brief.md`, `task-5-report.md` |

→ **Sửa file hiện tại KHÔNG đủ.** Bắt buộc revoke + xoay vòng key. Xem TASK-01.

### A4. `[MEDIUM-9]` FluentAssertions — có bẫy giấy phép

`Domain.Tests` đã dùng `FluentAssertions 7.0.0`. Nếu thêm vào `Application.Tests` mà để NuGet tự chọn version mới nhất → kéo về v8+, **có phí giấy phép thương mại**. Bắt buộc pin `7.0.0`.

### A5. `[HIGH-6]` UUID → khả thi vì dự án chưa lên prod

Vì **chưa có production data**, phương án tối ưu không phải "migrate UUID cũ" mà là: đổi generator sang **UUIDv7 (`Guid.CreateVersion7()` — có sẵn .NET 9+)** rồi **squash lại migration**. Xem TASK-15, TASK-16.

---

## B. Lỗi report BỎ SÓT (phát hiện khi đọc source)

### B1. 🔴 JWT bị lưu trong `localStorage` — lỗ hổng XSS token-theft

`frontend/src/lib/api.ts` dòng 5–8 ghi comment *"NEVER read JWT from localStorage"*, nhưng **dòng 10 lại đọc đúng từ localStorage**:

```ts
const token = typeof window !== 'undefined' ? localStorage.getItem('vitale_jwt') : null;
```

`AuthContext.tsx` dòng 89 **ghi JWT vào localStorage**. `Canvas.tsx` dòng 134, 168, 195, 302 cũng dùng. → Bất kỳ XSS nào cũng lấy được access token. Xử lý ở **TASK-07**.

### B2. 🔴 Luồng refresh token hiện tại **đã hỏng sẵn**

- Cookie `vitale_jwt` có `Expires = UtcNow + 15 phút` → sau 15 phút **trình duyệt tự xoá cookie**.
- `AuthController.RefreshToken()` đọc token từ chính cookie `vitale_jwt` đó → sau 15 phút không còn gì để đọc → 401.
- Cookie `vitale_refresh_token` được tạo nhưng **server không bao giờ đọc nó**.
- ⇒ Refresh hiện chỉ "chạy được" nhờ token lưu trong `localStorage` gửi qua header `Authorization`, tức là **chính lỗ hổng B1 đang che lỗi B2**. Sửa một cái mà không sửa cái kia sẽ làm người dùng bị đăng xuất sau 15 phút.
- `Logout()` gọi `Response.Cookies.Delete("vitale_refresh_token")` **không truyền `Path`**, trong khi cookie được set với `Path=/api/v1/auth/refresh` → **xoá không thành công**.

⇒ TASK-04, 05, 06, 07 **phải làm liền mạch thành một cụm**, không được dừng giữa chừng.

### B3. 🟠 `Domain/Exceptions/RateLimitExceededException.cs` thiếu dấu `$`

```csharp
: Exception("Rate limit exceeded, retry in {retryAfterSeconds}s")   // ← thiếu $
```
Message trả về nguyên văn `{retryAfterSeconds}`. Sửa ở TASK-02.

### B4. 🟠 `frontend/Dockerfile.dev` **KHÔNG TỒN TẠI**

`docker-compose.yml` dòng 92 trỏ tới `dockerfile: Dockerfile.dev` trong `./frontend`. File này không có → `docker compose up` **fail ngay ở bước build**. Sửa ở TASK-11.

### B5. 🟠 Lệch tên biến môi trường Groq

- `docker-compose.yml` dòng 54 truyền `GROQ_API_KEY`.
- `ChatProviderChainBuilder.cs` dòng 35 đọc `GROQ_API_KEYS` (số nhiều).
- ⇒ Chạy bằng docker-compose thì **không có provider nào được nạp** → `InvalidOperationException` lúc khởi động. Sửa ở TASK-11.

### B6. 🟠 Hai unit test trong `Application.Tests` đang FAIL do sai contract

`ChatProviderChainTests.cs`:
- Dòng 70: `Assert.ThrowsAsync<AggregateException>` — nhưng `ChatProviderChain` ném `AiServiceException`.
- Dòng 82: `Assert.ThrowsAsync<ArgumentException>` — nhưng chain bọc lại thành `AiServiceException`.

`ChatPromptBuilderTests.cs` dòng 107: `Assert.EndsWith(prompt.Trim(), prompt.Trim());` — assert tự so với chính nó, **luôn đúng, vô nghĩa**.

Sửa ở TASK-03. **Phải sửa trước** các task khác, nếu không sẽ không phân biệt được "test fail do mình" hay "test fail sẵn".

### B7. 🟢 `frontend/src/lib/api/auth.ts` là dead code sai đường dẫn

Không được import ở bất kỳ đâu, và gọi `/api/auth/login` trong khi backend là `/api/v1/auth/login`. Xoá ở TASK-23.

### B8. 🟡 `AdminAuthFilter` sẽ đổi hành vi sau TASK-04

`RequireAdminJwtAttribute` gọi `authService.ValidateJwt(token)`. Hiện tại `ValidateLifetime = false` nên **admin token hết hạn vẫn dùng được tới 30 ngày**. Sau TASK-04 nó sẽ enforce hạn 1 ngày → admin sẽ phải đăng nhập lại mỗi ngày. **Đây là hành vi đúng**, nhưng phải báo trước cho team admin.

---

## C. Mốc hiện trạng phải ghi nhận trước khi sửa

Chạy lệnh ở `R6` trong `00-EXECUTION-RULES.md` và lưu 4 file `_baseline-*.txt`.
Dự kiến mốc:
- `dotnet build backend.slnx` → PASS
- `dotnet test Application.Tests` → **có ít nhất 2 test FAIL** (B6) + 8 test Hanoi cần Postgres đang chạy
- `npx tsc --noEmit` → cần ghi nhận số lỗi thật
- Mọi con số sau mỗi TASK **chỉ được giảm, không được tăng**.
