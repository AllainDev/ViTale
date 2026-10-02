# TASK-V29 — Phân trang thống nhất cho MỌI danh sách admin (backend + frontend)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 5 (bổ sung — chạy cuối) |
| Phụ thuộc | V28 |
| Effort | M (nhiều file, mỗi file đổi ít) |
| Xử lý | D16 |

## 1. Mục tiêu (kiểm được)
1. Mọi endpoint danh sách `/api/v1/admin/**` nhận `page`, `pageSize` (10/20/50/100, mặc định 20) và trả `{ items, total, page, pageSize }`.
2. Mọi trang danh sách admin dùng `AdminPagination`, đồng bộ URL, không tải toàn bảng rồi lọc ở trình duyệt.
3. Có test tự động bắt endpoint danh sách mới viết sai chuẩn.

## 2. Bước 0 — kiểm kê (ghi bảng vào báo cáo trước khi sửa)
```bash
grep -rn "\[HttpGet" backend/WebApi/Controllers/Admin/*.cs
grep -rln "pageSize\|page=" frontend/src/app/admin
```
Lập bảng: endpoint | đã phân trang? | shape trả về (`data` hay `items`) | trang frontend dùng nó | cần sửa gì.
Dự kiến phải sửa (theo hiện trạng trước đợt v2 + các task đã viết): `GET products` (đang trả `data`), `GET regions`, `GET checkpoints`, `GET dolls` (V07 trả mảng), `GET staff` (V15 trả mảng), `GET staff/{id}/sessions`, `GET auth/sessions`, `GET models` (V07, kiểm shape), `GET regions/options` và `GET products/doll-options` (**ngoại lệ**: dùng cho dropdown — giữ trả mảng, ghi chú lý do).

## 3. Chuẩn chung
### Backend — `backend/WebApi/Controllers/Admin/Paging.cs` (TẠO)
```csharp
public sealed record PageRequest(int Page, int PageSize)
{
    private static readonly int[] Allowed = [10, 20, 50, 100];
    public static PageRequest From(int? page, int? pageSize) =>
        new(Math.Max(1, page ?? 1), Allowed.Contains(pageSize ?? 20) ? pageSize!.Value : 20);
    public int Skip => (Page - 1) * PageSize;
}
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public static class PagingExtensions
{
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> q, PageRequest p, CancellationToken ct) =>
        new(await q.Skip(p.Skip).Take(p.PageSize).ToListAsync(ct), await q.CountAsync(ct), p.Page, p.PageSize);
}
```
(Đếm trước hay sau đều được; truy vấn phải có `OrderBy` ỔN ĐỊNH trước khi `Skip` — thêm `.ThenBy(x => x.Id)`.)
Endpoint cũ trả `data`: đổi sang `items` VÀ sửa frontend tương ứng trong cùng task (không giữ alias — chưa production).
### Frontend — `frontend/src/components/admin/AdminPagination.tsx` (TẠO nếu V28 chưa tạo)
```ts
interface AdminPaginationProps { page: number; pageSize: number; total: number; onChange: (page: number, pageSize: number) => void }
```
Hiển thị: "Hiển thị {from}–{to} / {total}" · nút Đầu, Trước, các số trang (tối đa 7 nút, dùng "…"), Sau, Cuối · select "Số dòng" 10/20/50/100 (đổi ⇒ về trang 1).
Nút ≥ 36 px, `aria-label` tiếng Việt, trang hiện tại `aria-current="page"`. `total = 0` ⇒ không render.
Hook `frontend/src/hooks/useAdminPaging.ts`: đọc/ghi `?page=&pageSize=` bằng `useSearchParams` + `router.replace` (không thêm lịch sử mỗi lần đổi trang); giữ các tham số lọc khác.
Thay mọi bộ phân trang tự viết ở trang admin (Trước/Sau cũ ở `accounts`, `products`, `characters`, và các trang V09/V14/V16/V17/V28) bằng component này.

## 4. Test
- Backend `WebApi.IntegrationTests/AdminPagingConventionTests.cs`: danh sách endpoint (bảng bước 0, trừ ngoại lệ) — với mỗi cái gọi `?page=2&pageSize=10` bằng role đúng ⇒ 200, JSON có `items` (mảng ≤ 10), `total`, `page = 2`, `pageSize = 10`; `pageSize=7` ⇒ trả `pageSize = 20`.
- `Paging.cs` unit: `From(null,null)` = (1,20); `From(0,999)` = (1,20); `From(3,50)` = (3,50).
- Frontend `AdminPagination.test.tsx`: total 356, pageSize 20, page 5 ⇒ text "Hiển thị 81–100 / 356"; bấm "Cuối" ⇒ `onChange(18, 20)`; đổi số dòng ⇒ `onChange(1, 50)`; trang 1 ⇒ "Trước" disabled.

## 5. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| backend + frontend build/test | PASS |
| `grep -rn "\.data\b" frontend/src/app/admin --include=*.tsx \| grep -i "total\|items\|res"` | không còn đọc shape `data` cũ |
| Mở từng trang danh sách admin, đổi trang/số dòng, F5 | giữ trang; Network chỉ tải 1 trang |

## 6. Commit
`refactor(admin): V29 phân trang thống nhất cho mọi danh sách admin`
