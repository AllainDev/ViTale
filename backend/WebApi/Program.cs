using Microsoft.EntityFrameworkCore;
using Serilog;
using Infrastructure.Persistence;
using Infrastructure.Services;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Services;
using Infrastructure.Repositories;
using WebApi.Middleware;
using Swashbuckle.AspNetCore.SwaggerGen;
using FluentValidation;
using FluentValidation.AspNetCore;
using System.Reflection;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

// ─── Bootstrap Serilog early so startup errors are captured ────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateBootstrapLogger();

Log.Information("ViTale API starting...");

try
{
    // NoClobber: biến môi trường THẬT (docker compose, CI, hosting) luôn thắng file .env.
    // Không có NoClobber, compose dev (mount ./backend nên container thấy WebApi/.env)
    // bị .env ghi đè DB_CONNECTION_STRING=localhost ⇒ API không tới được service db.
    DotNetEnv.Env.NoClobber().Load();
    var builder = WebApplication.CreateBuilder(args);

    // ── Validate required environment variables ─────────────────────────────
    RequireEnvVar("DB_CONNECTION_STRING");
    RequireEnvVar("JWT_SECRET");
    RequireEnvVar("STAFF_SECRET_KEY");  // V04: AES-GCM khoá bí mật TOTP của nhân viên
    // TASK-22: secret ký QR búp bê — kiểm tra NGAY lúc khởi động (fail-closed),
    // không đợi tới request đầu tiên tạo TokenService.
    Infrastructure.Services.DollTokenSecret.Resolve(builder.Configuration);

    // ── Serilog full configuration ──────────────────────────────────────────
    // V3-22: body tối đa 100 KB (mặc định Kestrel 30 MB ⇒ 1 IP gửi body 5 MB vẫn được đọc + parse).
    // Endpoint cần lớn hơn tự khai [RequestSizeLimit] (upload ảnh, import QR/điểm đến, thao tác hàng loạt).
    builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 100 * 1024);

    builder.Host.UseSerilog((ctx, cfg) =>
    {
        cfg
            .ReadFrom.Configuration(ctx.Configuration)
            .Enrich.FromLogContext()
            .Enrich.WithMachineName()
            .Enrich.WithEnvironmentName()
            .WriteTo.Console(outputTemplate:
                "[{Timestamp:HH:mm:ss} {Level:u3}] [{TraceId}] [{SourceContext}] {Message:lj}{NewLine}{Exception}");

        // V31: Cloud Run (có K_SERVICE) lấy log từ console; file ở đó nằm trong RAM.
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("K_SERVICE")))
            cfg.WriteTo.File(
                path: "/var/log/vitale/api-.log",
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                fileSizeLimitBytes: 100 * 1024 * 1024,  // 100MB
                outputTemplate:
                    "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] [{TraceId}] {Message:lj}{NewLine}{Exception}");

        // Suppress verbose framework logs in production
        if (!ctx.HostingEnvironment.IsDevelopment())
            cfg.MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
               .MinimumLevel.Override("System", Serilog.Events.LogEventLevel.Warning);
    });

    // ── Database ────────────────────────────────────────────────────────────
    var rawDbConn = builder.Configuration["DB_CONNECTION_STRING"]
        ?? Environment.GetEnvironmentVariable("DB_CONNECTION_STRING")
        ?? throw new InvalidOperationException("DB_CONNECTION_STRING not configured");
    var dbConnectionString = NormalizePostgresConnectionString(rawDbConn);

    builder.Services.AddDbContext<ApplicationDbContext>(options =>
    {
        options.UseNpgsql(
            dbConnectionString,
            npg =>
            {
                npg.EnableRetryOnFailure(3);
                npg.CommandTimeout(30);
            });

        if (builder.Environment.IsDevelopment())
            options.EnableSensitiveDataLogging().LogTo(Console.WriteLine);
    });

    // ── Repositories (Scoped) ───────────────────────────────────────────────
    builder.Services.AddScoped<WebApi.Controllers.Admin.AccountSessionRevoker>();
    builder.Services.AddScoped<Infrastructure.Services.AccountDataEraser>();
    builder.Services.AddScoped<ITravelerRepository, TravelerRepository>();
    builder.Services.AddScoped<IPassportAccountRepository, PassportAccountRepository>();
    builder.Services.AddScoped<IProductRepository, ProductRepository>();
    builder.Services.AddScoped<ICharacterRepository, CharacterRepository>();
    builder.Services.AddScoped<ICheckpointRepository, CheckpointRepository>();
    builder.Services.AddScoped<ICheckinRecordRepository, CheckinRecordRepository>();
    builder.Services.AddScoped<IStampRepository, StampRepository>();
    builder.Services.AddScoped<IBadgeRepository, BadgeRepository>();
    builder.Services.AddScoped<ITravelerBadgeRepository, TravelerBadgeRepository>();
    builder.Services.AddScoped<IStoryChapterRepository, StoryChapterRepository>();
    builder.Services.AddScoped<IPartnerRepository, PartnerRepository>();
    builder.Services.AddScoped<IVoucherRepository, VoucherRepository>();
    builder.Services.AddScoped<ITravelerVoucherRepository, TravelerVoucherRepository>();
    builder.Services.AddScoped<IChatSessionRepository, ChatSessionRepository>();
    builder.Services.AddScoped<IChatMessageRepository, ChatMessageRepository>();
    builder.Services.AddScoped<ITranslationRepository, TranslationRepository>();
    builder.Services.AddScoped<IGamificationProfileRepository, GamificationProfileRepository>();
    builder.Services.AddScoped<IDollTokenRepository, DollTokenRepository>();
    builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
    builder.Services.AddScoped<IGuestChatUsageRepository, GuestChatUsageRepository>();
    builder.Services.AddScoped<IChatDailyUsageRepository, ChatDailyUsageRepository>();
    builder.Services.AddScoped<Infrastructure.Services.EmailRecipientThrottle>(); // V4-13
    builder.Services.AddScoped<Infrastructure.Services.TrafficReportService>(); // Traffic dashboard
    // V4-14: thanh toán Premium — cấu hình đọc 1 lần, lõi cấp Premium.
    builder.Services.AddSingleton(sp => Infrastructure.Services.Payments.PaymentOptions.From(
        sp.GetRequiredService<IConfiguration>(), sp.GetRequiredService<ILoggerFactory>().CreateLogger("Payments")));
    builder.Services.AddScoped<Infrastructure.Services.Payments.PaymentService>();
    // V4-15: PayPal REST (không SDK) — singleton để giữ access token.
    builder.Services.AddHttpClient("PayPal", c => c.Timeout = TimeSpan.FromSeconds(20));
    builder.Services.AddSingleton<Infrastructure.Services.Payments.IPayPalClient, Infrastructure.Services.Payments.PayPalClient>();
    builder.Services.AddScoped<IChatQuotaService, ChatQuotaService>();
    // Freemium (Dương) — lượt theo tài khoản (chat_quota_usage), gói Premium, lời chào upsell.
    builder.Services.AddSingleton(TimeProvider.System);
    builder.Services.AddScoped<IChatQuotaUsageRepository, ChatQuotaUsageRepository>();
    builder.Services.AddScoped<IPremiumSubscriptionRepository, PremiumSubscriptionRepository>();
    builder.Services.AddScoped<IQuotaService, QuotaService>();
    builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
    builder.Services.AddHostedService<SubscriptionExpirationBackgroundService>();
    builder.Services.AddScoped<IDestinationService, DestinationService>();
    builder.Services.AddScoped<IQrTokenAdminService, QrTokenAdminService>();
    builder.Services.AddScoped<IQrExportService, QrExportService>();
    builder.Services.AddScoped<IQrImportService, QrImportService>();
    builder.Services.AddScoped<Application.Interfaces.Persistence.IUnitOfWork, Infrastructure.Persistence.UnitOfWork>();

    // ── Chat Provider Chain (with multi-provider failover) ──
    builder.Services.AddSingleton<IChatProvider>(sp =>
        new ChatProviderChainBuilder(
            sp.GetRequiredService<IHttpClientFactory>(),
            sp.GetRequiredService<ILoggerFactory>()
        ).Build());

    // ── Hanoi AI Guide services (Scoped) ──
    builder.Services.AddScoped<IHanoiKnowledgeService, HanoiKnowledgeService>();
    builder.Services.AddScoped<ChatPromptBuilder>();
    builder.Services.AddScoped<ChatToolExecutor>();
    builder.Services.AddScoped<ChatTextPostProcessor>();

    // ── External Services (Scoped) ──────────────────────────────────────────
    // Có AZURE_SPEECH_KEY ⇒ Azure (giọng vi-VN-HoaiMyNeural); không thì MiniMax.
    if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AZURE_SPEECH_KEY")))
        builder.Services.AddScoped<ITextToSpeechService, AzureTtsService>();
    else
        builder.Services.AddScoped<ITextToSpeechService, MiniMaxTtsService>();
    builder.Services.AddScoped<Application.Interfaces.Services.IAuthenticationService, JwtAuthService>();
    builder.Services.AddScoped<IEmailService, SmtpEmailService>();
    builder.Services.AddScoped<IEmailValidationService, EmailValidationService>();
    builder.Services.AddScoped<IOAuthSignInService, OAuthSignInService>();
    builder.Services.AddScoped<ITokenService, TokenService>();

    // V04: nhân viên — cookie HttpOnly `vitale_staff`, TOTP bắt buộc, CSRF, nhật ký
    builder.Services.AddSingleton(_ =>
        Infrastructure.Security.SecretProtector.FromBase64(Environment.GetEnvironmentVariable("STAFF_SECRET_KEY")));
    builder.Services.AddScoped<Application.Interfaces.Services.IStaffAuthService, Infrastructure.Services.StaffAuthService>();
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<Application.Interfaces.Services.IStaffAudit, WebApi.Security.StaffAudit>();

    // ── Gamification Services (Scoped) ──────────────────────────────────────
    builder.Services.AddScoped<IGamificationService, GamificationService>();
    builder.Services.AddScoped<ICheckinService, CheckinService>();
    builder.Services.AddScoped<IDollOwnershipService, DollOwnershipService>();

    // ── Internal Services (Singleton — stateless) ───────────────────────────
    builder.Services.AddSingleton<IGeolocationService, GeolocationService>();
    builder.Services.AddSingleton<ISecureRandomService, SecureRandomService>();
    builder.Services.AddSingleton<IStorageService, R2StorageService>();
    builder.Services.AddSingleton<Application.Interfaces.Services.IErrorLogWriter, Infrastructure.Services.ErrorLogWriter>();

    // ── V4-11: nén phản hồi (JSON) — giảm băng thông ra khỏi Cloud Run ──────
    builder.Services.AddResponseCompression(o =>
    {
        // EnableForHttps an toàn ở đây vì không có phản hồi nào trộn bí mật với dữ liệu khách nhập trong cùng body nén
        // (BREACH) — token nằm trong cookie, không trong body.
        o.EnableForHttps = true;
        o.Providers.Add<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProvider>();
        o.Providers.Add<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProvider>();
        // Giữ danh sách MIME mặc định (không có text/event-stream, audio/*, image/*, zip) — KHÔNG thêm event-stream.
    });
    builder.Services.Configure<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProviderOptions>(o => o.Level = System.IO.Compression.CompressionLevel.Fastest);
    builder.Services.Configure<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProviderOptions>(o => o.Level = System.IO.Compression.CompressionLevel.Fastest);

    // ── V3-21: sức khoẻ hệ thống ────────────────────────────────────────────
    builder.Services.AddSingleton<Infrastructure.Services.Health.IHealthCounter, Infrastructure.Services.Health.HealthCounterService>();
    builder.Services.AddSingleton(sp => Infrastructure.Services.Health.HealthExternalSettings.FromEnv(builder.Configuration["FrontendUrl"]));
    builder.Services.AddHttpClient("Health", c => c.Timeout = TimeSpan.FromSeconds(15));
    // Thứ tự = thứ tự đo; trang admin tự xếp mục đỏ/vàng lên đầu.
    builder.Services.AddScoped<Infrastructure.Services.Health.IHealthProbe, Infrastructure.Services.Health.NeonProbe>();
    builder.Services.AddScoped<Infrastructure.Services.Health.IHealthProbe, Infrastructure.Services.Health.CloudRunProbe>();
    builder.Services.AddScoped<Infrastructure.Services.Health.IHealthProbe, Infrastructure.Services.Health.CloudRunQuotaProbe>();
    builder.Services.AddScoped<Infrastructure.Services.Health.IHealthProbe, Infrastructure.Services.Health.R2Probe>();
    builder.Services.AddScoped<Infrastructure.Services.Health.IHealthProbe, Infrastructure.Services.Health.CloudflareProbe>();
    builder.Services.AddScoped<Infrastructure.Services.Health.IHealthProbe, Infrastructure.Services.Health.FrontendProbe>();
    builder.Services.AddScoped<Infrastructure.Services.Health.IHealthProbe, Infrastructure.Services.Health.MiniMaxProbe>();
    builder.Services.AddScoped<Infrastructure.Services.Health.IHealthProbe, Infrastructure.Services.Health.EmailProbe>();
    builder.Services.AddScoped<Infrastructure.Services.Health.IHealthProbe, Infrastructure.Services.Health.SecurityProbe>();
    builder.Services.AddScoped<Infrastructure.Services.Health.IHealthProbe, Infrastructure.Services.Health.JobsProbe>();
    builder.Services.AddScoped<Infrastructure.Services.Health.HealthSnapshotService>();

    // ── HTTP Clients ────────────────────────────────────────────────────────
    builder.Services.AddHttpClient<WebApi.Services.CommonsImageClient>(); // V3-11: nhập ảnh điểm đến từ Commons
    builder.Services.AddHttpClient("Groq", c =>
    {
        c.BaseAddress = new Uri("https://api.groq.com/openai/");
        c.Timeout = TimeSpan.FromSeconds(20);
    });

    builder.Services.AddHttpClient("MiniMaxTts", c =>
    {
        c.Timeout = TimeSpan.FromSeconds(30);
    });

    // ── Memory Cache ────────────────────────────────────────────────────────
    builder.Services.AddMemoryCache();

    // ── Forwarded Headers (đứng sau nginx / Cloudflare) ─────────────────────
    // X-Forwarded-For do CLIENT gửi được, nên chỉ tin khi request đến TỪ proxy
    // đã khai báo. Không khai báo proxy ⇒ không tin header ⇒ dùng IP TCP thật.
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

        // Mặc định KnownIPNetworks/KnownProxies chứa loopback. Xoá sạch rồi chỉ
        // thêm đúng những gì vận hành khai báo qua TRUSTED_PROXIES.
        // (.NET 10: KnownNetworks + HttpOverrides.IPNetwork đã obsolete — ASPDEPR005)
        options.KnownIPNetworks.Clear();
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
                        options.KnownIPNetworks.Add(new System.Net.IPNetwork(netIp, prefix));
                    else
                        Log.Warning("TRUSTED_PROXIES: ignoring invalid CIDR entry '{Entry}'", entry);
                }
                else if (System.Net.IPAddress.TryParse(entry, out var ip))
                {
                    options.KnownProxies.Add(ip);
                }
                else
                {
                    Log.Warning("TRUSTED_PROXIES: ignoring invalid IP entry '{Entry}'", entry);
                }
            }
        }

        var trustedCount = options.KnownProxies.Count + options.KnownIPNetworks.Count;
        if (trustedCount > 0)
        {
            Log.Information("ForwardedHeaders: trusting {Count} proxy entries", trustedCount);
        }
        else
        {
            // ⚠️ KHÔNG được để KnownProxies + KnownIPNetworks cùng rỗng mà vẫn bật
            // ForwardedHeaders: khi cả hai rỗng, ForwardedHeadersMiddleware BỎ QUA
            // bước kiểm tra proxy và tin MỌI X-Forwarded-For (đã xác minh ở TASK-08
            // bước 6.3). Không có proxy hợp lệ ⇒ tắt hẳn việc xử lý header.
            options.ForwardedHeaders = ForwardedHeaders.None;
            Log.Warning("TRUSTED_PROXIES is not set (or has no valid entry) — X-Forwarded-* headers are IGNORED and the raw TCP peer IP is used.");
        }

        options.ForwardLimit = 1; // chỉ bóc đúng 1 lớp proxy
    });

    // ── Rate Limiting (built-in, thread-safe) ───────────────────────────────
    // Thay cho RateLimitingMiddleware tự viết: bộ đếm cũ dùng read-modify-write
    // trên IMemoryCache nên mất count khi có request đồng thời.
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        // F-RATELIMIT-TEST: integration test dùng 1 IP cho cả collection ⇒ 5 phút/login
        // vượt rate-limit 5/phút ⇒ test flakey. Tắt QUA ENV chỉ các path auth/claim test hay đụng;
        // các test nghiệp vụ khác (vd RequestsTests.RateLimit_SixthRequestWithinTenMinutes) vẫn cần bật.
        var rateLimitDisabledPaths = (Environment.GetEnvironmentVariable("RATE_LIMIT_DISABLED") ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        options.OnRejected = async (context, ct) =>
        {
            var window = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
                ? (int)retryAfter.TotalSeconds
                : 60;

            context.HttpContext.Response.Headers["Retry-After"] = window.ToString();
            // V3-21: đếm số lần chặn 429 theo ngày cho trang Sức khoẻ hệ thống.
            await context.HttpContext.RequestServices.GetRequiredService<Infrastructure.Services.Health.IHealthCounter>().IncrementAsync("rate_limited", CancellationToken.None);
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

            // F-RATELIMIT-TEST: tắt cho path nằm trong RATE_LIMIT_DISABLED env (csv).
            if (rateLimitDisabledPaths.Contains(path))
                return RateLimitPartition.GetNoLimiter("disabled:" + path);

            // IP thật — sau UseForwardedHeaders, RemoteIpAddress đã là IP client
            // nếu (và chỉ nếu) request đến từ proxy đã khai báo trong TRUSTED_PROXIES.
            var ip = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            var traveler = ctx.Items["CurrentTraveler"] as Domain.Entities.Traveler;
            // F-019: khách đăng nhập (JWT) không có CurrentTraveler ⇒ dùng claim tid để vẫn phân vùng theo người.
            // JwtSecurityTokenHandler đổi tên "tid" thành claim tenantid khi đọc (giống BaseController).
            var tidClaim = ctx.User.FindFirst("tid")?.Value
                ?? ctx.User.FindFirst("http://schemas.microsoft.com/identity/claims/tenantid")?.Value;
            // V-033: traveler ẩn danh do AnonymousIdentityMiddleware cấp MỚI cho mỗi request
            // không cookie ⇒ phân vùng theo nó = mỗi request một bucket (bypass mọi luật).
            // Chỉ tin traveler đã đăng ký; còn lại rơi về IP.
            var travelerKey = tidClaim ?? (traveler?.IsRegistered == true ? traveler.Id.ToString() : null);

            // (prefix, theo IP?, limit, cửa sổ giây) — giữ nguyên bảng luật cũ
            (string Prefix, bool ByIp, int Limit, int Window)[] rules =
            [
                ("/api/v1/products/activate",        true,  5,   60),
                ("/api/v1/chat/message",             false, 20,  60),
                ("/api/v1/chat/stream",              false, 20,  60),  // V-033: FE chỉ dùng stream
                ("/api/v1/chat/accessory",           true,  30,  60),  // V-32.9h: per-IP 30 req/phút cho accessory tap UX
                // Giọng đọc theo câu: 1 câu trả lời ≈ 3–8 lượt TTS. Theo tài khoản (TTS bắt buộc đăng nhập), không theo IP:
                // cả đoàn khách chung wifi buổi demo chỉ 60/phút ⇒ ~10 câu trả lời/phút cho tất cả là mất giọng.
                ("/api/v1/chat/tts",                 false, 60,  60),
                ("/api/v1/me/avatar",                false, 10,  60),  // đổi/xoá ảnh đại diện
                ("/api/v1/checkins",                 false, 10,  60),
                ("/api/v1/vouchers/claim",           false, 5,   60),
                ("/api/v1/auth/login",               true,  5,   60),
                ("/api/v1/auth/refresh",             true,  30,  60),
                ("/api/v1/auth/profile",             false, 300, 60),
                ("/api/v1/auth/logout",              true,  30,  60),
                ("/api/v1/gamification/status",      false, 200, 60),
                ("/api/v1/gamification/checkpoints", false, 200, 60),
                ("/api/v1/admin/auth/login",         true,  5,   60),
                ("/api/v1/admin/auth/totp",          true,  10,  60),
                ("/api/v1/admin/auth/enroll",        true,  10,  60),
                ("/api/v1/client-logs",              true,  20,  60),
                ("/api/v1/me/dolls/claim",           false, 10,  60),
                ("/api/v1/requests",                 true,  5,   600),
                ("/api/v1/events",                   true,  60,  60),  // V3-19: beacon thống kê
                ("/api/v1/internal",                 true,  10,  60),  // V3-21: job snapshot
                // V3-22: các endpoint gửi email/tạo tài khoản — chặn spam đốt hạn mức email miễn phí.
                // 10/10 phút/IP vẫn đủ cho cả đoàn khách đăng ký chung wifi khách sạn.
                ("/api/v1/auth/register",            true,  10,  600),
                ("/api/v1/auth/forgot-password",     true,  5,   600),
                ("/api/v1/auth/resend-verification", true,  5,   600),
                // V4-15: thanh toán — theo tài khoản; webhook dùng mức mặc định.
                ("/api/v1/payments/paypal/orders",   false, 10,  60),
                ("/api/v1/payments/vietqr/orders",   false, 10,  60),
                ("/api/v1/payments/orders",          false, 60,  60),
            ];

            foreach (var rule in rules)
            {
                if (!path.StartsWith(rule.Prefix, StringComparison.OrdinalIgnoreCase))
                    continue;

                var limit = rule.Limit;

                // Người dùng đã đăng ký được chat nhiều hơn
                if ((rule.Prefix == "/api/v1/chat/message" || rule.Prefix == "/api/v1/chat/stream")
                    && (traveler?.IsRegistered == true || tidClaim != null))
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

    // ── FluentValidation ────────────────────────────────────────────────────
    builder.Services.AddFluentValidationAutoValidation();
    builder.Services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

    // ── MVC Controllers ─────────────────────────────────────────────────────
    builder.Services.AddControllers()
        .ConfigureApiBehaviorOptions(o =>
        {
            // V01: lỗi ModelState tự động → JSON shape mục A của 01-CONTRACTS.md.
            o.InvalidModelStateResponseFactory = ctx =>
            {
                var fields = ctx.ModelState
                    .Where(kv => kv.Value?.Errors.Count > 0)
                    .ToDictionary(
                        kv => kv.Key,
                        kv => kv.Value!.Errors.Select(e => e.ErrorMessage).ToArray());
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
        .AddJsonOptions(opts =>
        {
            opts.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
            opts.JsonSerializerOptions.WriteIndented = builder.Environment.IsDevelopment();
        });

    // ── Swagger / OpenAPI ───────────────────────────────────────────────────
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo { Title = "ViTale API", Version = "v1" });
    });

    // V04: chính sách ủy quyền nhân viên — scheme StaffSession duy nhất, JWT khách KHÔNG truy cập được admin.
    builder.Services.AddAuthorization(o =>
    {
        var s = WebApi.Security.StaffSessionAuthHandler.Scheme;
        o.AddPolicy(WebApi.Security.StaffPolicies.AnyStaff,
            p => p.AddAuthenticationSchemes(s).RequireAuthenticatedUser());
        o.AddPolicy(WebApi.Security.StaffPolicies.Admin,
            p => p.AddAuthenticationSchemes(s).RequireAuthenticatedUser().RequireRole("Admin"));
        o.AddPolicy(WebApi.Security.StaffPolicies.Manager,
            p => p.AddAuthenticationSchemes(s).RequireAuthenticatedUser().RequireRole("Manager"));
    });

    // ── CORS ────────────────────────────────────────────────────────────────
    var corsOrigins = (Environment.GetEnvironmentVariable("CORS_ORIGINS")
                       ?? builder.Configuration["CORS_ORIGINS"]
                       ?? "http://localhost:3000")
                      .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    builder.Services.AddCors(opts =>
    {
        opts.AddPolicy("ViTalePolicy", policy =>
        {
            policy.WithOrigins(corsOrigins)
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .WithExposedHeaders("X-Trace-Id")
                  .AllowCredentials();  // required for HTTP-Only cookie
        });
    });

    // F-040: thiếu OAuth client id/secret KHÔNG được làm sập request. Dùng "dummy"
    // cho cả null + chuỗi rỗng/whitespace thay vì chỉ null như code cũ.
    static string OrDummy(string? v) => string.IsNullOrWhiteSpace(v) ? "dummy" : v;

    // ── Authentication & Authorization ─────────────────────────────────────────
    var oauthUnderApi = string.Equals(builder.Configuration["OAUTH_CALLBACK_UNDER_API"], "true", StringComparison.OrdinalIgnoreCase);
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
        options.DefaultSignInScheme = Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        // C-3: Only disable HTTPS requirement in Development (never in Staging/Production).
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.SaveToken = true;
        options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(builder.Configuration["JWT_SECRET"] ?? Environment.GetEnvironmentVariable("JWT_SECRET") ?? throw new InvalidOperationException("JWT_SECRET missing"))),
            ValidateIssuer = true,
            ValidIssuer = "vitale.vn",
            ValidateAudience = true,
            ValidAudience = "app.vitale.vn",
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                // Prefer Authorization header; fallback to vitale_jwt cookie
                if (string.IsNullOrEmpty(ctx.Token) && ctx.Request.Cookies.TryGetValue("vitale_jwt", out var cookieToken))
                {
                    ctx.Token = cookieToken;
                }
                return Task.CompletedTask;
            }
        };
    })
    .AddCookie()
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, WebApi.Security.StaffSessionAuthHandler>(
        WebApi.Security.StaffSessionAuthHandler.Scheme, _ => { })
    .AddGoogle(options =>
    {
        options.ClientId = OrDummy(builder.Configuration["OAUTH_GOOGLE_CLIENT_ID"] ?? Environment.GetEnvironmentVariable("OAUTH_GOOGLE_CLIENT_ID"));
        options.ClientSecret = OrDummy(builder.Configuration["OAUTH_GOOGLE_CLIENT_SECRET"] ?? Environment.GetEnvironmentVariable("OAUTH_GOOGLE_CLIENT_SECRET"));
        options.AccessDeniedPath = "/api/v1/auth/access-denied";
        // V3-04: sau proxy chỉ /api/v1/* tới backend ⇒ callback phải nằm dưới /api/v1 (thêm redirect URI mới ở Google Console TRƯỚC khi bật).
        if (oauthUnderApi) options.CallbackPath = "/api/v1/auth/signin-google";
        options.ClaimActions.MapJsonKey(System.Security.Claims.ClaimTypes.Name, "name");
        // V4-02: email chưa xác minh với Google ⇒ không được gắn vào tài khoản có sẵn theo email.
        options.ClaimActions.MapJsonKey("email_verified", "email_verified");
        options.Events.OnRemoteFailure = ctx =>
        {
            // C-4: Read frontend URL from config instead of hardcoding localhost.
            var frontendUrl = builder.Configuration["FrontendUrl"]?.TrimEnd('/') ?? "http://localhost:3000";
            ctx.Response.Redirect($"{frontendUrl}/auth/callback?error=remote_failure");
            ctx.HandleResponse();
            return Task.CompletedTask;
        };
    })
    .AddFacebook(options =>
    {
        options.AppId = OrDummy(builder.Configuration["OAUTH_FACEBOOK_APP_ID"] ?? Environment.GetEnvironmentVariable("OAUTH_FACEBOOK_APP_ID"));
        options.AppSecret = OrDummy(builder.Configuration["OAUTH_FACEBOOK_APP_SECRET"] ?? Environment.GetEnvironmentVariable("OAUTH_FACEBOOK_APP_SECRET"));
        options.AccessDeniedPath = "/api/v1/auth/access-denied";
        if (oauthUnderApi) options.CallbackPath = "/api/v1/auth/signin-facebook";
        options.Fields.Add("name");
        options.ClaimActions.MapJsonKey(System.Security.Claims.ClaimTypes.Name, "name");
        options.Events.OnRemoteFailure = ctx =>
        {
            // C-4: Read frontend URL from config instead of hardcoding localhost.
            var frontendUrl = builder.Configuration["FrontendUrl"]?.TrimEnd('/') ?? "http://localhost:3000";
            ctx.Response.Redirect($"{frontendUrl}/auth/callback?error=remote_failure");
            ctx.HandleResponse();
            return Task.CompletedTask;
        };
    });

    // ──────────────────────────────────────────────────────────────────────
    var app = builder.Build();

    // ── Database migration ──────────────────────────────────────────────────
    // Migration KHÔNG chạy lúc khởi động ở Production: nhiều instance cùng
    // khởi động sẽ đua nhau chạy DDL và khoá bảng. Ở prod, migration là một
    // bước RIÊNG trong CI/CD (xem scripts/migrate.ps1 và scripts/migrate.sh).
    //
    // Bật bằng cờ:
    //   RUN_MIGRATIONS_ON_STARTUP=true   → chạy migrate + seed rồi mới phục vụ
    //   RUN_MIGRATIONS_ON_STARTUP=false  → chỉ KIỂM TRA, thiếu migration thì dừng
    //   (không đặt)                      → true ở Development, false ở nơi khác
    var runMigrationsRaw = Environment.GetEnvironmentVariable("RUN_MIGRATIONS_ON_STARTUP");
    var runMigrations = string.IsNullOrWhiteSpace(runMigrationsRaw)
        ? app.Environment.IsDevelopment()
        : string.Equals(runMigrationsRaw, "true", StringComparison.OrdinalIgnoreCase);

    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (runMigrations)
        {
            Log.Information("RUN_MIGRATIONS_ON_STARTUP is enabled — applying EF Core migrations...");
            await db.Database.MigrateAsync();
            Log.Information("Migrations complete. Running seed data...");
            await DatabaseSeeder.SeedAsync(db, app.Environment.IsDevelopment());
            Log.Information("Seed complete.");
        }
        else
        {
            // Fail fast: thà không khởi động còn hơn chạy code mới trên schema cũ.
            var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
            if (pending.Count > 0)
            {
                Log.Fatal(
                    "Database schema is out of date. {Count} migration(s) pending: {Pending}. " +
                    "Run the migration job before starting the API.",
                    pending.Count, string.Join(", ", pending));
                throw new InvalidOperationException(
                    $"Pending EF Core migrations: {string.Join(", ", pending)}");
            }
            Log.Information("Database schema is up to date ({Applied} migrations applied).",
                (await db.Database.GetAppliedMigrationsAsync()).Count());
        }
    }

    // ── Middleware Pipeline (order matters!) ─────────────────────────────────
    // 0. Forwarded headers PHẢI đứng đầu — mọi thứ phía sau mới thấy IP client đúng
    app.UseForwardedHeaders();

    // 0b. V3-03 (FINDINGS V3-001): Cloud Run không có dải IP proxy cố định cho TRUSTED_PROXIES ⇒ lấy IP khách
    // từ X-Forwarded-For do GFE nối thêm. Bật mặc định khi có K_SERVICE (Cloud Run tự đặt); tắt bằng
    // CLOUD_RUN_TRUST_LAST_XFF=false. CLOUD_RUN_XFF_HOPS = vị trí tính từ cuối (mặc định 1) — chỉnh nếu
    // kiểm thật thấy IP khách nằm chỗ khác (docs/v3/V3-03-HUONG-DAN-CLOUD-RUN.md).
    var xffFlag = app.Configuration["CLOUD_RUN_TRUST_LAST_XFF"];
    var trustCloudRunXff = string.IsNullOrWhiteSpace(xffFlag)
        ? !string.IsNullOrWhiteSpace(app.Configuration["K_SERVICE"])
        : xffFlag.Equals("true", StringComparison.OrdinalIgnoreCase);
    if (trustCloudRunXff && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TRUSTED_PROXIES")))
    {
        var hops = int.TryParse(app.Configuration["CLOUD_RUN_XFF_HOPS"], out var h) && h >= 1 ? h : 1;
        Log.Information("Cloud Run: client IP = X-Forwarded-For element #{Hops} from the end", hops);
        app.Use((ctx, next) =>
        {
            if (WebApi.Security.CloudRunClientIp.TryPick(ctx.Request.Headers["X-Forwarded-For"], hops, out var ip))
                ctx.Connection.RemoteIpAddress = ip;
            return next();
        });
    }

    // 0c. V3-04: request từ proxy Cloudflare (Pages Function) mang X-ViTale-Proxy = bí mật chung.
    //  - Hợp lệ ⇒ IP khách = X-Real-IP (CF-Connecting-IP), Host = X-Forwarded-Host (OAuth redirect_uri đúng domain), scheme https.
    //  - REQUIRE_PROXY_SECRET=true mà không hợp lệ ⇒ 403 PROXY_REQUIRED (trừ /health cho uptime check).
    var proxySecrets = WebApi.Security.ProxySecret.Parse(app.Configuration["PROXY_SHARED_SECRETS"]);
    var requireProxy = string.Equals(app.Configuration["REQUIRE_PROXY_SECRET"], "true", StringComparison.OrdinalIgnoreCase);
    if (requireProxy && proxySecrets.Length == 0)
        Log.Warning("REQUIRE_PROXY_SECRET=true but PROXY_SHARED_SECRETS is empty — every request except /health is rejected.");
    if (proxySecrets.Length > 0 || requireProxy)
    {
        app.Use(async (ctx, next) =>
        {
            if (WebApi.Security.ProxySecret.Matches(ctx.Request.Headers[WebApi.Security.ProxySecret.Header], proxySecrets))
            {
                if (System.Net.IPAddress.TryParse(ctx.Request.Headers["X-Real-IP"].ToString(), out var realIp))
                    ctx.Connection.RemoteIpAddress = realIp;
                var fwdHost = ctx.Request.Headers["X-Forwarded-Host"].ToString();
                if (fwdHost.Length > 0) ctx.Request.Host = new HostString(fwdHost);
                ctx.Request.Scheme = "https";
            }
            else if (requireProxy && !ctx.Request.Path.Equals("/health", StringComparison.OrdinalIgnoreCase))
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                await ctx.Response.WriteAsJsonAsync(new
                {
                    errorCode = "PROXY_REQUIRED",
                    message = "Requests must come through the official site.",
                    traceId = WebApi.Middleware.TraceIds.Current(ctx),
                });
                return;
            }
            await next();
        });
    }

    // Cloud Run luôn terminate TLS; container chỉ thấy http → OAuth tạo redirect_uri http:// bị Google từ chối.
    // Bật FORCE_HTTPS_SCHEME=true trên Cloud Run. ponytail: thay bằng TRUSTED_PROXIES khi có dải IP proxy cố định (TASK-V32).
    if (Environment.GetEnvironmentVariable("FORCE_HTTPS_SCHEME") == "true")
        app.Use((ctx, next) => { ctx.Request.Scheme = "https"; return next(); });

    // V4-11: nén bọc mọi phản hồi phía sau (kể cả lỗi).
    app.UseResponseCompression();

    // 1. Push TraceId vào Serilog LogContext cho mọi log trong request này.
    app.Use(async (ctx, next) =>
    {
        using (Serilog.Context.LogContext.PushProperty("TraceId", WebApi.Middleware.TraceIds.Current(ctx)))
            await next();
    });

    // 1b. Serilog request logging — BỌC NGOÀI exception handling (V3-22): đặt bên trong thì AppException 401/429
    // bị ghi thành "ERR responded 500" kèm stack trace dù khách nhận đúng mã.
    app.UseSerilogRequestLogging(opts =>
    {
        opts.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000}ms";
    });

    // 2. Exception handling — bắt mọi thứ bên dưới
    app.UseMiddleware<ExceptionHandlingMiddleware>();

    // 3. CORS before auth
    app.UseCors("ViTalePolicy");

    // 4. Security headers
    app.Use(async (ctx, next) =>
    {
        ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
        ctx.Response.Headers["X-Frame-Options"] = "DENY";
        // V4-25: API chỉ trả JSON / âm thanh — không cần quyền trình duyệt nào. Bỏ X-XSS-Protection (trình duyệt đã bỏ, từng gây rò rỉ).
        ctx.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        ctx.Response.Headers["X-Trace-Id"] = WebApi.Middleware.TraceIds.Current(ctx);
        // V4-08: HSTS 1 ngày (nâng 1 năm sau 7 ngày ổn định). Không includeSubDomains / preload.
        if (!app.Environment.IsDevelopment())
            ctx.Response.Headers["Strict-Transport-Security"] = "max-age=86400";
        await next();
    });

    // 4b. V04: CSRF — mọi request KHÔNG PHẢI GET/HEAD/OPTIONS tới /api/v1/admin/* phải
    // có header X-ViTale-Staff: 1 (thiếu ⇒ 403 CSRF_HEADER_MISSING). Cookie HttpOnly không
    // đủ — attacker có thể gọi từ trang khác.
    app.Use(async (ctx, next) =>
    {
        var m = ctx.Request.Method;
        if (ctx.Request.Path.StartsWithSegments("/api/v1/admin")
            && !Microsoft.AspNetCore.Http.HttpMethods.IsGet(m)
            && !Microsoft.AspNetCore.Http.HttpMethods.IsHead(m)
            && !Microsoft.AspNetCore.Http.HttpMethods.IsOptions(m)
            && ctx.Request.Headers["X-ViTale-Staff"] != "1")
        {
            ctx.Response.StatusCode = 403;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.WriteAsJsonAsync(new
            {
                errorCode = "CSRF_HEADER_MISSING",
                error = "Missing X-ViTale-Staff header.",
                traceId = WebApi.Middleware.TraceIds.Current(ctx),
                timestamp = DateTime.UtcNow.ToString("o")
            });
            return;
        }
        await next();
    });

    // 5. Anonymous identity — tạo cookie vitale_session và gán CurrentTraveler.
    //    PHẢI đứng TRƯỚC rate limiter vì limiter phân vùng theo traveler.
    app.UseMiddleware<AnonymousIdentityMiddleware>();

    // 6. Rate limiting (built-in, thread-safe). F-019: xác thực TRƯỚC limiter để phân vùng theo tid.
    app.UseAuthentication();
    app.UseRateLimiter();
    // V4-23: đọc traveler của JWT 1 lần/request (sau limiter ⇒ request bị 429 không tốn truy vấn).
    app.UseMiddleware<CurrentTravelerMiddleware>();

    // 7. Swagger in dev
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "ViTale API v1"));
    }

    app.UseAuthorization();

    app.MapControllers();

    Log.Information("ViTale API started on {Urls}", app.Urls);
    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "ViTale API terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

