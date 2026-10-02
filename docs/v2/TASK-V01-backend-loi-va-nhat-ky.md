# TASK-V01 — Backend: chuẩn lỗi, nhật ký lỗi vào DB, khởi động an toàn

| Mục | Giá trị |
|---|---|
| Giai đoạn | 0 |
| Phụ thuộc | V00 |
| Effort | M |
| Xử lý | D10, F-004, F-022, F-037, F-040, N-12, N-13 |

## 1. Mục tiêu (kiểm được)
1. Mọi lỗi API trả đúng định dạng `01-CONTRACTS.md` mục A (có `errorCode`, `traceId`), kể cả lỗi validation tự động của `[ApiController]`.
2. Có `AppException(code, status, message, details)` để các task sau ném lỗi nghiệp vụ bằng mã.
3. Mọi lỗi 5xx được ghi vào bảng `app_error_logs`; frontend gửi lỗi về `POST /api/v1/client-logs` cũng được ghi.
4. Log file/console có `TraceId` để tra cứu chéo với bảng.
5. Một dịch vụ nền dọn dữ liệu cũ mỗi ngày (log lỗi > 30 ngày, refresh token hết hạn > 7 ngày — F-004).
6. Thiếu cấu hình R2 KHÔNG làm sập admin (F-037); biến OAuth rỗng KHÔNG làm sập API (F-040).
7. Xoá `GET /debug-jwt` (N-12); `DEBUG_EXCEPTIONS` chỉ có tác dụng ở Development (N-13); `.dockerignore` loại `.env`, `*.db` (F-022).

## 2. Phạm vi file
TẠO
- `backend/Domain/Exceptions/AppException.cs`
- `backend/Domain/Entities/AppErrorLog.cs`
- `backend/Application/Interfaces/Services/IErrorLogWriter.cs`
- `backend/Infrastructure/Services/ErrorLogWriter.cs`
- `backend/Infrastructure/Services/MaintenanceCleanupService.cs`
- `backend/WebApi/Middleware/TraceIds.cs`
- `backend/WebApi/Controllers/ClientLogsController.cs`
- `backend/Application/DTOs/System/ClientLogRequest.cs`
- Migration `AddAppErrorLogs` (sinh bằng `dotnet ef`)
- `backend/WebApi.IntegrationTests/ErrorLoggingTests.cs`
SỬA
- `backend/WebApi/Middleware/ExceptionHandlingMiddleware.cs`
- `backend/WebApi/Program.cs` (đăng ký DI, InvalidModelStateResponseFactory, Serilog template, middleware TraceId, rate limit, OAuth fallback, hosted service)
- `backend/Infrastructure/Persistence/ApplicationDbContext.cs` (DbSet + cấu hình bảng)
- `backend/Application/Interfaces/Services/IStorageService.cs` (thêm `bool IsConfigured { get; }`)
- `backend/Infrastructure/Services/R2StorageService.cs` (khởi tạo lười)
- `backend/WebApi/Controllers/AuthController.cs` (CHỈ xoá action `DebugJwt`)
- `backend/.dockerignore`

## 3. Đọc trước
`ExceptionHandlingMiddleware.cs`, `Program.cs` (toàn bộ), `R2StorageService.cs`, `IStorageService.cs`, `ApplicationDbContext.cs` (xem cách
cấu hình `RefreshToken` để làm theo), `RefreshTokenRepository.DeleteExpiredBeforeAsync`, `WebApi.IntegrationTests/ErrorHandlingTests.cs`.

## 4. Các bước

### 4.1 `AppException` (TẠO)
```csharp
namespace Domain.Exceptions;

/// <summary>Lỗi nghiệp vụ có mã ổn định cho frontend (01-CONTRACTS mục A). Message là tiếng Anh ngắn, an toàn.</summary>
public class AppException : Exception
{
    public string Code { get; }
    public int Status { get; }
    public object? Details { get; }

    public AppException(string code, int status, string message, object? details = null) : base(message)
    {
        Code = code;
        Status = status;
        Details = details;
    }
}
```

### 4.2 `TraceIds` (TẠO) — một nguồn duy nhất cho traceId
```csharp
using System.Diagnostics;
namespace WebApi.Middleware;
public static class TraceIds
{
    public static string Current(HttpContext ctx) => Activity.Current?.Id ?? ctx.TraceIdentifier;
}
```

