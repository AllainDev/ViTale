using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Exceptions;
using Infrastructure.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using WebApi.Middleware;

namespace WebApi.IntegrationTests;

/// <summary>
/// V01 — chuẩn hoá lỗi (mục A 01-CONTRACTS), ghi nhật ký lỗi vào DB, dọn định kỳ.
/// </summary>
[Collection("api")]
public class ErrorLoggingTests
{
    private readonly ViTaleApiFactory _factory;
    public ErrorLoggingTests(ViTaleApiFactory factory) => _factory = factory;

    [Fact]
    public async Task ValidationError_HasStandardShape()
    {
        var client = _factory.CreateClient();
        // body rỗng cho POST /auth/register → ModelState invalid → 400 + shape chuẩn.
        // (Đề bài V00 nói /auth/login nhưng rate limit 5/min/IP khiến test gây hồi quy
        // cho AuthFlowTests; /auth/register cùng shape nhưng default 5000/min.)
        var res = await client.PostAsJsonAsync("/api/v1/auth/register", new { });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("errorCode").GetString().Should().Be("VALIDATION_ERROR");
        json.RootElement.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();
        json.RootElement.GetProperty("timestamp").GetString().Should().NotBeNullOrWhiteSpace();
        json.RootElement.GetProperty("details").GetProperty("fields").ValueKind.Should().NotBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task ClientLog_IsPersisted_WithoutQueryOrHash()
    {
        var client = _factory.CreateClient();
        var msg = $"boom-{Guid.NewGuid()}";
        var res = await client.PostAsJsonAsync("/api/v1/client-logs", new
        {
            level = "error",
            message = msg,
            url = "https://example.com/scan?a=1#t=VID-SECRET-TOKEN"
        });
        res.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var entry = await _factory.WithDbAsync<AppErrorLog?>(async db =>
            await db.AppErrorLogs.SingleOrDefaultAsync(x => x.Message == msg));
        entry.Should().NotBeNull();
        entry!.Source.Should().Be("client");
        entry.Path.Should().Be("/scan");                     // bỏ query + hash
        entry.Path.Should().NotContain("VID-SECRET-TOKEN");   // bảo mật
    }

    [Fact]
    public async Task ClientLog_RejectsBadLevel()
    {
        var client = _factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/v1/client-logs", new
        {
            level = "info",  // không hợp lệ — chỉ "error"|"warning"
            message = "x",
            url = "https://example.com/x"
        });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var json = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("errorCode").GetString().Should().Be("VALIDATION_ERROR");
    }

    [Fact]
    public async Task UnhandledException_Returns500_AndIsLogged()
    {
        var writer = new CapturingWriter();
        var mw = new ExceptionHandlingMiddleware(
            _ => throw new InvalidOperationException("secret detail"),
            NullLogger<ExceptionHandlingMiddleware>.Instance,
            writer,
            new HostingEnv(true));   // Development ⇒ debug message có thể bật, nhưng KHÔNG bật ở đây

        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();

        await mw.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(500);

        ctx.Response.Body.Position = 0;
        var body = await new StreamReader(ctx.Response.Body).ReadToEndAsync();
        body.Should().Contain("\"errorCode\":\"INTERNAL_ERROR\"");
        body.Should().NotContain("secret detail");             // KHÔNG lộ exception message
        body.Should().NotContain("InvalidOperationException"); // không tên class

        writer.Entries.Should().ContainSingle(e =>
            e.StatusCode == 500
            && e.ErrorCode == "INTERNAL_ERROR"
            && e.Message == "secret detail"
            && e.Source == "server");
    }

    [Fact]
    public async Task OversizedBody_Returns413_AndIsNotLogged()
    {
        // V3-22: Kestrel ném BadHttpRequestException(413) khi body vượt giới hạn — trước đây rơi vào catch chung ⇒ 500 + ghi DB.
        var writer = new CapturingWriter();
        var mw = new ExceptionHandlingMiddleware(
            _ => throw new Microsoft.AspNetCore.Http.BadHttpRequestException("too big", StatusCodes.Status413PayloadTooLarge),
            NullLogger<ExceptionHandlingMiddleware>.Instance,
            writer,
            new HostingEnv(false));

        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();

        await mw.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(413);
        ctx.Response.Body.Position = 0;
        (await new StreamReader(ctx.Response.Body).ReadToEndAsync()).Should().Contain("\"errorCode\":\"PAYLOAD_TOO_LARGE\"");
        writer.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task AppException_MapsCodeAndStatus()
    {
        var writer = new CapturingWriter();
        var mw = new ExceptionHandlingMiddleware(
            _ => throw new AppException("TOKEN_REVOKED", 410, "x", new { a = 1 }),
            NullLogger<ExceptionHandlingMiddleware>.Instance,
            writer,
            new HostingEnv(true));

        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();

        await mw.InvokeAsync(ctx);

        ctx.Response.StatusCode.Should().Be(410);

        ctx.Response.Body.Position = 0;
        var body = await new StreamReader(ctx.Response.Body).ReadToEndAsync();
        var json = JsonDocument.Parse(body);
        json.RootElement.GetProperty("errorCode").GetString().Should().Be("TOKEN_REVOKED");
        json.RootElement.GetProperty("details").GetProperty("a").GetInt32().Should().Be(1);

        writer.Entries.Should().BeEmpty();   // 410 < 500 — không ghi DB
    }

    [Fact]
    public async Task DebugJwtEndpoint_IsGone()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/api/v1/debug-jwt");
        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Maintenance_DeletesOldErrorLogs()
    {
        // Thêm 1 log với created_at cũ (40 ngày trước).
        var oldId = await _factory.WithDbAsync(async db =>
        {
            var entry = AppErrorLog.Create(
                traceId: Guid.NewGuid().ToString(),
                source: "server",
                level: "Error",
                message: "old");
            // entity.Create() đã set CreatedAt = UtcNow; ép cũ bằng cách set sau khi Add.
            db.AppErrorLogs.Add(entry);
            await db.SaveChangesAsync();
            db.Entry(entry).Property(x => x.CreatedAt).CurrentValue = DateTime.UtcNow.AddDays(-40);
            await db.SaveChangesAsync();
            return entry.Id;
        });

        // V4-10: không còn là hosted service ⇒ tạo trực tiếp (như HealthSnapshotService).
        var svc = new MaintenanceCleanupService(_factory.Services.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<MaintenanceCleanupService>.Instance);
        await svc.RunOnceAsync(CancellationToken.None);

        var stillThere = await _factory.WithDbAsync(async db =>
            await db.AppErrorLogs.AnyAsync(x => x.Id == oldId));
        stillThere.Should().BeFalse();
    }

    // ── Test doubles ────────────────────────────────────────────────────────
    private sealed class CapturingWriter : IErrorLogWriter
    {
        public List<AppErrorLog> Entries { get; } = new();
        public Task WriteAsync(AppErrorLog entry, CancellationToken ct = default)
        {
            Entries.Add(entry);
            return Task.CompletedTask;
        }
    }

    /// <summary>Tối thiểu cho middleware — chỉ cần EnvironmentName.</summary>
    private sealed class HostingEnv : IHostEnvironment
    {
        public HostingEnv(bool isDevelopment)
        {
            EnvironmentName = isDevelopment ? Environments.Development : Environments.Production;
        }
        public string EnvironmentName { get; set; }
        public string ApplicationName { get; set; } = "";
        public string ContentRootPath { get; set; } = "";
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}