# TASK-08 — ForwardedHeaders + chuyển sang RateLimiter built-in

| | |
|---|---|
| **Mức độ** | 🟠 HIGH |
| **Nhóm** | Middleware |
| **Phụ thuộc** | TASK-02 |
| **Ước lượng** | 2 giờ |

---

## 1. Vấn đề

`backend/WebApi/Middleware/RateLimitingMiddleware.cs`:

**1. IP spoofing (dòng 117–122)**
```csharp
var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
if (!string.IsNullOrEmpty(forwarded))
    return forwarded.Split(',')[0].Trim();
```
Header `X-Forwarded-For` do **client** gửi. Kẻ tấn công chỉ cần đổi header mỗi request là né sạch rate limit — kể cả giới hạn 5 lần/phút của `/auth/login` và `/admin/login` (brute-force password).

**2. Race condition (dòng 88–95)**
```csharp
var cacheEntry = _cache.GetOrCreate(key, ...);
int count = cacheEntry!.Count + 1;
_cache.Set(key, new { Count = count, ... }, ...);
```
Đọc–tăng–ghi **không nguyên tử**. Nhiều request đồng thời đọc cùng một giá trị ⇒ bộ đếm bị mất, giới hạn thực tế cao hơn nhiều lần cấu hình.

**3. Kiểu ẩn danh trong cache**
`new { Count = ..., Expires = ... }` là anonymous type — không thể kiểm soát, không thread-safe.

---

## 2. File bị ảnh hưởng

| File | Thay đổi |
|---|---|
| `backend/WebApi/Program.cs` | Thêm ForwardedHeaders + cấu hình RateLimiter + thay middleware |
| `backend/WebApi/Middleware/RateLimitingMiddleware.cs` | **XOÁ FILE** |
| `.env.example` | Thêm `TRUSTED_PROXIES` |

> `Microsoft.AspNetCore.RateLimiting` nằm trong `Microsoft.NET.Sdk.Web` — **không cần cài package**.

---

## 3. Các bước thực hiện

### Bước 3.1 — `Program.cs`: thêm `using`

**BEFORE** (dòng 1–14):
```csharp
using Microsoft.EntityFrameworkCore;
using Serilog;
```
**AFTER** — thêm 3 dòng vào cuối khối `using` (sau `using Microsoft.AspNetCore.Authentication;` ở dòng 14):
```csharp
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
```

### Bước 3.2 — `Program.cs`: cấu hình ForwardedHeaders

Chèn **ngay sau** khối `builder.Services.AddMemoryCache();` (dòng 136).

**BEFORE**:
```csharp
    // ── Memory Cache (for rate limiting counters) ───────────────────────────
    builder.Services.AddMemoryCache();
```

**AFTER**:
```csharp
    // ── Memory Cache ────────────────────────────────────────────────────────
    builder.Services.AddMemoryCache();

    // ── Forwarded Headers (đứng sau nginx / Cloudflare) ─────────────────────
    // X-Forwarded-For do CLIENT gửi được, nên chỉ tin khi request đến TỪ proxy
    // đã khai báo. Không khai báo proxy ⇒ không tin header ⇒ dùng IP TCP thật.
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

        // Mặc định KnownNetworks/KnownProxies chứa loopback. Xoá sạch rồi chỉ
        // thêm đúng những gì vận hành khai báo qua TRUSTED_PROXIES.
        options.KnownNetworks.Clear();
        options.KnownProxies.Clear();

        var trusted = Environment.GetEnvironmentVariable("TRUSTED_PROXIES");
        if (!string.IsNullOrWhiteSpace(trusted))
        {
            foreach (var entry in trusted.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (entry.Contains('/'))
                {
                    // Dạng CIDR: 172.18.0.0/16
                    var parts = entry.Split('/');
                    if (System.Net.IPAddress.TryParse(parts[0], out var netIp) && int.TryParse(parts[1], out var prefix))
                        options.KnownNetworks.Add(new IPNetwork(netIp, prefix));
                }
                else if (System.Net.IPAddress.TryParse(entry, out var ip))
                {
                    options.KnownProxies.Add(ip);
                }
            }
            Log.Information("ForwardedHeaders: trusting {Count} proxy entries", 
                options.KnownProxies.Count + options.KnownNetworks.Count);
        }
        else
        {
            Log.Warning("TRUSTED_PROXIES is not set — X-Forwarded-For will be IGNORED and the raw TCP peer IP is used.");
        }

        options.ForwardLimit = 1; // chỉ bóc đúng 1 lớp proxy
    });
```

