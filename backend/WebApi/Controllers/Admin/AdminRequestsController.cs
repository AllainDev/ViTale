using Application.DTOs.Requests;
using Application.Interfaces.Services;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace WebApi.Controllers.Admin;

/// <summary>
/// V13: hàng đợi phiếu yêu cầu cho nhân viên (01-CONTRACTS C.3). Admin chỉ thấy AccountSupport,
/// Manager thấy các loại còn lại; phiếu ngoài hàng đợi ⇒ 404 (không lộ là có tồn tại).
/// </summary>
[Route("api/v1/admin/requests")]
public class AdminRequestsController : StaffControllerBase
{
    private const int MaxPageSize = 100;

    private readonly ApplicationDbContext _db;
    private readonly IStaffAudit _audit;

    public AdminRequestsController(ApplicationDbContext db, IStaffAudit audit)
    {
        _db = db;
        _audit = audit;
    }

    private bool IsAdmin => User.IsInRole(nameof(StaffRole.Admin));

    private IQueryable<CustomerRequest> Visible() =>
        IsAdmin
            ? _db.CustomerRequests.Where(r => r.Type == RequestType.AccountSupport)
            : _db.CustomerRequests.Where(r => r.Type != RequestType.AccountSupport);

    private static AppException NotFound404() => new("NOT_FOUND", 404, "Request not found.");

    private static AppException Invalid(string field) => new("VALIDATION_ERROR", 400, "Invalid request.", new { field });

    private static double AgeHours(DateTime createdAt, DateTime now) => Math.Round((now - createdAt).TotalHours, 1);

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? type, [FromQuery] string? status, [FromQuery] string? assignee, [FromQuery] string? search,
        [FromQuery] DateOnly? from = null, [FromQuery] DateOnly? to = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = Visible();
        if (!string.IsNullOrWhiteSpace(type))
        {
            // Loại ngoài hàng đợi của mình (hoặc sai) ⇒ danh sách rỗng.
            if (!Enum.TryParse<RequestType>(type, true, out var t) || !Enum.IsDefined(t))
                return Ok(new RequestListResponse([], 0, new Dictionary<string, int>()));
            query = query.Where(r => r.Type == t);
        }

        // V3-20: lọc theo ngày tạo (giờ VN, gồm cả ngày `to`).
        if (from is { } f) { var fu = DateTime.SpecifyKind(f.ToDateTime(TimeOnly.MinValue).AddHours(-7), DateTimeKind.Utc); query = query.Where(r => r.CreatedAt >= fu); }
        if (to is { } t2) { var tu = DateTime.SpecifyKind(t2.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(-7), DateTimeKind.Utc); query = query.Where(r => r.CreatedAt < tu); }