### 4.3 Entity `AppErrorLog` (TẠO)
Thuộc tính khớp `01-CONTRACTS` B.1. Constructor `protected AppErrorLog() {}` + factory:
```csharp
public static AppErrorLog Create(string traceId, string source, string level, string message,
    string? method = null, string? path = null, int? statusCode = null, string? errorCode = null,
    string? exceptionType = null, string? stack = null, string? actor = null, string? userAgent = null)
```
Trong factory: `Id = Guid.CreateVersion7()`, `CreatedAt = DateTime.UtcNow`, cắt chuỗi: message 2000, stack 8000, userAgent 512, path 512
(viết helper `static string? Cut(string? s, int max) => s is null ? null : s.Length <= max ? s : s[..max];`).

`ApplicationDbContext`: `public DbSet<AppErrorLog> AppErrorLogs => Set<AppErrorLog>();` và trong `OnModelCreating`:
```csharp
modelBuilder.Entity<AppErrorLog>(e =>
{
    e.ToTable("app_error_logs");
    e.HasKey(x => x.Id);
    e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
    e.Property(x => x.TraceId).HasColumnName("trace_id").IsRequired();
    e.Property(x => x.Source).HasColumnName("source").IsRequired();
    e.Property(x => x.Level).HasColumnName("level").IsRequired();
    e.Property(x => x.Method).HasColumnName("method");
    e.Property(x => x.Path).HasColumnName("path");
    e.Property(x => x.StatusCode).HasColumnName("status_code");
    e.Property(x => x.ErrorCode).HasColumnName("error_code");
    e.Property(x => x.ExceptionType).HasColumnName("exception_type");
    e.Property(x => x.Message).HasColumnName("message").IsRequired();
    e.Property(x => x.Stack).HasColumnName("stack");
    e.Property(x => x.Actor).HasColumnName("actor");
    e.Property(x => x.UserAgent).HasColumnName("user_agent");
    e.Property(x => x.CreatedAt).HasColumnName("created_at");
    e.HasIndex(x => x.TraceId);
    e.HasIndex(x => x.CreatedAt).IsDescending();
});
```
(Kiểm cách viết `DbSet` hiện có trong file — làm giống y hệt kiểu đang dùng.)

### 4.4 `IErrorLogWriter` + `ErrorLogWriter`
```csharp
// Application/Interfaces/Services/IErrorLogWriter.cs
namespace Application.Interfaces.Services;
public interface IErrorLogWriter
{
    /// <summary>Ghi 1 dòng log lỗi. KHÔNG BAO GIỜ ném exception (log hỏng không được làm hỏng request).</summary>
    Task WriteAsync(Domain.Entities.AppErrorLog entry, CancellationToken ct = default);
}
```
```csharp
// Infrastructure/Services/ErrorLogWriter.cs — singleton, mở scope riêng để không dính transaction/DbContext đang lỗi của request
public sealed class ErrorLogWriter : IErrorLogWriter
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<ErrorLogWriter> _logger;
    public ErrorLogWriter(IServiceScopeFactory scopes, ILogger<ErrorLogWriter> logger) { _scopes = scopes; _logger = logger; }

    public async Task WriteAsync(AppErrorLog entry, CancellationToken ct = default)
    {
        try
        {
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.AppErrorLogs.Add(entry);
            await db.SaveChangesAsync(CancellationToken.None); // ghi kể cả khi client đã huỷ request
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not persist error log {TraceId}", entry.TraceId);
        }
    }
}
```
Đăng ký: `builder.Services.AddSingleton<IErrorLogWriter, ErrorLogWriter>();`

### 4.5 Sửa `ExceptionHandlingMiddleware` (GHI ĐÈ TOÀN BỘ file theo khung sau)
- Constructor nhận thêm `IErrorLogWriter writer` và `IHostEnvironment env`.
- Thứ tự `catch`:
  1. `AppException ex` → `WriteErrorAsync(ctx, ex.Status, ex.Code, ex.Message, ex.Details)`; nếu `ex.Status >= 500` thì log Error + ghi DB.
  2. Các catch cũ giữ nguyên mã (`VALIDATION_ERROR`, `NOT_FOUND`, `CONFLICT`, `UNAUTHORIZED`, `RATE_LIMIT_EXCEEDED` — thêm `details = new { retryAfterSeconds }`, `AI_SERVICE_UNAVAILABLE` — ghi DB vì là 503).
  3. `OperationCanceledException` khi `ctx.RequestAborted.IsCancellationRequested` → không ghi gì, `return` (client tự huỷ).
  4. `Exception ex` → log Error như cũ + ghi DB + trả `INTERNAL_ERROR`. `DEBUG_EXCEPTIONS` CHỈ được đọc khi `env.IsDevelopment()`.
