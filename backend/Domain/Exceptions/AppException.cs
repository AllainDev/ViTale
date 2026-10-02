namespace Domain.Exceptions;

/// <summary>Lỗi nghiệp vụ có mã ổn định cho frontend (01-CONTRACTS mục A). Message là tiếng Anh ngắn, an toàn.</summary>
public class AppException : Exception
{
    public string Code { get; }
    public int Status { get; }
    public object? Details { get; }

    public AppException(string code, int status, string message, object? details = null) : base(message)
    {
        Code = code;
        Status = status;
        Details = details;
    }
}