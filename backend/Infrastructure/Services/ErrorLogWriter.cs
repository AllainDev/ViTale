using Application.Interfaces.Services;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// Singleton: mỗi lần ghi log tự tạo scope riêng để không dính transaction/DbContext
/// của request đang lỗi. Cancellation dùng `CancellationToken.None` để log
/// vẫn được lưu dù client đã huỷ request.
/// </summary>
public sealed class ErrorLogWriter : IErrorLogWriter
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<ErrorLogWriter> _logger;

    public ErrorLogWriter(IServiceScopeFactory scopes, ILogger<ErrorLogWriter> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    public async Task WriteAsync(AppErrorLog entry, CancellationToken ct = default)
    {
        try
        {
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.AppErrorLogs.Add(entry);
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not persist error log {TraceId}", entry.TraceId);
        }
    }
}