- Hàm ghi DB:
```csharp
private Task PersistAsync(HttpContext ctx, int status, string code, Exception ex) =>
    _writer.WriteAsync(AppErrorLog.Create(
        traceId: TraceIds.Current(ctx), source: "server", level: status >= 500 ? "Error" : "Warning",
        message: ex.Message, method: ctx.Request.Method, path: ctx.Request.Path.Value,
        statusCode: status, errorCode: code, exceptionType: ex.GetType().FullName, stack: ex.ToString(),
        actor: ResolveActor(ctx), userAgent: ctx.Request.Headers.UserAgent.ToString()));

private static string? ResolveActor(HttpContext ctx)
{
    var staffId = ctx.User.FindFirst("sid_staff")?.Value;          // V04 sẽ đặt claim này
    if (staffId is not null) return $"staff:{staffId}";
    var tid = ctx.User.FindFirst("tid")?.Value;
    if (tid is not null) return $"traveler:{tid}";
    return (ctx.Items["CurrentTraveler"] as Domain.Entities.Traveler) is { } t ? $"traveler:{t.Id}" : null;
}
```
- `WriteErrorAsync(ctx, status, code, message, details = null)` trả JSON đúng mục A: `{ errorCode, error, traceId, timestamp, details }`
  (bỏ `details` khi null bằng `JsonIgnoreCondition.WhenWritingNull` hoặc tạo object 2 nhánh).

### 4.6 Lỗi validation tự động → định dạng chuẩn (Program.cs)
Tại `builder.Services.AddControllers()` thêm:
```csharp
.ConfigureApiBehaviorOptions(o =>
{
    o.InvalidModelStateResponseFactory = ctx =>
    {
        var fields = ctx.ModelState
            .Where(kv => kv.Value?.Errors.Count > 0)
            .ToDictionary(kv => kv.Key, kv => kv.Value!.Errors.Select(e => e.ErrorMessage).ToArray());
        return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new
        {
            errorCode = "VALIDATION_ERROR",
            error = "Invalid request.",
            traceId = WebApi.Middleware.TraceIds.Current(ctx.HttpContext),
            timestamp = DateTime.UtcNow.ToString("o"),
            details = new { fields }
        });
    };
})
```
(Nếu chuỗi `.AddControllers()` đã có `.AddJsonOptions(...)` — nối tiếp, không phá.)

### 4.7 TraceId vào log
- Ngay SAU `app.UseMiddleware<ExceptionHandlingMiddleware>();` thêm:
```csharp
app.Use(async (ctx, next) =>
{
    using (Serilog.Context.LogContext.PushProperty("TraceId", WebApi.Middleware.TraceIds.Current(ctx)))
        await next();
});
```
- Hai `outputTemplate` (console + file) trong `UseSerilog`: chèn ` [{TraceId}]` ngay sau `[{Level:u3}]`.
- Thêm header phản hồi `X-Trace-Id` (trong khối security headers): `ctx.Response.Headers["X-Trace-Id"] = TraceIds.Current(ctx);`
  và CORS `.WithExposedHeaders("X-Trace-Id")` để frontend đọc được.

### 4.8 `POST /api/v1/client-logs`
```csharp
// Application/DTOs/System/ClientLogRequest.cs
public sealed class ClientLogRequest
{
    [Required, RegularExpression("^(error|warning)$")] public string Level { get; set; } = "error";
    [Required, MaxLength(2000)] public string Message { get; set; } = "";
    [MaxLength(8000)] public string? Stack { get; set; }
    [Required, MaxLength(512)] public string Url { get; set; } = "";
    [MaxLength(128)] public string? TraceId { get; set; }
    [MaxLength(64)] public string? ErrorCode { get; set; }
}
```
```csharp
// WebApi/Controllers/ClientLogsController.cs
[ApiController]
[Route("api/v1/client-logs")]
public class ClientLogsController : ControllerBase
{
    private readonly IErrorLogWriter _writer;
    public ClientLogsController(IErrorLogWriter writer) => _writer = writer;

    [HttpPost]
    [RequestSizeLimit(16 * 1024)]
    public async Task<IActionResult> Post([FromBody] ClientLogRequest req)
    {
        var path = Uri.TryCreate(req.Url, UriKind.Absolute, out var u) ? u.AbsolutePath : req.Url.Split('?', '#')[0];
        await _writer.WriteAsync(AppErrorLog.Create(
            traceId: string.IsNullOrWhiteSpace(req.TraceId) ? TraceIds.Current(HttpContext) : req.TraceId!,
            source: "client", level: req.Level == "warning" ? "Warning" : "Error", message: req.Message,
            path: path, errorCode: req.ErrorCode, stack: req.Stack,
            userAgent: Request.Headers.UserAgent.ToString()));
        return NoContent();
    }
}
```
Rate limit: thêm vào mảng `rules` trong Program.cs: `("/api/v1/client-logs", true, 20, 60),` (theo IP).
**Lý do bỏ query/hash khỏi URL**: hash `/scan#t=VID-…` chứa mã QR — không được lưu vào log.

