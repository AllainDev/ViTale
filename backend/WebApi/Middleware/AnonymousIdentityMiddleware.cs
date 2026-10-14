using Application.Interfaces.Repositories;

namespace WebApi.Middleware;

/// <summary>
/// Anonymous Identity Middleware (V4-06: chỉ ĐỌC, không tạo traveler):
/// - Không JWT + cookie vitale_session trỏ traveler ẩn danh hợp lệ ⇒ gắn vào HttpContext.Items["CurrentTraveler"]
///   và làm mới cookie.
/// - Không có / cookie sai ⇒ không làm gì. Traveler ẩn danh mới chỉ được tạo khi controller thật sự cần
///   (<see cref="Controllers.BaseController"/>.CurrentTraveler) — trước đây MỌI request không cookie
///   (kể cả 404, 429, bot) đều sinh 1 dòng travelers.
/// </summary>
public class AnonymousIdentityMiddleware
{
    private const string CookieName = "vitale_session";

    private readonly RequestDelegate _next;
    private readonly ILogger<AnonymousIdentityMiddleware> _logger;

    public AnonymousIdentityMiddleware(RequestDelegate next, ILogger<AnonymousIdentityMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ITravelerRepository travelerRepo)
    {
        // Skip for specific infrastructure paths
        var path = context.Request.Path.Value ?? "";
        if (path.StartsWith("/health", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        // Clean up invalid 'Bearer null' or 'Bearer undefined' headers if sent by client
        if (context.Request.Headers.TryGetValue("Authorization", out var authVal))
        {
            var str = authVal.ToString().Trim();
            if (str.Equals("Bearer null", StringComparison.OrdinalIgnoreCase) ||
                str.Equals("Bearer undefined", StringComparison.OrdinalIgnoreCase) ||
                str.Equals("Bearer", StringComparison.OrdinalIgnoreCase))
            {
                context.Request.Headers.Remove("Authorization");
            }
        }

        // Cookie chỉ dùng khi không có JWT (JWT hết hạn ⇒ 401 để FE tự refresh, không thành khách ẩn danh).
        if (!HasJwt(context) && context.Request.Cookies.TryGetValue(CookieName, out var cookieValue)
            && !string.IsNullOrWhiteSpace(cookieValue))
        {
            var traveler = Guid.TryParse(cookieValue, out var travelerId)
                ? await travelerRepo.GetByIdAsync(travelerId, context.RequestAborted)
                : null;

            if (traveler is { IsAnonymous: true })
            {
                context.Items["CurrentTraveler"] = traveler;
                WriteSessionCookie(context, traveler.Id); // làm mới hạn cookie mỗi request
            }
            else
            {
                _logger.LogWarning("Invalid or non-anonymous vitale_session cookie value, ignored");
            }
        }

        await _next(context);
    }

    /// <summary>Request có gửi JWT (header Bearer hoặc cookie vitale_jwt) — dù còn hạn hay không.</summary>
    internal static bool HasJwt(HttpContext context)
    {
        var hasValidAuthHeader = context.Request.Headers.ContainsKey("Authorization")
            && context.Request.Headers["Authorization"].ToString().StartsWith("Bearer ", StringComparison.Ordinal);

        var hasJwtCookie = context.Request.Cookies.TryGetValue("vitale_jwt", out var jwtCookie)
            && !string.IsNullOrWhiteSpace(jwtCookie)
            && !jwtCookie.Equals("null", StringComparison.OrdinalIgnoreCase);

        return hasValidAuthHeader || hasJwtCookie;
    }

    /// <summary>Đặt / làm mới cookie phiên ẩn danh (30 ngày).</summary>
    internal static void WriteSessionCookie(HttpContext context, Guid travelerId)
    {
        var cookieDomain = Environment.GetEnvironmentVariable("COOKIE_DOMAIN") ?? "localhost";
        var isSecure = !cookieDomain.Contains("localhost", StringComparison.OrdinalIgnoreCase);

        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = isSecure,
            // Cross-site: SameSite=None (yeu cau Secure=true). Local: Lax (HTTP ok).
            SameSite = isSecure ? SameSiteMode.None : SameSiteMode.Lax,
            MaxAge = TimeSpan.FromDays(30),
            Path = "/"
        };

        if (!cookieDomain.Equals("localhost", StringComparison.OrdinalIgnoreCase))
        {
            cookieOptions.Domain = cookieDomain;
        }

        context.Response.Cookies.Append(CookieName, travelerId.ToString(), cookieOptions);
    }
}

