using Microsoft.EntityFrameworkCore;

namespace WebApi.Controllers.Admin;

/// <summary>
/// V29: chuẩn phân trang cho MỌI endpoint danh sách admin:
/// - client gửi ?page=…&pageSize=… (10/20/50/100, mặc định 20);
/// - server trả { items, total, page, pageSize }.
/// Dùng extension <c>ToPagedAsync</c> để áp dụng nhanh cho các IQueryable.
/// Truy vấn phải có OrderBy ổn định trước Skip/Take.
/// </summary>
public sealed record PageRequest(int Page, int PageSize)
{
    private static readonly HashSet<int> AllowedPageSizes = new() { 10, 20, 50, 100 };

    public static PageRequest From(int? page, int? pageSize)
    {
        var p = Math.Max(1, page ?? 1);
        var ps = pageSize ?? 20;
        var safe = AllowedPageSizes.Contains(ps) ? ps : 20;
        return new PageRequest(p, safe);
    }

    public int Skip => (Page - 1) * PageSize;
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public static class PagingExtensions
{
    /// <summary>
    /// Cắt trang với <see cref="PageRequest"/>. Truy vấn nên có OrderBy trước đó.
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> q, PageRequest p, CancellationToken ct) =>
        new(
            Items: await q.Skip(p.Skip).Take(p.PageSize).ToListAsync(ct),
            Total: await q.CountAsync(ct),
            Page: p.Page,
            PageSize: p.PageSize);
}