> `IPNetwork` ở đây là `Microsoft.AspNetCore.HttpOverrides.IPNetwork`. Trên .NET 8+ có thêm `System.Net.IPNetwork` trùng tên — nếu build báo mơ hồ (ambiguous), viết đầy đủ `new Microsoft.AspNetCore.HttpOverrides.IPNetwork(netIp, prefix)`.

### Bước 3.3 — `Program.cs`: cấu hình RateLimiter

Chèn **ngay sau** khối vừa thêm ở Bước 3.2.

```csharp
    // ── Rate Limiting (built-in, thread-safe) ───────────────────────────────
    // Thay cho RateLimitingMiddleware tự viết: bộ đếm cũ dùng read-modify-write
    // trên IMemoryCache nên mất count khi có request đồng thời.
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        options.OnRejected = async (context, ct) =>
        {
            var window = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
                ? (int)retryAfter.TotalSeconds
                : 60;

            context.HttpContext.Response.Headers["Retry-After"] = window.ToString();
            context.HttpContext.Response.ContentType = "application/json";

            context.HttpContext.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("RateLimiter")
                .LogWarning("Rate limit exceeded for {Path} from {Ip}",
                    context.HttpContext.Request.Path,
                    context.HttpContext.Connection.RemoteIpAddress);

            // Giữ nguyên shape JSON như middleware cũ để frontend không phải đổi
            await context.HttpContext.Response.WriteAsJsonAsync(new
            {
                error = $"Rate limit exceeded, please try again in {window} seconds",
                errorCode = "RATE_LIMIT_EXCEEDED",
                retryAfterSeconds = window
            }, ct);
        };

        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        {
            var path = ctx.Request.Path.Value?.ToLowerInvariant() ?? string.Empty;

            // IP thật — sau UseForwardedHeaders, RemoteIpAddress đã là IP client
            // nếu (và chỉ nếu) request đến từ proxy đã khai báo trong TRUSTED_PROXIES.
            var ip = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            var traveler = ctx.Items["CurrentTraveler"] as Domain.Entities.Traveler;
            var travelerKey = traveler?.Id.ToString();

            // (prefix, theo IP?, limit, cửa sổ giây) — giữ nguyên bảng luật cũ
            (string Prefix, bool ByIp, int Limit, int Window)[] rules =
            [
                ("/api/v1/products/activate",        true,  5,   60),
                ("/api/v1/chat/message",             false, 20,  60),
                ("/api/v1/checkins",                 false, 10,  60),
                ("/api/v1/vouchers/claim",           false, 5,   60),
                ("/api/v1/auth/link-account",        true,  10,  60),
                ("/api/v1/auth/login",               true,  5,   60),
                ("/api/v1/auth/refresh",             true,  30,  60),
                ("/api/v1/auth/profile",             false, 300, 60),
                ("/api/v1/auth/logout",              true,  30,  60),
                ("/api/v1/gamification/status",      false, 200, 60),
                ("/api/v1/gamification/checkpoints", false, 200, 60),
                ("/api/v1/admin/login",              true,  5,   60),
            ];

            foreach (var rule in rules)
            {
                if (!path.StartsWith(rule.Prefix, StringComparison.OrdinalIgnoreCase))
                    continue;

                var limit = rule.Limit;

                // Người dùng đã đăng ký được chat nhiều hơn
                if (rule.Prefix == "/api/v1/chat/message" && traveler?.IsRegistered == true)
                    limit = 30;

                string partitionKey;
                if (rule.ByIp)
                {
                    partitionKey = $"ip:{ip}:{rule.Prefix}";
                }
                else if (travelerKey is not null)
                {
                    partitionKey = $"traveler:{travelerKey}:{rule.Prefix}";
                }
                else
                {
                    // Chưa xác định được traveler → rơi về giới hạn theo IP thay vì
                    // bỏ qua hoàn toàn như middleware cũ.
                    partitionKey = $"ip:{ip}:{rule.Prefix}";
                }

                return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ =>
                    new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = limit,
                        Window = TimeSpan.FromSeconds(rule.Window),
                        QueueLimit = 0,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        AutoReplenishment = true
                    });
            }

            // Mặc định: 5000 request/phút theo IP
            return RateLimitPartition.GetFixedWindowLimiter($"ip:{ip}:default", _ =>
                new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5000,
                    Window = TimeSpan.FromSeconds(60),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
        });
    });
```

### Bước 3.4 — `Program.cs`: sửa pipeline

