using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// V13: phiếu yêu cầu của khách (01-CONTRACTS B.10) — Đặt hàng / Hỏi sản phẩm / Hỗ trợ tài khoản / Khác.
/// Kiểm dữ liệu theo loại trong factory (ArgumentException với ParamName = tên trường camelCase),
/// luồng trạng thái riêng theo loại (D7).
/// </summary>
public class CustomerRequest
{
    private static readonly string[] Channels = ["email", "phone", "whatsapp", "zalo"];
    private static readonly string[] Languages = ["en", "vi"];

    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public RequestType Type { get; private set; }
    public RequestStatus Status { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public string ContactChannel { get; private set; } = "email";
    public string Language { get; private set; } = "en";
    public string Message { get; private set; } = string.Empty;
    public Guid? ProductId { get; private set; }
    public int? Quantity { get; private set; }
    public string? DeliveryPlace { get; private set; }
    public DateOnly? DesiredDate { get; private set; }
    public string? AccountEmail { get; private set; }
    public Guid? TravelerId { get; private set; }
    public Guid? AssigneeStaffId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }

    public virtual Product? Product { get; private set; }

    protected CustomerRequest() { }

    public static CustomerRequest Create(string code, RequestType type, string name, string email, string? phone, string contactChannel,
        string language, string message, Guid? productId, int? quantity, string? deliveryPlace, DateOnly? desiredDate,
        string? accountEmail, Guid? travelerId, DateOnly todayVn)
    {
        name = (name ?? string.Empty).Trim();
        if (name.Length is < 1 or > 100) throw new ArgumentException("Name must be 1-100 characters.", "name");

        email = (email ?? string.Empty).Trim().ToLowerInvariant();
        if (email.Length > 254 || !email.Contains('@')) throw new ArgumentException("Invalid email.", "email");

        phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        if (phone is { Length: > 32 }) throw new ArgumentException("Phone too long.", "phone");

        contactChannel = (contactChannel ?? string.Empty).Trim().ToLowerInvariant();
        if (!Channels.Contains(contactChannel)) throw new ArgumentException("Invalid contact channel.", "contactChannel");
        if (contactChannel != "email" && phone is null) throw new ArgumentException("Phone is required for this channel.", "phone");

        language = (language ?? string.Empty).Trim().ToLowerInvariant();
        if (!Languages.Contains(language)) throw new ArgumentException("Invalid language.", "language");

        message = (message ?? string.Empty).Trim();
        if (message.Length is < 10 or > 4000) throw new ArgumentException("Message must be 10-4000 characters.", "message");

        if (type == RequestType.Order)
        {
            if (productId is null) throw new ArgumentException("Product is required.", "productSlug");
            if (quantity is null or < 1 or > 50) throw new ArgumentException("Quantity must be 1-50.", "quantity");
            deliveryPlace = deliveryPlace?.Trim();
            if (deliveryPlace is null || deliveryPlace.Length is < 5 or > 300)
                throw new ArgumentException("Delivery place must be 5-300 characters.", "deliveryPlace");
            if (desiredDate is { } d && d < todayVn) throw new ArgumentException("Desired date is in the past.", "desiredDate");
        }
        else
        {
            // Trường riêng của Đặt hàng: bỏ qua nếu khách gửi kèm.
            quantity = null;
            deliveryPlace = null;
            desiredDate = null;
            if (type != RequestType.ProductQuestion) productId = null;
        }

        if (type == RequestType.AccountSupport)
        {
            accountEmail = accountEmail?.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(accountEmail) || accountEmail.Length > 254 || !accountEmail.Contains('@'))
                throw new ArgumentException("Account email is required.", "accountEmail");
        }
        else
        {
            accountEmail = null;
        }

        var now = DateTime.UtcNow;
        return new CustomerRequest
        {
            Id = Guid.CreateVersion7(),
            Code = code,
            Type = type,
            Status = RequestStatus.New,
            Name = name,
            Email = email,
            Phone = phone,
            ContactChannel = contactChannel,
            Language = language,
            Message = message,
            ProductId = productId,
            Quantity = quantity,
            DeliveryPlace = deliveryPlace,
            DesiredDate = desiredDate,
            AccountEmail = accountEmail,
            TravelerId = travelerId,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    // ── Luồng trạng thái theo loại (D7) ───────────────────────────────
    private static readonly Dictionary<RequestType, Dictionary<RequestStatus, RequestStatus[]>> Flow = new()
    {
        [RequestType.Order] = new()
        {
            [RequestStatus.New]       = [RequestStatus.Contacted, RequestStatus.Cancelled],
            [RequestStatus.Contacted] = [RequestStatus.Confirmed, RequestStatus.Cancelled],
            [RequestStatus.Confirmed] = [RequestStatus.Paid, RequestStatus.Cancelled],
            [RequestStatus.Paid]      = [RequestStatus.Delivered, RequestStatus.Cancelled],
        },
        [RequestType.ProductQuestion] = Qa(),
        [RequestType.Other] = Qa(),
        [RequestType.AccountSupport] = new()
        {
            [RequestStatus.New]        = [RequestStatus.InProgress],
            [RequestStatus.InProgress] = [RequestStatus.Resolved],
            [RequestStatus.Resolved]   = [RequestStatus.Closed, RequestStatus.InProgress],
        },
    };

    private static Dictionary<RequestStatus, RequestStatus[]> Qa() => new()
    {
        [RequestStatus.New]        = [RequestStatus.InProgress],
        [RequestStatus.InProgress] = [RequestStatus.Answered],
        [RequestStatus.Answered]   = [RequestStatus.Closed, RequestStatus.InProgress],
    };

    public IReadOnlyList<RequestStatus> AllowedNext() => Flow[Type].TryGetValue(Status, out var n) ? n : [];

    public static bool IsFinal(RequestStatus s) => s is RequestStatus.Delivered or RequestStatus.Cancelled or RequestStatus.Closed;

    /// <summary>Hàng đợi xử lý: AccountSupport ⇒ Admin (kỹ thuật), còn lại ⇒ Manager (kinh doanh).</summary>
    public StaffRole Queue => Type == RequestType.AccountSupport ? StaffRole.Admin : StaffRole.Manager;

    public CustomerRequestEvent ChangeStatus(RequestStatus to, Guid staffId, string? note, DateTime nowUtc)
    {
        if (!AllowedNext().Contains(to)) throw new InvalidOperationException("transition");
        var from = Status;
        Status = to;
        UpdatedAt = nowUtc;
        ClosedAt = IsFinal(to) ? nowUtc : null;
        return CustomerRequestEvent.Create(Id, staffId, "status", from.ToString(), to.ToString(),
            string.IsNullOrWhiteSpace(note) ? null : note.Trim(), nowUtc);
    }

    public CustomerRequestEvent Assign(Guid? staffId, Guid byStaffId, DateTime nowUtc)
    {
        AssigneeStaffId = staffId;
        UpdatedAt = nowUtc;
        return CustomerRequestEvent.Create(Id, byStaffId, "assigned", null, null, staffId?.ToString() ?? "unassigned", nowUtc);
    }

    public CustomerRequestEvent AddNote(string body, Guid staffId, DateTime nowUtc)
    {
        body = (body ?? string.Empty).Trim();
        if (body.Length is < 1 or > CustomerRequestEvent.MaxBodyLength) throw new ArgumentException("Note must be 1-4000 characters.", "body");
        UpdatedAt = nowUtc;
        return CustomerRequestEvent.Create(Id, staffId, "note", null, null, body, nowUtc);
    }
}
