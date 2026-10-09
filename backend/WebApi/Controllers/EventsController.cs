using System.Text.Json;
using Domain.Entities;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

/// <summary>
/// V3-19: nhận sự kiện hành vi từ <c>navigator.sendBeacon</c>. Body là JSON nhưng Content-Type <c>text/plain</c>
/// (beacon khác domain không được gửi <c>application/json</c>) ⇒ tự đọc thân. Tên ngoài danh sách ⇒ 400.
/// Không lưu IP; quốc gia lấy từ header proxy (<c>CF-IPCountry</c> / <c>X-Country</c>), thiết bị suy từ User-Agent.
/// Rate limit theo IP ở Program.cs.
/// </summary>
[ApiController]
[Route("api/v1/events")]
public class EventsController : ControllerBase
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly ApplicationDbContext _db;

    public EventsController(ApplicationDbContext db) => _db = db;

    public sealed record EventBody(string? Name, string? SessionId, string? Lang, Dictionary<string, string?>? Props);

    [HttpPost]
    [RequestSizeLimit(4 * 1024)]
    public async Task<IActionResult> Post(CancellationToken ct)
    {
        EventBody? body;
        try
        {
            using var reader = new StreamReader(Request.Body);
            body = JsonSerializer.Deserialize<EventBody>(await reader.ReadToEndAsync(ct), Json);
        }
        catch (JsonException) { body = null; }

        var props = body?.Props ?? new Dictionary<string, string?>();
        var ua = Request.Headers.UserAgent.ToString();
        props["device"] = System.Text.RegularExpressions.Regex.IsMatch(ua, "Mobi|Android|iPhone|iPad") ? "mobile" : "desktop";

        var tid = User.FindFirst("tid")?.Value ?? User.FindFirst("http://schemas.microsoft.com/identity/claims/tenantid")?.Value;
        var country = Request.Headers["CF-IPCountry"].FirstOrDefault() ?? Request.Headers["X-Country"].FirstOrDefault();

        var ev = AnalyticsEvent.TryCreate(body?.Name, body?.SessionId, Guid.TryParse(tid, out var t) ? t : null,
            body?.Lang, country, props, DateTime.UtcNow)
            ?? throw new AppException("VALIDATION_ERROR", 400, "Unknown event.", new { field = "name" });
        _db.AnalyticsEvents.Add(ev);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