// ── Helpers ────────────────────────────────────────────────────────────────
static void RequireEnvVar(string name)
{
    var value = Environment.GetEnvironmentVariable(name);
    if (string.IsNullOrWhiteSpace(value))
    {
        Log.Fatal("Missing required environment variable: {VarName}", name);
        throw new InvalidOperationException($"Missing required environment variable: {name}");
    }
}

// Required for WebApplicationFactory in integration tests
public partial class Program
{
    /// <summary>
    /// Chuỗi kết nối dạng URI (postgres://user:pass@host/db) ⇒ dạng key=value của Npgsql; chuỗi key=value giữ nguyên.
    /// V4-24 (L9): mặc định <c>SslMode.Require</c>; máy dev nội bộ (localhost, 127.0.0.1, ::1, tên container không có dấu chấm
    /// như <c>db</c>, <c>vitale_db</c>) ⇒ <c>Prefer</c> như cũ; <c>?sslmode=disable|require</c> trong URI vẫn ghi đè.
    /// </summary>
    public static string NormalizePostgresConnectionString(string connectionString)
    {
        var trimmed = connectionString.Trim().Trim('"', '\'');
        if (trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var uri = new Uri(trimmed);
                var userInfo = uri.UserInfo.Split(':');
                var user = userInfo.Length > 0 ? Uri.UnescapeDataString(userInfo[0]) : "";
                var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "";
                var host = uri.Host;
                var port = uri.Port > 0 ? uri.Port : 5432;
                var database = uri.AbsolutePath.TrimStart('/');

                var npgBuilder = new Npgsql.NpgsqlConnectionStringBuilder
                {
                    Host = host,
                    Port = port,
                    Database = database,
                    Username = user,
                    Password = password,
                    SslMode = IsLocalDbHost(host) ? Npgsql.SslMode.Prefer : Npgsql.SslMode.Require,
                };

                if (uri.Query.Contains("sslmode=disable", StringComparison.OrdinalIgnoreCase))
                    npgBuilder.SslMode = Npgsql.SslMode.Disable;
                else if (uri.Query.Contains("sslmode=require", StringComparison.OrdinalIgnoreCase))
                    npgBuilder.SslMode = Npgsql.SslMode.Require;

                return npgBuilder.ConnectionString;
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Failed to parse connection string as URI, falling back to raw string");
            }
        }
        return trimmed;
    }

    private static bool IsLocalDbHost(string host) =>
        host is "localhost" or "127.0.0.1" or "::1" or "[::1]" || (!host.Contains('.') && !host.Contains(':'));
}