**BEFORE** (dòng 256–284):
```csharp
    // ── Middleware Pipeline (order matters!) ─────────────────────────────────
    // 1. Exception handling FIRST — catches everything below
    app.UseMiddleware<ExceptionHandlingMiddleware>();

    // 2. Serilog request logging
    app.UseSerilogRequestLogging(opts =>
    {
        opts.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000}ms";
    });

    // 3. CORS before auth
    app.UseCors("ViTalePolicy");

    // 4. Security headers
    app.Use(async (ctx, next) =>
    {
        ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
        ctx.Response.Headers["X-Frame-Options"] = "DENY";
        ctx.Response.Headers["X-XSS-Protection"] = "1; mode=block";
        ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        await next();
    });

    // 5. Anonymous identity middleware — creates vitale_session cookie if missing
    app.UseMiddleware<AnonymousIdentityMiddleware>();

    // 6. Rate limiting middleware
    app.UseMiddleware<RateLimitingMiddleware>();
```

**AFTER**:
```csharp
    // ── Middleware Pipeline (order matters!) ─────────────────────────────────
    // 0. Forwarded headers PHẢI đứng đầu — mọi thứ phía sau mới thấy IP client đúng
    app.UseForwardedHeaders();

    // 1. Exception handling — bắt mọi thứ bên dưới
    app.UseMiddleware<ExceptionHandlingMiddleware>();

    // 2. Serilog request logging
    app.UseSerilogRequestLogging(opts =>
    {
        opts.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000}ms";
    });

    // 3. CORS before auth
    app.UseCors("ViTalePolicy");

    // 4. Security headers
    app.Use(async (ctx, next) =>
    {
        ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
        ctx.Response.Headers["X-Frame-Options"] = "DENY";
        ctx.Response.Headers["X-XSS-Protection"] = "1; mode=block";
        ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        await next();
    });

    // 5. Anonymous identity — tạo cookie vitale_session và gán CurrentTraveler.
    //    PHẢI đứng TRƯỚC rate limiter vì limiter phân vùng theo traveler.
    app.UseMiddleware<AnonymousIdentityMiddleware>();

    // 6. Rate limiting (built-in, thread-safe)
    app.UseRateLimiter();
```

### Bước 3.5 — XOÁ file middleware cũ

```powershell
Remove-Item C:\Users\Admin\Desktop\ViTale\backend\WebApi\Middleware\RateLimitingMiddleware.cs
```

### Bước 3.6 — `.env.example`: thêm `TRUSTED_PROXIES`

Thêm vào cuối khối `# ── CORS ──`:

```env
# ── REVERSE PROXY ────────────────────────────────────────────
# Danh sách IP / CIDR của reverse proxy được tin (ngăn cách bằng dấu phẩy).
# CHỈ khi request đến từ các địa chỉ này thì header X-Forwarded-For mới được tin.
# Để TRỐNG ở môi trường dev (không có proxy) — khi đó dùng IP TCP thật.
# Ví dụ docker-compose (nginx cùng mạng bridge):  TRUSTED_PROXIES=172.18.0.0/16
# Ví dụ production sau Cloudflare:                TRUSTED_PROXIES=<IP nội bộ của nginx>
TRUSTED_PROXIES=
```

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Đặt `UseForwardedHeaders()` sau `UseRateLimiter()` | Limiter vẫn thấy IP của proxy ⇒ toàn bộ user chung một quota | Đặt **dòng đầu tiên** của pipeline |
| Không `KnownNetworks.Clear()` | Giữ default loopback, dễ bị lợi dụng ở dev | Làm đúng Bước 3.2 |
| Đặt `TRUSTED_PROXIES=0.0.0.0/0` cho "tiện" | Tin mọi X-Forwarded-For ⇒ **lỗ hổng y như cũ** | Chỉ liệt kê IP proxy thật |
| Đặt `UseRateLimiter()` trước `AnonymousIdentityMiddleware` | `ctx.Items["CurrentTraveler"]` luôn null ⇒ mọi route theo-user rơi về IP | Giữ đúng thứ tự Bước 3.4 |
| Đổi shape JSON của 429 | Frontend đọc `err.error` / `err.errorCode` sẽ vỡ | Giữ nguyên 3 field ở Bước 3.3 |
| Thêm `[EnableRateLimiting]` vào controller | Xung đột với `GlobalLimiter` | Không thêm attribute nào |
| Quên xoá `RateLimitingMiddleware.cs` | Chạy hai lớp limiter chồng nhau | Bước 3.5 |

### Giới hạn đã biết

