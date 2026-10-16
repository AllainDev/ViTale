using System.Security.Claims;
using Application.Interfaces.Repositories;

namespace WebApi.Middleware;

/// <summary>
/// V4-23: traveler của JWT (claim <c>tid</c>) được đọc từ DB đúng 1 lần mỗi request, bằng <c>await</c>
/// (trước đây <c>BaseController.CurrentTraveler</c> chặn luồng bằng <c>GetAwaiter().GetResult()</c> mỗi lần truy cập).
/// Đặt ngay sau <c>UseRateLimiter()</c> ⇒ request bị 429 không tốn truy vấn. Không có claim ⇒ không làm gì.
/// Lưu ở khoá riêng (<see cref="ItemKey"/>), không ghi đè <c>Items["CurrentTraveler"]</c> — khoá đó là "phiên ẩn danh
/// hiện tại" mà luồng đăng nhập dùng để gộp/liên kết (ghi traveler của JWT cũ vào đó sẽ liên kết nhầm tài khoản).
/// </summary>
public class CurrentTravelerMiddleware(RequestDelegate next, ILogger<CurrentTravelerMiddleware> logger)
{
    public const string ItemKey = "JwtTraveler";

    public async Task InvokeAsync(HttpContext context, ITravelerRepository travelers)
    {
        if (TravelerIdOf(context.User) is { } id)
        {
            var traveler = await travelers.GetByIdAsync(id, context.RequestAborted);
            if (traveler is not null) context.Items[ItemKey] = traveler;
            else logger.LogWarning("JWT tid={Tid} has no matching Traveler row", id); // hiếm: traveler đã bị xoá ⇒ BaseController trả 401
        }
        await next(context);
    }

    /// <summary>Claim <c>tid</c> của JWT (JwtSecurityTokenHandler đổi tên thành claim tenantid khi đọc).</summary>
    internal static Guid? TravelerIdOf(ClaimsPrincipal user) =>
        Guid.TryParse((user.FindFirst("tid") ?? user.FindFirst("http://schemas.microsoft.com/identity/claims/tenantid"))?.Value, out var id)
            ? id : null;
}