### 4.9 Dịch vụ dọn dẹp nền
```csharp
// Infrastructure/Services/MaintenanceCleanupService.cs
public sealed class MaintenanceCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<MaintenanceCleanupService> _logger;
    public MaintenanceCleanupService(IServiceScopeFactory scopes, ILogger<MaintenanceCleanupService> logger)
    { _scopes = scopes; _logger = logger; }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); // để app khởi động xong
        using var timer = new PeriodicTimer(TimeSpan.FromHours(24));
        do
        {
            try { await RunOnceAsync(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogError(ex, "Maintenance cleanup failed"); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task RunOnceAsync(CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var refresh = scope.ServiceProvider.GetRequiredService<IRefreshTokenRepository>();
        var now = DateTime.UtcNow;
        var logs = await db.AppErrorLogs.Where(x => x.CreatedAt < now.AddDays(-30)).ExecuteDeleteAsync(ct);
        var tokens = await refresh.DeleteExpiredBeforeAsync(now.AddDays(-7), ct);
        // V03 sẽ thêm: staff_sessions hết hạn > 30 ngày
        _logger.LogInformation("Maintenance cleanup: {Logs} error logs, {Tokens} refresh tokens removed", logs, tokens);
    }
}
```
Đăng ký: `builder.Services.AddHostedService<MaintenanceCleanupService>();`
Integration test KHÔNG cần tắt service (nó chờ 1 phút rồi mới chạy).

### 4.10 R2 khởi tạo lười (F-037)
- `IStorageService`: thêm `bool IsConfigured { get; }`.
- `R2StorageService`: constructor chỉ đọc biến môi trường vào field. `IsConfigured = !string.IsNullOrWhiteSpace(accessKey) && !string.IsNullOrWhiteSpace(secretKey) && !string.IsNullOrWhiteSpace(endpoint)`.
  Client tạo lười: `private readonly Lazy<IAmazonS3> _s3;` khởi tạo trong `Lazy` đúng như code cũ.
  Mọi method dùng S3 (`UploadAsync`, `DeleteAsync`, `GeneratePreSignedUrl`, …) gọi đầu tiên:
```csharp
private IAmazonS3 S3 => IsConfigured
    ? _s3.Value
    : throw new AppException("STORAGE_NOT_CONFIGURED", 503, "File storage is not configured.");
```
- Giữ nguyên chữ ký public các method khác. Có class giả nào khác implement `IStorageService` (test)? `grep -rn ": IStorageService" backend` — thêm `IsConfigured => true` cho chúng.

### 4.11 OAuth rỗng (F-040)
Trong Program.cs, 4 chỗ `?? "dummy"` đổi thành helper:
```csharp
static string OrDummy(string? v) => string.IsNullOrWhiteSpace(v) ? "dummy" : v;
// options.ClientId = OrDummy(builder.Configuration["OAUTH_GOOGLE_CLIENT_ID"] ?? Environment.GetEnvironmentVariable("OAUTH_GOOGLE_CLIENT_ID"));
```
(local function đặt trước `builder.Services.AddAuthentication`.)

### 4.12 Dọn nhỏ
- `AuthController`: xoá nguyên action `DebugJwt` (attribute + method). Không sửa gì khác.
- `backend/.dockerignore`: thêm cuối file
```
**/.env
**/.env.*
**/*.db
**/*Tests/
```

### 4.13 Migration
```bash
cd backend
dotnet ef migrations add AddAppErrorLogs --project Infrastructure --startup-project WebApi
```
Mở file migration: chỉ được có `CreateTable app_error_logs` + 2 index. Có gì khác (đổi bảng khác) ⇒ DỪNG, ghi FINDINGS (snapshot lệch).
```bash
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/migrate.ps1
```

