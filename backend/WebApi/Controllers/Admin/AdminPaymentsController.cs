using System.Text.Json;
using Application.Interfaces.Services;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Infrastructure.Services.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApi.Security;

namespace WebApi.Controllers.Admin;

/// <summary>
/// V4-20: trang "Thanh toán" của Manager (docs/v4/10-THANH-TOAN-PREMIUM.md P7, mục 4.3, 9, 11.1) — xem đơn,
/// giao dịch chưa khớp, kích hoạt tay, gán giao dịch, đánh dấu đã hoàn tiền / đã xử lý. Mọi hành động ghi nhật ký thao tác.
/// </summary>
[Route("api/v1/admin/payments")]
[Authorize(Policy = StaffPolicies.Manager)]
public class AdminPaymentsController(ApplicationDbContext db, PaymentService payments, IStaffAudit audit) : StaffControllerBase
{
    public record NoteRequest(string? Note);
    public record AssignRequest(string? Code, string? Email, string? Note);
    public record RefundedRequest(string? Note, bool RevokePremium);

    private static readonly string[] OpenOutcomes =
        [PaymentEvent.Outcomes.Unmatched, PaymentEvent.Outcomes.Underpaid, PaymentEvent.Outcomes.DuplicatePayment];
    private static readonly string[] Grantable =
        [PaymentOrder.Statuses.Pending, PaymentOrder.Statuses.Expired, PaymentOrder.Statuses.Underpaid];
    private static readonly string[] Done =
        [PaymentOrder.Statuses.Paid, PaymentOrder.Statuses.Refunded, PaymentOrder.Statuses.Reversed];
    private static readonly string[] AllStatuses =
    [
        PaymentOrder.Statuses.Pending, PaymentOrder.Statuses.Expired, PaymentOrder.Statuses.Cancelled, PaymentOrder.Statuses.Failed,
        PaymentOrder.Statuses.Underpaid, PaymentOrder.Statuses.Paid, PaymentOrder.Statuses.Refunded, PaymentOrder.Statuses.Reversed,
    ];

    private static AppException OrderNotFound() => new("PAYMENT_ORDER_NOT_FOUND", 404, "Order not found.");
    private static AppException EventNotFound() => new("PAYMENT_EVENT_NOT_FOUND", 404, "Event not found.");
    private static AppException InvalidState() => new("PAYMENT_INVALID_STATE", 409, "The order is not in a state that allows this action.");
    private static AppException Invalid(string field) => new("VALIDATION_ERROR", 400, "Invalid request.", new { field });

    private static string RequireNote(string? note)
    {
        var n = note?.Trim();
        if (string.IsNullOrEmpty(n) || n.Length > 500) throw Invalid("note");
        return n;
    }

    private static string Clip(string s, int max) => s.Length <= max ? s : s[..max];

    private async Task<PaymentOrder> OrderAsync(string code, CancellationToken ct) =>
        await db.PaymentOrders.AsNoTracking().FirstOrDefaultAsync(o => o.Code == code.Trim().ToUpperInvariant(), ct) ?? throw OrderNotFound();

