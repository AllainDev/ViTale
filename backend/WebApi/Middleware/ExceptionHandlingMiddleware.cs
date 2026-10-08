using System.Diagnostics;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Exceptions;

namespace WebApi.Middleware;

/// <summary>
/// Bắt mọi exception trong pipeline, trả JSON đúng shape mục A của 01-CONTRACTS.md
/// (errorCode / error / traceId / timestamp / details). Mọi lỗi 5xx được ghi
/// vào <c>app_error_logs</c> qua <see cref="IErrorLogWriter"/>.
/// <para>
/// N-13 — DEBUG_EXCEPTIONS chỉ có tác dụng ở Development.
/// </para>
/// </summary>
public class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IErrorLogWriter _writer;
    private readonly IHostEnvironment _env;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IErrorLogWriter writer,
        IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _writer = writer;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (QuotaExceededException ex)
        {
            // V-XXX fix-admin-baseline: Plan 1 / Final review Critical #1 — body phải
            // có used/limit/isPremiumEligible/upgradeUrl/windowResetsAt ở TOP LEVEL
            // (frontend QuotaExhaustedModal đọc trực tiếp, không vào details.*).
            if (context.Response.HasStarted) return;
            context.Response.StatusCode = ex.Status;
            context.Response.ContentType = "application/json";
            var body = new
            {
                errorCode = ex.Code,
                message = ex.Message,
                traceId = TraceIds.Current(context),
                timestamp = DateTime.UtcNow.ToString("o"),
                used = ex.Used,
                limit = ex.Limit,
                isPremiumEligible = ex.IsPremiumEligible,
                upgradeUrl = "/subscription/upgrade",
                windowResetsAt = ex.WindowResetsAt,
            };
            await context.Response.WriteAsJsonAsync(body, JsonOptions);
        }
        catch (AppException ex)
        {
            await WriteAppExceptionAsync(context, ex);
        }
        catch (ValidationException ex)
        {
            await WriteErrorAsync(context, 400, "VALIDATION_ERROR", ex.Message);
        }
        catch (NotFoundException ex)
        {
            await WriteErrorAsync(context, 404, "NOT_FOUND", ex.Message);
        }
        catch (ConflictException ex)
        {
            await WriteErrorAsync(context, 409, "CONFLICT", ex.Message);
        }
        catch (UnauthorizedException ex)
        {
            await WriteErrorAsync(context, 401, "UNAUTHORIZED", ex.Message);
        }
        catch (RateLimitExceededException ex)
        {
            context.Response.Headers["Retry-After"] = ex.RetryAfterSeconds.ToString();
            await WriteErrorAsync(context, 429, "RATE_LIMIT_EXCEEDED",
                $"Rate limit exceeded, please try again in {ex.RetryAfterSeconds} seconds",
                details: new { retryAfterSeconds = ex.RetryAfterSeconds });
        }
        catch (AiServiceException ex)
        {
            _logger.LogError(ex, "AI service error on {Method} {Path}",
                context.Request.Method, context.Request.Path);
            // 503 — ghi DB để Admin nhìn được nhật ký lỗi AI.
            await PersistAsync(context, 503, "AI_SERVICE_UNAVAILABLE", ex);
            await WriteErrorAsync(context, 503, "AI_SERVICE_UNAVAILABLE",
                "AI service temporarily unavailable");
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Client huỷ request — không phải lỗi của server, không ghi DB.
            return;
        }
        catch (Exception ex)
        {
            await WriteUnhandledAsync(context, ex);
        }
    }

    private async Task WriteAppExceptionAsync(HttpContext ctx, AppException ex)
    {
        if (ex.Status >= 500)
        {
            _logger.LogError(ex,
                "AppException {Code} on {Method} {Path} | TraceId={TraceId}",
                ex.Code, ctx.Request.Method, ctx.Request.Path, TraceIds.Current(ctx));
            await PersistAsync(ctx, ex.Status, ex.Code, ex);
        }
        await WriteErrorAsync(ctx, ex.Status, ex.Code, ex.Message, details: ex.Details);
    }

    private async Task WriteUnhandledAsync(HttpContext ctx, Exception ex)
    {
        var traceId = TraceIds.Current(ctx);
        _logger.LogError(ex,
            "Unhandled exception for {Method} {Path} | TraceId={TraceId} | Type={ExType} | Message={ExMsg}",
            ctx.Request.Method, ctx.Request.Path, traceId,
            ex.GetType().FullName, ex.Message);

        await PersistAsync(ctx, 500, "INTERNAL_ERROR", ex);

        var msg = "An unexpected error occurred. Please try again later.";
        // N-13: chỉ lộ chi tiết khi đang ở Development.
        if (_env.IsDevelopment() &&
            string.Equals(Environment.GetEnvironmentVariable("DEBUG_EXCEPTIONS"), "true", StringComparison.OrdinalIgnoreCase))
        {
            var inner = ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? "(no inner)";
            msg = $"[DEBUG] {ex.GetType().Name}: {ex.Message} | Inner: {inner}";
        }

        await WriteErrorAsync(ctx, 500, "INTERNAL_ERROR", msg);
    }

    private Task PersistAsync(HttpContext ctx, int status, string code, Exception ex) =>
        _writer.WriteAsync(AppErrorLog.Create(
            traceId: TraceIds.Current(ctx),
            source: "server",
            level: status >= 500 ? "Error" : "Warning",
            message: ex.Message,
            method: ctx.Request.Method,
            path: ctx.Request.Path.Value,
            statusCode: status,
            errorCode: code,
            exceptionType: ex.GetType().FullName,
            stack: ex.ToString(),
            actor: ResolveActor(ctx),
            userAgent: ctx.Request.Headers.UserAgent.ToString()));

    private static string? ResolveActor(HttpContext ctx)
    {
        var staffId = ctx.User.FindFirst("sid_staff")?.Value;
        if (staffId is not null) return $"staff:{staffId}";
        var tid = ctx.User.FindFirst("tid")?.Value;
        if (tid is not null) return $"traveler:{tid}";
        return (ctx.Items["CurrentTraveler"] as Domain.Entities.Traveler) is { } t
            ? $"traveler:{t.Id}"
            : null;
    }

    private static async Task WriteErrorAsync(
        HttpContext ctx,
        int status,
        string code,
        string message,
        object? details = null)
    {
        if (ctx.Response.HasStarted) return;

        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "application/json";

        var body = new
        {
            errorCode = code,
            message = message,
            traceId = TraceIds.Current(ctx),
            timestamp = DateTime.UtcNow.ToString("o"),
            details
        };

        await ctx.Response.WriteAsJsonAsync(body, JsonOptions);
    }
}