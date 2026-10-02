using Domain.Entities;

namespace Application.Interfaces.Services;

public interface IErrorLogWriter
{
    /// <summary>Ghi 1 dòng log lỗi. KHÔNG BAO GIỜ ném exception (log hỏng không được làm hỏng request).</summary>
    Task WriteAsync(AppErrorLog entry, CancellationToken ct = default);
}