    private async Task<PaymentEvent> OpenEventAsync(Guid id, CancellationToken ct)
    {
        var ev = await db.PaymentEvents.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct) ?? throw EventNotFound();
        if (ev.Outcome is null || !OpenOutcomes.Contains(ev.Outcome)) throw InvalidState();
        return ev;
    }

    private async Task<object> StateAsync(Guid orderId, CancellationToken ct) =>
        await db.PaymentOrders.AsNoTracking().Where(o => o.Id == orderId).Select(o => new { code = o.Code, status = o.Status }).SingleAsync(ct);

    /// <summary>GET orders — lọc trạng thái / cổng / ngày tạo (giờ VN) / mã hoặc email; mới nhất trước.</summary>
    [HttpGet("orders")]
    public async Task<IActionResult> Orders([FromQuery] string? status, [FromQuery] string? provider, [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to, [FromQuery] string? q, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        var query = db.PaymentOrders.AsNoTracking()
            .Join(db.PassportAccounts.IgnoreQueryFilters(), o => o.AccountId, a => a.Id, (o, a) => new { o, a.Email });
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!AllStatuses.Contains(status)) throw Invalid("status");
            query = query.Where(x => x.o.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(provider)) query = query.Where(x => x.o.Provider == provider);
        if (from is { } f) { var fu = DateTime.SpecifyKind(f.ToDateTime(TimeOnly.MinValue).AddHours(-7), DateTimeKind.Utc); query = query.Where(x => x.o.CreatedAt >= fu); }
        if (to is { } t) { var tu = DateTime.SpecifyKind(t.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(-7), DateTimeKind.Utc); query = query.Where(x => x.o.CreatedAt < tu); }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var code = q.Trim().ToUpperInvariant();
            var needle = q.Trim().ToLowerInvariant();
            query = query.Where(x => x.o.Code == code || x.Email.ToLower().Contains(needle));
        }

        var now = DateTime.UtcNow;
        var result = await query.OrderByDescending(x => x.o.CreatedAt).ThenBy(x => x.o.Code)
            .Select(x => new
            {
                code = x.o.Code, provider = x.o.Provider, status = x.o.Status, currency = x.o.Currency, amountMinor = x.o.AmountMinor,
                paidAmountMinor = x.o.PaidAmountMinor, email = x.Email, createdAt = x.o.CreatedAt, paidAt = x.o.PaidAt,
                refundedAt = x.o.RefundedAt, managerNote = x.o.ManagerNote,
                premiumUntil = db.PremiumSubscriptions.Where(s => s.Id == x.o.SubscriptionId).Select(s => (DateTime?)s.ExpiresAt).FirstOrDefault(),
                premiumActive = db.PremiumSubscriptions.Any(s => s.Id == x.o.SubscriptionId && s.Status == SubscriptionStatus.Active && s.ExpiresAt > now),
            })
            .ToPagedAsync(PageRequest.From(page, pageSize), ct);
        return Ok(result);
    }

    /// <summary>GET events?status=open|all — giao dịch cần xử lý tay (open) hoặc cả đã xử lý (all).</summary>
    [HttpGet("events")]
    public async Task<IActionResult> Events([FromQuery] string? status, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        var query = db.PaymentEvents.AsNoTracking().Where(e => e.Outcome != null
            && (OpenOutcomes.Contains(e.Outcome) || (status == "all" && e.Outcome == PaymentEvent.Outcomes.Resolved)));
        var paged = await query.OrderByDescending(e => e.ReceivedAt).ThenBy(e => e.Id)
            .Select(e => new
            {
                e.Id, e.Provider, e.ProviderEventId, e.EventType, e.Outcome, e.AmountMinor, e.Currency, e.Payload, e.ReceivedAt,
                OrderCode = db.PaymentOrders.Where(o => o.Id == e.OrderId).Select(o => o.Code).FirstOrDefault(),
            })
            .ToPagedAsync(PageRequest.From(page, pageSize), ct);
        return Ok(new
        {
            items = paged.Items.Select(e => new
            {
                id = e.Id, provider = e.Provider, providerEventId = e.ProviderEventId, eventType = e.EventType, outcome = e.Outcome,
                amountMinor = e.AmountMinor, currency = e.Currency, content = EventContent(e.Provider, e.Payload),
                orderCode = e.OrderCode, receivedAt = e.ReceivedAt,
            }),
            total = paged.Total, page = paged.Page, pageSize = paged.PageSize,
        });
    }

    /// <summary>SePay: nội dung chuyển khoản; PayPal: <c>resource.id</c>. Chỉ hiện ở trang admin, không đưa vào thư.</summary>
    private static string? EventContent(string provider, string payload)
    {
        try
        {
            using var doc = JsonDocument.Parse(payload);
            var root = doc.RootElement;
            var el = provider == PaymentOrder.Providers.Sepay
                ? (root.TryGetProperty("content", out var c) ? c : default)
                : (root.TryGetProperty("resource", out var r) && r.ValueKind == JsonValueKind.Object && r.TryGetProperty("id", out var id) ? id : default);
            return el.ValueKind == JsonValueKind.String ? el.GetString() : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>POST orders/{code}/grant — kích hoạt tay đơn pending/expired/underpaid (thư biên nhận như đơn thường).</summary>
    [HttpPost("orders/{code}/grant")]
    public async Task<IActionResult> Grant(string code, [FromBody] NoteRequest body, CancellationToken ct)
    {
        var note = RequireNote(body.Note);
        var order = await OrderAsync(code, ct);
        if (!Grantable.Contains(order.Status)) throw InvalidState();
        // provider_payment_id là UNIQUE ⇒ thêm mã đơn để 1 nhân viên kích hoạt tay được nhiều đơn.
        if (!await payments.MarkPaidAndGrantAsync(order.Id, order.PaidAmountMinor ?? order.AmountMinor, $"manual-{CurrentStaffId:N}-{order.Code}", note, ct))
            throw InvalidState();
        await audit.LogAsync(StaffAuditActions.PaymentManualGrant, "payment", order.Code, Clip($"Kích hoạt tay: {note}", 200), ct: ct);
        return Ok(await StateAsync(order.Id, ct));
    }

    /// <summary>
    /// POST events/{id}/assign — gán giao dịch chưa khớp cho đơn có sẵn (<c>code</c>) hoặc tạo đơn mới cho tài khoản (<c>email</c>),
    /// rồi kích hoạt + đánh dấu giao dịch <c>resolved</c>. Không kiểm điều kiện mua (Manager quyết).
    /// </summary>
    [HttpPost("events/{id:guid}/assign")]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignRequest body, CancellationToken ct)
    {
        var note = RequireNote(body.Note);
        var hasCode = !string.IsNullOrWhiteSpace(body.Code);
        if (hasCode == !string.IsNullOrWhiteSpace(body.Email)) throw Invalid("code");
        var ev = await OpenEventAsync(id, ct);

        PaymentOrder order;
        string grantNote;
        if (hasCode)
        {
            order = await OrderAsync(body.Code!, ct);
            if (Done.Contains(order.Status)) throw new AppException("PAYMENT_ALREADY_PAID", 409, "The order is already paid.");
            if (!Grantable.Contains(order.Status)) throw InvalidState();
            grantNote = note;
        }
        else
        {
            var email = body.Email!.Trim().ToLowerInvariant();
            var account = await db.PassportAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.Email == email, ct);
            // Cùng cách đăng nhập chọn traveler của tài khoản (TravelerRepository.GetByLinkedAccountIdAsync).
            var traveler = account is null ? null : await db.Travelers.FirstOrDefaultAsync(t => t.LinkedAccountId == account.Id, ct);
            if (account is null || traveler is null) throw new AppException("ACCOUNT_NOT_FOUND", 404, "Account not found.");
            order = await payments.CreateOrderAsync(traveler, account.Id, ev.Provider, "vi", DateTime.UtcNow, ct);
            grantNote = Clip($"Tạo tay từ giao dịch {ev.ProviderEventId}. {note}", 500);
        }

        if (!await payments.MarkPaidAndGrantAsync(order.Id, ev.AmountMinor ?? order.AmountMinor, ev.ProviderEventId, grantNote, ct))
            throw InvalidState();
        await payments.SetEventOutcomeAsync(ev.Id, PaymentEvent.Outcomes.Resolved, order.Id, ct);
        await audit.LogAsync(StaffAuditActions.PaymentManualGrant, "payment", order.Code,
            Clip($"Gán giao dịch {ev.Provider} {ev.ProviderEventId}: {note}", 200), ct: ct);
        return Ok(await StateAsync(order.Id, ct));
    }

    /// <summary>GET orders/{code}/refund-quote — số hoàn đề xuất theo 11.1.</summary>
    [HttpGet("orders/{code}/refund-quote")]
    public async Task<IActionResult> RefundQuote(string code, CancellationToken ct)
    {
        var order = await OrderAsync(code, ct);
        if (order.PaidAt is not { } paidAt) throw InvalidState();
        var (daysUsed, amountMinor, within14Days) =
            // Tính trên số đã trả (thiếu ⇒ ít hơn giá); phần chuyển thừa hoàn riêng, đủ, không chia theo ngày.
            PaymentService.RefundQuote(Math.Min(order.PaidAmountMinor ?? order.AmountMinor, order.AmountMinor), order.Currency, paidAt,
                DateTime.UtcNow, payments.Options.Days);
        return Ok(new { daysUsed, amountMinor, currency = order.Currency, within14Days });
    }

    /// <summary>POST orders/{code}/refunded — Manager đã hoàn ở PayPal / chuyển khoản lại; tuỳ chọn thu hồi Premium của đơn.</summary>
    [HttpPost("orders/{code}/refunded")]
    public async Task<IActionResult> Refunded(string code, [FromBody] RefundedRequest body, CancellationToken ct)
    {
        var note = RequireNote(body.Note);
        var order = await OrderAsync(code, ct);
        if (!await payments.MarkRefundedAsync(order, note, body.RevokePremium, ct))
            throw InvalidState();
        await audit.LogAsync(StaffAuditActions.PaymentMarkRefunded, "payment", order.Code,
            Clip($"Đã hoàn tiền{(body.RevokePremium ? ", thu hồi Premium" : "")}: {note}", 200), ct: ct);
        return Ok(await StateAsync(order.Id, ct));
    }

    /// <summary>POST events/{id}/resolve — đánh dấu đã xử lý (ghi chú vào nhật ký thao tác; bảng sự kiện không có cột ghi chú).</summary>
    [HttpPost("events/{id:guid}/resolve")]
    public async Task<IActionResult> Resolve(Guid id, [FromBody] NoteRequest body, CancellationToken ct)
    {
        var note = RequireNote(body.Note);
        var ev = await OpenEventAsync(id, ct);
        await payments.SetEventOutcomeAsync(ev.Id, PaymentEvent.Outcomes.Resolved, null, ct);
        await audit.LogAsync(StaffAuditActions.PaymentResolveEvent, "payment", ev.Id.ToString(), Clip(note, 200), ct: ct);
        return NoContent();
    }
}
