using System.Security.Cryptography;
using Application.DTOs.Requests;
using Application.Interfaces.Services;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace WebApi.Controllers;

/// <summary>
/// V13: khách gửi phiếu yêu cầu (công khai) — POST /api/v1/requests (01-CONTRACTS mục D).
/// Chống bot: honeypot <c>website</c> + rate limit 5 phiếu / 10 phút / IP (Program.cs).
/// </summary>
[ApiController]
[Route("api/v1/requests")]
public class RequestsController : ControllerBase
{
    private const string CodeAlphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    private const int MaxCodeAttempts = 5;

    private readonly ApplicationDbContext _db;
    private readonly IEmailService _email;
    private readonly ILogger<RequestsController> _logger;
    private readonly IErrorLogWriter _errorLog;

    public RequestsController(ApplicationDbContext db, IEmailService email, ILogger<RequestsController> logger, IErrorLogWriter errorLog)
    {
        _db = db;
        _email = email;
        _logger = logger;
        _errorLog = errorLog;
    }

    /// <summary>V3-20: SMTP lỗi ⇒ phiếu vẫn lưu, ghi app_error_logs để admin thấy ở Nhật ký lỗi (không ghi email khách).</summary>
    private Task LogEmailFailureAsync(string code, Exception? ex) => _errorLog.WriteAsync(AppErrorLog.Create(
        traceId: WebApi.Middleware.TraceIds.Current(HttpContext), source: "server", level: "Warning",
        message: $"Request {code}: confirmation email not sent", method: Request.Method, path: Request.Path.Value,
        statusCode: 201, errorCode: "REQUEST_EMAIL_FAILED", exceptionType: ex?.GetType().FullName, stack: null));

    internal static string NewCode() =>
        "VT-" + string.Create(6, 0, (span, _) =>
        {
            for (var i = 0; i < span.Length; i++) span[i] = CodeAlphabet[RandomNumberGenerator.GetInt32(CodeAlphabet.Length)];
        });

    private static AppException Invalid(string field) =>
        new("VALIDATION_ERROR", 400, "Invalid request.", new { field });

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateRequestBody body, CancellationToken ct)
    {
        // 1. Bẫy bot: trả 201 giả, không lưu, không gửi mail.
        if (!string.IsNullOrEmpty(body.Website))
        {
            _logger.LogInformation("Request honeypot hit");
            return StatusCode(201, new CreateRequestResponse(NewCode()));
        }

        // 2. Loại phiếu.
        if (!Enum.TryParse<RequestType>(body.Type, ignoreCase: true, out var type) || !Enum.IsDefined(type))
            throw Invalid("type");

        // 3. Sản phẩm (Đặt hàng bắt buộc; Hỏi sản phẩm tuỳ chọn).
        Guid? productId = null;
        if ((type is RequestType.Order or RequestType.ProductQuestion) && !string.IsNullOrWhiteSpace(body.ProductSlug))
        {
            var slug = body.ProductSlug.Trim().ToLowerInvariant();
            productId = await _db.Products.Where(p => !p.IsDeleted && p.Slug == slug).Select(p => (Guid?)p.Id).FirstOrDefaultAsync(ct);
        }
        if (type == RequestType.Order && productId is null) throw Invalid("productSlug");

        // 4. Người gửi đã đăng nhập (không bắt buộc). JwtSecurityTokenHandler đổi tên "tid" thành claim tenantid.
        var tid = User.FindFirst("tid")?.Value ?? User.FindFirst("http://schemas.microsoft.com/identity/claims/tenantid")?.Value;
        Guid? travelerId = Guid.TryParse(tid, out var t) ? t : null;

        var accountEmail = type == RequestType.AccountSupport && string.IsNullOrWhiteSpace(body.AccountEmail) ? body.Email : body.AccountEmail;
        var todayVn = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)); // Việt Nam UTC+7, không có giờ mùa hè

        // 5–6. Tạo + lưu; trùng mã (hiếm) ⇒ sinh mã khác.
        CustomerRequest? request = null;
        for (var attempt = 1; request is null; attempt++)
        {
            CustomerRequest candidate;
            try
            {
                candidate = CustomerRequest.Create(NewCode(), type, body.Name ?? "", body.Email ?? "", body.Phone, body.ContactChannel ?? "email",
                    body.Language ?? "en", body.Message ?? "", productId, body.Quantity, body.DeliveryPlace, body.DesiredDate,
                    accountEmail, travelerId, todayVn);
            }
            catch (ArgumentException ex)
            {
                throw Invalid(ex.ParamName ?? "body");
            }

            _db.CustomerRequests.Add(candidate);
            _db.CustomerRequestEvents.Add(CustomerRequestEvent.Create(candidate.Id, null, "created", null, RequestStatus.New.ToString(), null, candidate.CreatedAt));
            try
            {
                await _db.SaveChangesAsync(ct);
                request = candidate;
            }
            catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: "23505" } && attempt < MaxCodeAttempts)
            {
                _db.ChangeTracker.Clear();
            }
        }

        // 7. Email — lỗi gửi KHÔNG làm hỏng phiếu đã lưu.
        try
        {
            // V4-13: thư xác nhận cho khách tối đa 3/địa chỉ/24 giờ; thư cho nhân viên luôn gửi.
            var throttle = HttpContext.RequestServices.GetRequiredService<Infrastructure.Services.EmailRecipientThrottle>();
            var allowed = await throttle.TryAcquireAsync(request.Email, ct);
            var sent = allowed && await _email.SendRequestReceivedAsync(request.Email, request.Code, request.Language,
                request.Type.ToString(), request.ContactChannel, ct);
            var preview = request.Message.Length > 200 ? request.Message[..200] : request.Message;
            await _email.SendStaffRequestNotificationAsync(request.Code, request.Type.ToString(), request.Name, request.Email, preview, ct);
            if (!allowed)
            {
                _db.CustomerRequestEvents.Add(CustomerRequestEvent.Create(request.Id, null, "email", null, null, "confirmation throttled"));
                await _db.SaveChangesAsync(ct);
            }
            else if (sent)
            {
                _db.CustomerRequestEvents.Add(CustomerRequestEvent.Create(request.Id, null, "email", null, null, "confirmation sent"));
                await _db.SaveChangesAsync(ct);
            }
            else await LogEmailFailureAsync(request.Code, null);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Sending emails for request {Code} failed", request.Code);
            await LogEmailFailureAsync(request.Code, ex);
        }

        return StatusCode(201, new CreateRequestResponse(request.Code));
    }
}