## 5. Test phải viết — `WebApi.IntegrationTests/ErrorLoggingTests.cs` (`[Collection("api")]`)
1. `ValidationError_HasStandardShape`: POST `/api/v1/auth/login` body `{}` → 400, JSON có `errorCode="VALIDATION_ERROR"`, có `traceId` khác rỗng.
2. `ClientLog_IsPersisted_WithoutQueryOrHash`: POST `/api/v1/client-logs` `{ level:"error", message:"boom-<guid>", url:"https://x/scan?a=1#t=VID-SECRET" }` → 204;
   `WithDbAsync` đọc `AppErrorLogs` có `Message` chứa guid, `Source="client"`, `Path="/scan"` (không chứa `VID-SECRET`).
3. `ClientLog_RejectsBadLevel`: level `"info"` → 400 `VALIDATION_ERROR`.
4. `UnhandledException_Returns500_AndIsLogged` — test middleware trực tiếp, không cần endpoint:
```csharp
var writer = new CapturingWriter(); // class nội bộ implement IErrorLogWriter, lưu vào List
var mw = new ExceptionHandlingMiddleware(_ => throw new InvalidOperationException("secret detail"),
    NullLogger<ExceptionHandlingMiddleware>.Instance, writer, new FakeEnv("Production"));
var ctx = new DefaultHttpContext(); ctx.Response.Body = new MemoryStream();
await mw.InvokeAsync(ctx);
ctx.Response.StatusCode.Should().Be(500);
// đọc body: errorCode=INTERNAL_ERROR, KHÔNG chứa "secret detail"
writer.Entries.Should().ContainSingle(e => e.StatusCode == 500 && e.Message == "secret detail");
```
   (`FakeEnv` implement `IHostEnvironment` tối thiểu: `EnvironmentName`, các property khác trả mặc định.)
5. `AppException_MapsCodeAndStatus`: tương tự với `throw new AppException("TOKEN_REVOKED", 410, "x", new { a = 1 })` → 410, `errorCode="TOKEN_REVOKED"`, `details.a=1`, writer KHÔNG có entry (status < 500).
6. `DebugJwtEndpoint_IsGone`: GET `/api/v1/debug-jwt` → 404.
7. `Maintenance_DeletesOldErrorLogs`: thêm 1 log `CreatedAt` = 40 ngày trước (dùng reflection hoặc SQL `UPDATE app_error_logs SET created_at = now() - interval '40 days' WHERE id = …`), gọi `RunOnceAsync` (lấy service qua `factory.Services.GetServices<IHostedService>().OfType<MaintenanceCleanupService>().Single()`), dòng đó biến mất.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `cd backend && dotnet build backend.slnx` | 0 error |
| `dotnet test WebApi.IntegrationTests/WebApi.IntegrationTests.csproj --filter "FullyQualifiedName~ErrorLogging\|FullyQualifiedName~ErrorHandling"` | tất cả PASS |
| `dotnet test backend.slnx` | fail ≤ mốc V00 |
| `grep -rn "debug-jwt" backend --include=*.cs \| grep -v obj` | rỗng |
| `grep -n "DEBUG_EXCEPTIONS" backend/WebApi/Middleware/ExceptionHandlingMiddleware.cs` | nằm trong nhánh `IsDevelopment()` |
| Chạy API không có biến `CLOUDFLARE_R2_*` (`app-smoke` hoặc `dotnet run` sau khi tạm comment trong shell, KHÔNG sửa .env) → `curl -s -X POST localhost:5000/api/v1/admin/login -H "Content-Type: application/json" -d '{"username":"x","password":"y"}'` | 401 (không phải 500) |
| `docker exec vitale_db psql -U postgres -d vitale_db -c "\d app_error_logs"` | đủ 14 cột |
| `powershell ... scripts/verify.ps1` | không hồi quy |

## 7. Commit
`feat(api): V01 chuẩn hoá lỗi, nhật ký lỗi vào DB, dọn dẹp định kỳ, khởi động an toàn khi thiếu R2/OAuth`

## 8. Bẫy thường gặp
- `ErrorLogWriter` PHẢI là singleton dùng `IServiceScopeFactory`; inject thẳng `ApplicationDbContext` (scoped) vào singleton sẽ lỗi DI.
- Không `await` ghi log bằng `ctx.RequestAborted` (client huỷ thì log mất).
- Không đổi thứ tự middleware nào khác ngoài chỗ chèn ở 4.7.
- `ExecuteDeleteAsync` cần `using Microsoft.EntityFrameworkCore;` — chỉ ở Infrastructure, KHÔNG ở Application (luật kiến trúc).
- Không xoá các `catch` cũ; test cũ (`ErrorHandlingTests`) phải vẫn xanh.
