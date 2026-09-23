# TASK-12 — CollectionsController bỏ DbContext

| | |
|---|---|
| **Mức độ** | 🟠 HIGH |
| **Nhóm** | Kiến trúc |
| **Phụ thuộc** | TASK-02 |
| **Ước lượng** | 45 phút |

---

## 1. Vấn đề

`backend/WebApi/Controllers/CollectionsController.cs` inject thẳng `ApplicationDbContext` và viết LINQ query ngay trong controller (dòng 11–25). Tầng Presentation biết về chi tiết persistence ⇒ vi phạm Dependency Inversion (Hexagonal Architecture: adapter vào phải đi qua **port**, không chạm adapter ra).

Ngoài ra controller này **không kế thừa `BaseController`** và tự khai `[HttpGet("api/v1/collections")]` với đường dẫn đầy đủ — lệch chuẩn với các controller khác.

---

## 2. File bị ảnh hưởng

| File | Thay đổi |
|---|---|
| `backend/Application/Interfaces/Repositories/IProductRepository.cs` | Thêm 1 method |
| `backend/Infrastructure/Repositories/ProductRepository.cs` | Triển khai method đó |
| `backend/Application/DTOs/Products/CollectionItemDto.cs` | **TẠO MỚI** |
| `backend/WebApi/Controllers/CollectionsController.cs` | Viết lại |

---

## 3. Các bước thực hiện

### Bước 3.1 — `IProductRepository`: thêm port

**BEFORE** (dòng 5–8):
```csharp
public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task UpdateAsync(Product product, CancellationToken ct = default);
```
**AFTER**:
```csharp
public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task UpdateAsync(Product product, CancellationToken ct = default);

    /// <summary>
    /// Danh mục sản phẩm hiển thị cho khách: bỏ bản ghi đã xoá mềm,
    /// sắp xếp sản phẩm nổi bật lên trước, rồi tới mới nhất.
    /// </summary>
    Task<IReadOnlyList<Product>> GetCatalogAsync(CancellationToken ct = default);
```

### Bước 3.2 — `ProductRepository`: triển khai

Thêm method vào cuối class (trước dấu `}` đóng class):

```csharp
    public async Task<IReadOnlyList<Product>> GetCatalogAsync(CancellationToken ct = default) =>
        await _db.Products
            .AsNoTracking()
            .Where(p => !p.IsDeleted)
            .OrderByDescending(p => p.IsHighlight)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync(ct);
```

> Thêm `.AsNoTracking()` — query chỉ đọc, không cần change tracker. Bản cũ trong controller thiếu điều này.

### Bước 3.3 — TẠO `backend/Application/DTOs/Products/CollectionItemDto.cs`

```csharp
namespace Application.DTOs;

/// <summary>
/// Một dòng trong danh mục sản phẩm cho khách hàng.
/// Giữ nguyên tên field như response cũ của GET /api/v1/collections
/// để frontend không phải sửa.
/// </summary>
public record CollectionItemDto(
    string Id,
    string Title,
    string VietnameseTitle,
    string? Price,
    string? LegacyPrice,
    string? Region,
    string? Material,
    string? Image,
    string? Desc,
    string Badge,
    string ProductType);
```

> JSON trả về dùng camelCase (`Program.cs` dòng 146 đặt `JsonNamingPolicy.CamelCase`) nên `Id` → `id`, `VietnameseTitle` → `vietnameseTitle`… **khớp chính xác** response cũ.

### Bước 3.4 — Viết lại `CollectionsController.cs`

**GHI ĐÈ TOÀN BỘ FILE**:

```csharp
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.Interfaces.Repositories;

namespace WebApi.Controllers;

[ApiController]
[Route("api/v1")]
public class CollectionsController : ControllerBase
{
    private readonly IProductRepository _products;

    public CollectionsController(IProductRepository products)
    {
        _products = products;
    }

    /// <summary>GET /api/v1/collections — danh mục sản phẩm cho khách.</summary>
    [HttpGet("collections")]
    public async Task<ActionResult<IReadOnlyList<CollectionItemDto>>> GetAll(CancellationToken ct)
    {
        var items = await _products.GetCatalogAsync(ct);

        var mapped = items.Select(p => new CollectionItemDto(
            Id:              p.Id.ToString(),
            Title:           p.Name,
            VietnameseTitle: p.Name,
            Price:           p.Price,
            LegacyPrice:     p.Price,
            Region:          p.Region,
            Material:        p.Material,
            Image:           p.ImageUrl,
            Desc:            p.Description,
            Badge:           p.IsHighlight ? "Featured" : "",
            ProductType:     p.ProductType.ToString()
        )).ToList();

        return Ok(mapped);
    }
}
```

