using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Domain.Exceptions;

namespace WebApi.Middleware;

/// <summary>
/// Global exception handler — catches all unhandled exceptions and returns
/// structured JSON responses. Never leaks internal details to the client.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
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
                $"Rate limit exceeded, please try again in {ex.RetryAfterSeconds} seconds");
        }
        catch (QuotaExceededException ex)
        {
            // Plan 1 / final review Critical #1: QuotaExceededException must map to 429
            // with the structured fields the frontend's QuotaExhaustedModal expects.
            await WriteQuotaErrorAsync(context, ex);
        }
        catch (AiServiceException ex)
        {
            _logger.LogError(ex, "AI service error on {Method} {Path}",
                context.Request.Method, context.Request.Path);
            await WriteErrorAsync(context, 503, "AI_SERVICE_UNAVAILABLE",
                "AI service temporarily unavailable");
        }
        catch (Exception ex)
        {
            var traceId = Activity.Current?.Id ?? context.TraceIdentifier;
            _logger.LogError(ex,
                "Unhandled exception for {Method} {Path} | TraceId={TraceId} | Type={ExType} | Message={ExMsg}",
                context.Request.Method, context.Request.Path, traceId,
                ex.GetType().FullName, ex.Message);

            await WriteErrorAsync(context, 500, "INTERNAL_ERROR",
                "An unexpected error occurred. Please try again later.");
        }
    }

    private static async Task WriteErrorAsync(HttpContext ctx, int status, string code, string message)
    {
        if (ctx.Response.HasStarted) return;

        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "application/json";

        var body = new
        {
            error = message,
            errorCode = code,
            timestamp = DateTime.UtcNow.ToString("o"),
            traceId = Activity.Current?.Id ?? ctx.TraceIdentifier
        };

        await ctx.Response.WriteAsJsonAsync(body);
    }

    private static async Task WriteQuotaErrorAsync(HttpContext ctx, QuotaExceededException ex)
    {
        if (ctx.Response.HasStarted) return;

        ctx.Response.StatusCode = 429;
        ctx.Response.ContentType = "application/json";

        // Body shape must match what ChatController.SendMessageStream writes inline
        // (see SPEC §QuotaExceededException → 429 JSON body).
        var body = new
        {
            errorCode = "QUOTA_EXCEEDED",
            error = "Chat quota exceeded",
            message = ex.Message,
            used = ex.Used,
            limit = ex.Limit,
            windowResetsAt = ex.WindowResetsAt,
            isPremiumEligible = ex.IsPremiumEligible,
            upgradeUrl = "/subscription/upgrade",
            timestamp = DateTime.UtcNow.ToString("o"),
            traceId = Activity.Current?.Id ?? ctx.TraceIdentifier
        };

        await ctx.Response.WriteAsJsonAsync(body);
    }
}
