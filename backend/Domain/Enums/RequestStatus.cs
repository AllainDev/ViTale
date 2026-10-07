namespace Domain.Enums;

/// <summary>V13: trạng thái phiếu — luồng riêng theo loại (D7), xem <c>CustomerRequest.AllowedNext</c>.</summary>
public enum RequestStatus { New, Contacted, Confirmed, Paid, Delivered, Cancelled, InProgress, Answered, Resolved, Closed }
