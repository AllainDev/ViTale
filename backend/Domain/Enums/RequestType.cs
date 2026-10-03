namespace Domain.Enums;

/// <summary>V13: loại phiếu yêu cầu của khách (01-CONTRACTS B.10). AccountSupport ⇒ hàng đợi Admin, còn lại ⇒ Manager.</summary>
public enum RequestType { Order, ProductQuestion, AccountSupport, Other }