> Thêm `[ApiController]` và `[Route("api/v1")]` cho khớp chuẩn của `BaseController`, rồi rút gọn attribute thành `[HttpGet("collections")]`. **URL cuối cùng không đổi**: `/api/v1/collections`.
> Không kế thừa `BaseController` vì endpoint này công khai, không cần `CurrentTraveler`.

---

## 4. Bẫy phải tránh

| Bẫy | Hậu quả | Cách tránh |
|---|---|---|
| Quên `[Route("api/v1")]` khi rút gọn `[HttpGet]` | URL thành `/collections` ⇒ **404** ở frontend | Phải có cả hai attribute |
| Đổi tên field trong DTO | Frontend vỡ (đọc `title`, `vietnameseTitle`, `legacyPrice`…) | Giữ nguyên 11 field |
| Đổi thứ tự sắp xếp | Sản phẩm nổi bật không lên đầu nữa | Giữ `IsHighlight` rồi `CreatedAt`, đều DESC |
| Kế thừa `BaseController` | `CurrentTraveler` ném `UnauthorizedException` với khách vãng lai | Kế thừa `ControllerBase` |
| Quên `!p.IsDeleted` | Lộ sản phẩm đã xoá mềm | Giữ trong `GetCatalogAsync` |

---

## 5. Rollback

```powershell
git checkout -- backend/WebApi/Controllers/CollectionsController.cs `
                backend/Application/Interfaces/Repositories/IProductRepository.cs `
                backend/Infrastructure/Repositories/ProductRepository.cs
Remove-Item backend/Application/DTOs/Products/CollectionItemDto.cs
```

---

## 6. Kiểm chứng (Verify)

### 6.1 Build + kiểm tra tĩnh

```powershell
cd C:\Users\Admin\Desktop\ViTale\backend
dotnet build backend.slnx
# → 0 Error(s)

Select-String -Path WebApi\Controllers\CollectionsController.cs -Pattern "ApplicationDbContext|Infrastructure\."
# → phải RỖNG
```

### 6.2 Response phải GIỐNG HỆT bản cũ (so sánh byte-level)

**Trước khi sửa** (hoặc checkout tạm bản cũ), lưu response mẫu:
```powershell
curl.exe -s http://localhost:5000/api/v1/collections | Out-File -Encoding utf8 before.json
```
**Sau khi sửa**:
```powershell
curl.exe -s http://localhost:5000/api/v1/collections | Out-File -Encoding utf8 after.json
Compare-Object (Get-Content before.json) (Get-Content after.json)
# → KHÔNG có dòng khác biệt nào
Remove-Item before.json, after.json
```

Nếu không kịp lưu `before.json`, kiểm tra thủ công response có **đúng 11 key**:
`id, title, vietnameseTitle, price, legacyPrice, region, material, image, desc, badge, productType`

### 6.3 Endpoint vẫn ở đúng URL

```powershell
curl.exe -i http://localhost:5000/api/v1/collections
# → HTTP/1.1 200 OK

curl.exe -i http://localhost:5000/collections
# → HTTP/1.1 404 Not Found  (đúng — không được lộ ra URL sai)
```

### 6.4 Không làm hỏng frontend

```powershell
cd C:\Users\Admin\Desktop\ViTale\frontend
npm run build
npm test
# → không tăng số lỗi
```

---

## 7. Commit

```
refactor(api): route the collections endpoint through IProductRepository

CollectionsController injected ApplicationDbContext and queried it
directly, leaking the persistence adapter into the presentation layer.

- Add IProductRepository.GetCatalogAsync as the outbound port
- Introduce CollectionItemDto with field names identical to the previous
  anonymous object, so the JSON contract is unchanged
- Give the controller [ApiController] + [Route("api/v1")] to match the rest
  of the API; the public URL stays /api/v1/collections

Refs: HIGH-3
```
