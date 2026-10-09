using System.Diagnostics;
using Application.DTOs.Admin;
using Application.Interfaces.Persistence;
using Application.Interfaces.Services;
using Domain.Constants;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApi.Security;

namespace WebApi.Controllers.Admin;

/// <summary>V17: sức khoẻ hệ thống + nhật ký lỗi + nhật ký thao tác (chỉ Admin).</summary>
[Route("api/v1/admin/system")]
[Microsoft.AspNetCore.Authorization.Authorize(Policy = StaffPolicies.Admin)]
public class SystemController : StaffControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IStorageService _storage;
    private readonly IConfiguration _config;

    public SystemController(ApplicationDbContext db, IStorageService storage, IConfiguration config)
    {
        _db = db;
        _storage = storage;
        _config = config;
    }

    [HttpGet("health")]
    public async Task<IActionResult> Health(CancellationToken ct)
    {
        // DB
        var sw = Stopwatch.StartNew();
        ComponentHealth dbHealth;
        try { await _db.Database.ExecuteSqlRawAsync("SELECT 1", ct); dbHealth = new() { Status = "ok", Detail = $"{sw.ElapsedMilliseconds} ms" }; }
        catch (Exception ex) { dbHealth = new() { Status = "down", Detail = ex.GetType().Name }; }
        sw.Stop();

        // Storage
        ComponentHealth storageHealth;
        if (!_storage.IsConfigured) storageHealth = new() { Status = "skipped", Detail = "Chưa cấu hình R2." };
        else
        {
            try { await _storage.GetObjectInfoAsync("healthcheck/.keep", ct); storageHealth = new() { Status = "ok", Detail = "R2 reachable" }; }
            catch (Exception ex) { storageHealth = new() { Status = "down", Detail = ex.GetType().Name }; }
        }

        // Email
        var smtpHost = _config["SMTP_HOST"] ?? Environment.GetEnvironmentVariable("SMTP_HOST");
        var emailHealth = string.IsNullOrWhiteSpace(smtpHost)
            ? new ComponentHealth { Status = "skipped", Detail = "Chưa cấu hình SMTP." }
            : new ComponentHealth { Status = "ok", Detail = "SMTP configured" };

        // AI
        var aiKey = Environment.GetEnvironmentVariable("MINIMAX_API_KEY") ?? _config["AI:Provider:ApiKey"] ?? _config["MINIMAX_API_KEY"];
        var groqKey = Environment.GetEnvironmentVariable("GROQ_API_KEYS") ?? _config["GROQ_API_KEYS"];
        var aiHealth = !string.IsNullOrEmpty(aiKey) || !string.IsNullOrEmpty(groqKey)
            ? new ComponentHealth { Status = "ok", Detail = "AI provider configured" }
            : new ComponentHealth { Status = "down", Detail = "Chưa cấu hình MINIMAX/GROQ key." };

        var errors24h = await _db.AppErrorLogs.CountAsync(l => l.Level == "Error" && l.CreatedAt >= DateTime.UtcNow.AddHours(-24), ct);
        var overall = dbHealth.Status == "down" || storageHealth.Status == "down" ? "degraded" : "ok";
        var ver = typeof(Program).Assembly.GetName().Version?.ToString() ?? "0.0.0";
        var uptime = (long)(DateTime.UtcNow - Process.GetCurrentProcess().StartTime.ToUniversalTime()).TotalSeconds;

        return Ok(new HealthResponse(overall, dbHealth, storageHealth, emailHealth, aiHealth, ver, uptime, errors24h));
    }

    /// <summary>
    /// V3-21: trang Sức khoẻ hệ thống — chỉ đọc snapshot mới nhất + 24 h (không gọi ra ngoài), cộng số liệu sống
    /// của instance đang trả lời (.NET) và độ trễ DB.
    /// </summary>
    [HttpGet("health/detail")]
    public async Task<IActionResult> HealthDetail(CancellationToken ct)
    {
        var since = DateTime.UtcNow.AddHours(-24);
        var snaps = await _db.HealthSnapshots.AsNoTracking().Where(x => x.CreatedAt >= since)
            .OrderBy(x => x.CreatedAt).Select(x => new { x.CreatedAt, x.Overall, x.Items }).ToListAsync(ct);
        var latest = snaps.Count > 0 ? snaps[^1] : await _db.HealthSnapshots.AsNoTracking().OrderByDescending(x => x.CreatedAt)
            .Select(x => new { x.CreatedAt, x.Overall, x.Items }).FirstOrDefaultAsync(ct);

        var history = snaps.SelectMany(sn => Infrastructure.Services.Health.HealthSnapshotService.ReadItems(sn.Items)
                .Select(i => new { i.Key, Point = new { T = sn.CreatedAt, i.Status, V = i.Primary } }))
            .GroupBy(x => x.Key).ToDictionary(g => g.Key, g => g.Select(x => x.Point).ToList());

        var sw = Stopwatch.StartNew();
        double? dbMs;
        try { await _db.Database.ExecuteSqlRawAsync("SELECT 1", ct); dbMs = sw.ElapsedMilliseconds; } catch { dbMs = null; }
        ThreadPool.GetAvailableThreads(out var freeWorkers, out _);
        ThreadPool.GetMaxThreads(out var maxWorkers, out _);
        var errors10m = dbMs is null ? 0 : await _db.AppErrorLogs.CountAsync(l => l.Source == "server" && l.Level == "Error" && l.CreatedAt >= DateTime.UtcNow.AddMinutes(-10), ct);
        var queue = ThreadPool.PendingWorkItemCount;
        var live = new
        {
            GcHeapMb = Math.Round(GC.GetGCMemoryInfo().HeapSizeBytes / 1024d / 1024, 1),
            WorkingSetMb = Math.Round(Environment.WorkingSet / 1024d / 1024, 1),
            ThreadPoolQueue = queue,
            ThreadPoolBusy = maxWorkers - freeWorkers,
            ErrorsPerMinute = Math.Round(errors10m / 10d, 1),
            UptimeSeconds = (long)(DateTime.UtcNow - Process.GetCurrentProcess().StartTime.ToUniversalTime()).TotalSeconds,
            DbLatencyMs = dbMs,
            Status = dbMs is null ? "crit" : Infrastructure.Services.Health.HealthStatus.Classify(queue, 50, 200),
        };

        var items = latest is null ? [] : Infrastructure.Services.Health.HealthSnapshotService.ReadItems(latest.Items)
            .OrderBy(i => Infrastructure.Services.Health.HealthStatus.SortRank(i.Status)).ToList();
        return Ok(new { UpdatedAt = latest?.CreatedAt, Overall = latest?.Overall, Items = items, History = history, Live = live });
    }

    /// <summary>V3-21: Admin bấm "Đo ngay" (khi chưa bật job GitHub hoặc muốn xem số mới).</summary>
    [HttpPost("health/snapshot")]
    public async Task<IActionResult> SnapshotNow([FromServices] Infrastructure.Services.Health.HealthSnapshotService snapshots, CancellationToken ct)
    {
        var snap = await snapshots.RunAsync(ct);
        return Ok(new { snap.CreatedAt, snap.Overall });
    }

    [HttpGet("errors")]
    public async Task<IActionResult> ListErrors([FromQuery] string? traceId, [FromQuery] string? source,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var q = _db.AppErrorLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(traceId))
        {
            var code = traceId.Trim().ToLowerInvariant();
            q = q.Where(l => l.TraceId.ToLower().Contains(code));
        }
        if (!string.IsNullOrWhiteSpace(source)) q = q.Where(l => l.Source == source);
        if (from is { } f) q = q.Where(l => l.CreatedAt >= f);
        if (to is { } t) q = q.Where(l => l.CreatedAt < t);

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(l => l.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(l => new ErrorLogItem(l.Id, l.TraceId, l.Source, l.Level, l.Method, l.Path, l.StatusCode, l.ErrorCode, l.Message, l.Actor, l.CreatedAt))
            .ToListAsync(ct);
        return Ok(new ErrorLogListResponse(items, total));
    }

    [HttpGet("errors/{id:guid}")]
    public async Task<IActionResult> GetError(Guid id, CancellationToken ct)
    {
        var l = await _db.AppErrorLogs.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id, ct);
        if (l is null) return NotFound();
        return Ok(new ErrorLogDetail(
            new ErrorLogItem(l.Id, l.TraceId, l.Source, l.Level, l.Method, l.Path, l.StatusCode, l.ErrorCode, l.Message, l.Actor, l.CreatedAt),
            l.Stack, l.UserAgent,
            string.IsNullOrEmpty(l.ExceptionType) ? null : new ExceptionTypeSummary(l.ExceptionType, null)));
    }

    [HttpGet("audit")]
    public async Task<IActionResult> ListAudit([FromQuery] Guid? staffId, [FromQuery] string? action,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken ct = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var q = _db.StaffAuditLogs.AsNoTracking().AsQueryable();
        if (staffId.HasValue) q = q.Where(l => l.StaffId == staffId);
        if (!string.IsNullOrWhiteSpace(action)) q = q.Where(l => l.Action.StartsWith(action));
        if (from is { } f) q = q.Where(l => l.CreatedAt >= f);
        if (to is { } t) q = q.Where(l => l.CreatedAt < t);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(l => l.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(l => new AuditLogItem(l.Id, l.StaffId, l.StaffUsername, l.Action, l.EntityType, l.EntityId, l.Summary, l.Success, l.Ip, l.UserAgent, l.CreatedAt))
            .ToListAsync(ct);
        return Ok(new AuditLogListResponse(items, total));
    }
}