        var counts = (await query.GroupBy(r => r.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct))
            .ToDictionary(x => x.Key.ToString(), x => x.Count);

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<RequestStatus>(status, true, out var s) || !Enum.IsDefined(s)) throw Invalid("status");
            query = query.Where(r => r.Status == s);
        }

        var me = CurrentStaffId;
        query = (assignee ?? "any").ToLowerInvariant() switch
        {
            "me" => query.Where(r => r.AssigneeStaffId == me),
            "unassigned" => query.Where(r => r.AssigneeStaffId == null),
            _ => query,
        };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().ToLower();
            query = query.Where(r => r.Code.ToLower().Contains(q) || r.Name.ToLower().Contains(q) || r.Email.Contains(q));
        }

        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderBy(r => r.Status == RequestStatus.New ? 0 : 1)
            .ThenByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new { Request = r, ProductName = r.Product != null ? r.Product.Name : null })
            .ToListAsync(ct);

        var names = await StaffNamesAsync(rows.Select(r => r.Request.AssigneeStaffId), ct);
        var now = DateTime.UtcNow;
        var items = rows.Select(x => ToListItem(x.Request, x.ProductName, names, now)).ToList();
        return Ok(new RequestListResponse(items, total, counts));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) => Ok(await DetailAsync(id, ct));

    [HttpPost("{id:guid}/assign")]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignRequestBody body, CancellationToken ct)
    {
        var r = await Visible().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw NotFound404();
        if (body.StaffId is { } staffId)
        {
            var queue = r.Queue;
            var ok = await _db.AdminUsers.AnyAsync(s => s.Id == staffId && s.IsActive && s.Role == queue, ct);
            if (!ok) throw Invalid("staffId");
        }

        _db.CustomerRequestEvents.Add(r.Assign(body.StaffId, CurrentStaffId, DateTime.UtcNow));
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.RequestAssigned, "request", r.Id.ToString(),
            $"{r.Code} → {body.StaffId?.ToString() ?? "unassigned"}", ct: ct);
        return Ok(await DetailAsync(id, ct));
    }

    [HttpPost("{id:guid}/status")]
    public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] ChangeRequestStatusBody body, CancellationToken ct)
    {
        var r = await Visible().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw NotFound404();
        if (!Enum.TryParse<RequestStatus>(body.Status, true, out var to) || !Enum.IsDefined(to)) throw Invalid("status");

        var now = DateTime.UtcNow;
        var from = r.Status;
        CustomerRequestEvent statusEvent;
        try
        {
            statusEvent = r.ChangeStatus(to, CurrentStaffId, body.Note, now);
        }
        catch (InvalidOperationException)
        {
            throw new AppException("REQUEST_INVALID_TRANSITION", 409, $"Cannot change status from {from} to {to}.",
                new { allowed = r.AllowedNext().Select(s => s.ToString()) });
        }

        // Chưa ai nhận ⇒ người đổi trạng thái tự nhận phiếu.
        if (r.AssigneeStaffId is null) _db.CustomerRequestEvents.Add(r.Assign(CurrentStaffId, CurrentStaffId, now));
        _db.CustomerRequestEvents.Add(statusEvent);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync(StaffAuditActions.RequestStatus, "request", r.Id.ToString(), $"{r.Code}: {from} → {to}", ct: ct);
        return Ok(await DetailAsync(id, ct));
    }

    [HttpPost("{id:guid}/notes")]
    public async Task<IActionResult> AddNote(Guid id, [FromBody] AddRequestNoteBody body, CancellationToken ct)
    {
        var r = await Visible().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw NotFound404();
        CustomerRequestEvent note;
        try
        {
            note = r.AddNote(body.Body ?? "", CurrentStaffId, DateTime.UtcNow);
        }
        catch (ArgumentException)
        {
            throw Invalid("body");
        }

        _db.CustomerRequestEvents.Add(note);
        await _db.SaveChangesAsync(ct);
        // Không ghi nội dung ghi chú vào audit.
        await _audit.LogAsync(StaffAuditActions.RequestNote, "request", r.Id.ToString(), r.Code, ct: ct);
        return Ok(await DetailAsync(id, ct));
    }

    private async Task<Dictionary<Guid, string>> StaffNamesAsync(IEnumerable<Guid?> ids, CancellationToken ct)
    {
        var set = ids.Where(i => i.HasValue).Select(i => i!.Value).Distinct().ToList();
        if (set.Count == 0) return [];
        return await _db.AdminUsers.Where(s => set.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => string.IsNullOrWhiteSpace(s.DisplayName) ? s.Username : s.DisplayName, ct);
    }

    private static RequestListItem ToListItem(CustomerRequest r, string? productName, Dictionary<Guid, string> names, DateTime now) =>
        new(r.Id, r.Code, r.Type.ToString(), r.Status.ToString(), r.Name, r.Email, productName, r.Quantity,
            r.AssigneeStaffId is { } a && names.TryGetValue(a, out var n) ? n : null, r.CreatedAt, r.UpdatedAt, AgeHours(r.CreatedAt, now));

    private async Task<RequestDetail> DetailAsync(Guid id, CancellationToken ct)
    {
        var r = await Visible().AsNoTracking().Include(x => x.Product).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw NotFound404();
        var events = await _db.CustomerRequestEvents.AsNoTracking()
            .Where(e => e.RequestId == id).OrderBy(e => e.CreatedAt).ToListAsync(ct);
        var names = await StaffNamesAsync(events.Select(e => e.StaffId).Append(r.AssigneeStaffId), ct);

        Guid? accountUserId = null;
        if (r.Type == RequestType.AccountSupport && r.TravelerId is { } tid)
            accountUserId = await _db.Travelers.Where(t => t.Id == tid).Select(t => t.LinkedAccountId).FirstOrDefaultAsync(ct);

        var now = DateTime.UtcNow;
        return new RequestDetail(
            r.Id, r.Code, r.Type.ToString(), r.Status.ToString(), r.Name, r.Email, r.Product?.Name, r.Quantity,
            r.AssigneeStaffId is { } a && names.TryGetValue(a, out var an) ? an : null, r.AssigneeStaffId,
            r.CreatedAt, r.UpdatedAt, AgeHours(r.CreatedAt, now),
            r.Phone, r.ContactChannel, r.Language, r.Message, r.DeliveryPlace, r.DesiredDate, r.AccountEmail, r.TravelerId, accountUserId,
            events.Select(e => new RequestEventDto(e.Kind, e.FromStatus, e.ToStatus, e.Body,
                e.StaffId is { } s && names.TryGetValue(s, out var sn) ? sn : null, e.CreatedAt)).ToList(),
            r.AllowedNext().Select(s => s.ToString()).ToList());
    }
}
