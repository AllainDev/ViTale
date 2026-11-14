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
    private static readonly System.Text.RegularExpressions.Regex BotUa =
        new("bot|crawl|spider|headless|lighthouse", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    private readonly ApplicationDbContext _db;

    public EventsController(ApplicationDbContext db) => _db = db;

    public sealed record EventBody(string? Name, string? SessionId, string? Lang, string? VisitorId, Dictionary<string, string?>? Props);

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
        var (device, os, browser) = Application.Services.UserAgentParser.Parse(ua);
        props["device"] = device;
        props["os"] = os;
        props["browser"] = browser;

        var tid = User.FindFirst("tid")?.Value ?? User.FindFirst("http://schemas.microsoft.com/identity/claims/tenantid")?.Value;
        var country = Request.Headers["CF-IPCountry"].FirstOrDefault() ?? Request.Headers["X-Country"].FirstOrDefault();

        // Riêng tư: lượt xem trang chỉ mang mã khách ẩn danh (không traveler, không mã phiên tab);
        // sự kiện khác mang traveler/phiên nhưng không mang mã khách ⇒ không ghép được lượt xem với tài khoản.
        var isPageView = body?.Name == "page_view";
        if (isPageView && BotUa.IsMatch(ua)) return NoContent();
        var ev = AnalyticsEvent.TryCreate(body?.Name, isPageView ? "pv" : body?.SessionId,
            isPageView ? null : Guid.TryParse(tid, out var t) ? t : null,
            body?.Lang, country, props, DateTime.UtcNow, isPageView ? body?.VisitorId : null)
            ?? throw new AppException("VALIDATION_ERROR", 400, "Unknown event.", new { field = "name" });
        _db.AnalyticsEvents.Add(ev);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
