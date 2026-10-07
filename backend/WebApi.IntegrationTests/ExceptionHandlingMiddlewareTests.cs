using System.Text.Json;
using Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using WebApi.Middleware;

namespace WebApi.IntegrationTests;

/// <summary>
/// Plan 1 / Final review Critical #1 — QuotaExceededException must map to HTTP 429
/// with the structured fields the frontend's QuotaExhaustedModal expects.
/// </summary>
public class ExceptionHandlingMiddlewareTests
{
    [Fact]
    public async Task QuotaExceededException_Returns429_WithStructuredBody()
    {
        var middleware = new ExceptionHandlingMiddleware(
            next: _ => throw new QuotaExceededException(
                used: 10, limit: 10,
                windowResetsAt: new DateTime(2026, 10, 8, 8, 0, 0, DateTimeKind.Utc),
                isPremiumEligible: true),
            logger: NullLogger<ExceptionHandlingMiddleware>.Instance);

        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(429);

        ctx.Response.Body.Position = 0;
        var json = JsonDocument.Parse(await new StreamReader(ctx.Response.Body).ReadToEndAsync());

        json.RootElement.GetProperty("errorCode").GetString().Should().Be("QUOTA_EXCEEDED");
        json.RootElement.GetProperty("used").GetInt32().Should().Be(10);
        json.RootElement.GetProperty("limit").GetInt32().Should().Be(10);
        json.RootElement.GetProperty("isPremiumEligible").GetBoolean().Should().BeTrue();
        json.RootElement.GetProperty("upgradeUrl").GetString().Should().Be("/subscription/upgrade");
        json.RootElement.GetProperty("windowResetsAt").ValueKind.Should().NotBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task QuotaExceededException_AnonymousUser_IsPremiumEligibleFalse()
    {
        var middleware = new ExceptionHandlingMiddleware(
            next: _ => throw new QuotaExceededException(
                used: 3, limit: 3,
                windowResetsAt: null,
                isPremiumEligible: false),
            logger: NullLogger<ExceptionHandlingMiddleware>.Instance);

        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(429);
        ctx.Response.Body.Position = 0;
        var json = JsonDocument.Parse(await new StreamReader(ctx.Response.Body).ReadToEndAsync());
        json.RootElement.GetProperty("isPremiumEligible").GetBoolean().Should().BeFalse();
    }
}