`GlobalLimiter` lưu bộ đếm **trong bộ nhớ của từng instance**. Khi scale ra nhiều instance, giới hạn thực tế = `limit × số instance`. Với quy mô hiện tại (1 instance) là chấp nhận được. Khi scale-out, thay bằng limiter dùng Redis — ghi vào `FINDINGS.md` như nợ kỹ thuật, **không** làm trong TASK này.

---

## 5. Rollback

```powershell
cd C:\Users\Admin\Desktop\ViTale
git checkout -- backend/WebApi/Program.cs backend/WebApi/Middleware/RateLimitingMiddleware.cs .env.example
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Build

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet build backend.slnx
# → 0 Error(s)

Test-Path WebApi\Middleware\RateLimitingMiddleware.cs
# → False
```

### 6.2 Rate limit thực sự chặn

Khởi động API với `TRUSTED_PROXIES` **để trống**.

```powershell
$api = "http://localhost:5000/api/v1"
1..8 | ForEach-Object {
  $r = curl.exe -s -o NUL -w "%{http_code}" -X POST "$api/auth/login" `
        -H "Content-Type: application/json" `
        -d '{\"email\":\"nobody@example.com\",\"password\":\"wrong\"}'
  "$_ -> $r"
}
```
KỲ VỌNG: 5 lần đầu trả `401`, từ lần thứ 6 trở đi trả **`429`**.

### 6.3 Không né được bằng X-Forwarded-For (quan trọng nhất)

Đợi 60 giây cho cửa sổ reset, rồi:

```powershell
1..8 | ForEach-Object {
  $r = curl.exe -s -o NUL -w "%{http_code}" -X POST "$api/auth/login" `
        -H "Content-Type: application/json" `
        -H "X-Forwarded-For: 1.2.3.$_" `
        -d '{\"email\":\"nobody@example.com\",\"password\":\"wrong\"}'
  "$_ -> $r"
}
```
KỲ VỌNG: **vẫn 429 từ lần thứ 6** — vì `TRUSTED_PROXIES` trống nên header bị bỏ qua.
❌ Nếu tất cả đều 401 ⇒ ForwardedHeaders đang tin header không đúng, TASK chưa xong.

### 6.4 Header 429 đúng định dạng

```powershell
curl.exe -i -X POST "$api/auth/login" -H "Content-Type: application/json" -d '{\"email\":\"x@y.z\",\"password\":\"w\"}'
```
KỲ VỌNG khi bị chặn:
- `HTTP/1.1 429 Too Many Requests`
- có header `Retry-After: 60`
- body: `{"error":"Rate limit exceeded, please try again in 60 seconds","errorCode":"RATE_LIMIT_EXCEEDED","retryAfterSeconds":60}`

### 6.5 Không còn race condition

```powershell
# Bắn 20 request SONG SONG vào endpoint giới hạn 5/phút
$jobs = 1..20 | ForEach-Object {
  Start-Job -ScriptBlock {
    curl.exe -s -o NUL -w "%{http_code}`n" -X POST "http://localhost:5000/api/v1/auth/login" `
      -H "Content-Type: application/json" -d '{\"email\":\"x@y.z\",\"password\":\"w\"}'
  }
}
$results = $jobs | Wait-Job | Receive-Job
$jobs | Remove-Job
($results | Where-Object { $_ -match "429" }).Count
```
KỲ VỌNG: **≥ 15** request bị 429 (tối đa 5 lọt). Middleware cũ thường để lọt nhiều hơn hẳn.

### 6.6 Kiểm chứng ForwardedHeaders khi CÓ proxy tin cậy

Chạy lại API với `TRUSTED_PROXIES=127.0.0.1`, rồi lặp lại 6.3.
KỲ VỌNG: lúc này **mỗi IP giả có quota riêng** → tất cả đều 401. Điều này chứng minh cơ chế hoạt động đúng cả hai chiều.
⚠️ Sau khi test xong, **trả `TRUSTED_PROXIES` về trống** cho môi trường dev.

---

## 7. Commit

```
fix(api): replace hand-rolled rate limiter with the built-in one

The custom middleware trusted a client-supplied X-Forwarded-For header, so
any attacker could rotate the header to bypass the 5/min limit on
/auth/login and /admin/login, and its read-modify-write on IMemoryCache
lost counts under concurrency.

- Configure ForwardedHeaders with an explicit TRUSTED_PROXIES allow-list;
  with none configured the raw TCP peer IP is used
- Move to Microsoft.AspNetCore.RateLimiting with a partitioned fixed-window
  limiter, keeping the existing per-route limits and 429 JSON shape
- Delete WebApi/Middleware/RateLimitingMiddleware.cs

Refs: HIGH-1
```
