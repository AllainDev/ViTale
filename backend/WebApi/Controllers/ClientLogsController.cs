using Application.DTOs.System;
using Application.Interfaces.Services;
using Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using WebApi.Middleware;

namespace WebApi.Controllers;

[ApiController]
[Route("api/v1/client-logs")]
public class ClientLogsController : ControllerBase
{
    private readonly IErrorLogWriter _writer;

    public ClientLogsController(IErrorLogWriter writer) => _writer = writer;

    /// <summary>
    /// FE gửi lỗi client (uncaught exception, Promise reject) về server để ghi DB.
    /// Bỏ query string + hash khỏi `Url` để mã QR / token không lọt vào log.
    /// </summary>
    [HttpPost]
    [RequestSizeLimit(16 * 1024)]
    public async Task<IActionResult> Post([FromBody] ClientLogRequest req)
    {
        var path = Uri.TryCreate(req.Url, UriKind.Absolute, out var u)
            ? u.AbsolutePath
            : req.Url.Split('?', '#')[0];

        await _writer.WriteAsync(AppErrorLog.Create(
            traceId: string.IsNullOrWhiteSpace(req.TraceId) ? TraceIds.Current(HttpContext) : req.TraceId!,
            source: "client",
            level: req.Level == "warning" ? "Warning" : "Error",
            message: req.Message,
            path: path,
            errorCode: req.ErrorCode,
            stack: req.Stack,
            userAgent: Request.Headers.UserAgent.ToString()));

        return NoContent();
    }
}