# TASK-P01 — Backend: mở rộng Product + bảng product_images + migration

## Đọc trước
`DOLLS-BRIEF.md` mục 9. `AGENTS.md` mục "Quy ước code". `P00-REPORT.md`.

## File được sửa / tạo
- `backend/Domain/Entities/Product.cs` (sửa)
- `backend/Domain/Entities/ProductImage.cs` (mới)
- `backend/Domain/ValueObjects/LocalizedText.cs` (mới) — record `LocalizedText(string En, string Vi)`
- `backend/Domain/ValueObjects/OutfitItem.cs` (mới) — record `OutfitItem(string Name, string? Note)`
- `backend/Infrastructure/Persistence/ApplicationDbContext.cs` (sửa: cấu hình cột + DbSet `ProductImages`)
- `backend/Infrastructure/Migrations/<timestamp>_AddDollDetailFields.cs` + `.Designer.cs` + snapshot (sinh bằng `dotnet ef`)
- `backend/Domain.Tests/Entities/ProductDetailTests.cs` (mới)
Nếu thư mục `ValueObjects` chưa có → tạo. Nếu project test Domain tên khác → dùng tên thật, ghi vào báo cáo.

## Các bước
1. `Product.cs`: thêm các thuộc tính ở DOLLS-BRIEF mục 9, `private set`. Kiểu:
   `string? Slug, NameVi, SubtitleEn, SubtitleVi, DescriptionVi, StoryEn, StoryVi, StampText, CareEn, CareVi, MaterialVi`;
   `IReadOnlyList<OutfitItem> OutfitEn, OutfitVi` (mặc định rỗng); `IReadOnlyList<LocalizedText> Accessories` (mặc định rỗng);
   `decimal? HeightCm`; `int? WeightGrams`; navigation `ICollection<ProductImage> Images`.
2. Thêm method `UpdateDetails(...)` nhận tất cả trường trên (tham số nullable = không đổi; chuỗi rỗng "" = xoá về null).
   Kiểm tra: slug khớp regex `^[a-z0-9]+(-[a-z0-9]+)*$` và ≤ 80 ký tự; `StampText` ≤ 24; `HeightCm` 1–200; `WeightGrams` 1–5000.
   Sai → `ArgumentException` (theo cách `Create` đang làm).
3. Thêm `AddImage(url, altEn, altVi, captionEn?, captionVi?)` (sort_order = max+1), `RemoveImage(Guid imageId)`,
   `ReorderImages(IReadOnlyList<Guid> orderedIds)` (danh sách phải chứa đúng các id hiện có, sai → ArgumentException).
   `altEn`/`altVi` bắt buộc, ≤ 200.
4. `ProductImage.cs`: entity như DOLLS-BRIEF mục 9, `Id = Guid.CreateVersion7()`, constructor protected cho EF,
   factory `internal static Create(...)` chỉ gọi từ `Product`.
5. `ApplicationDbContext`: map từng cột bằng `HasColumnName("snake_case")` đúng tên ở mục 9.
   `OutfitEn/OutfitVi/Accessories` → jsonb (dùng `.HasColumnType("jsonb")` + value converter System.Text.Json,
   kèm `ValueComparer` để EF phát hiện thay đổi). Unique index `idx_products_slug` lọc `slug IS NOT NULL`.
   `product_images`: FK cascade, index `(product_id, sort_order)`.
6. Sinh migration (chạy từ `backend/`):
   `dotnet ef migrations add AddDollDetailFields --project Infrastructure --startup-project WebApi`
   Mở file migration đọc lại: chỉ được có AddColumn cho `products`, CreateTable `product_images`, CreateIndex.
   Có DropColumn/DropTable nào → DỪNG, báo cáo.
7. `dotnet ef database update --project Infrastructure --startup-project WebApi`.
8. Test (xUnit + FluentAssertions 7.0.0): slug hợp lệ/không hợp lệ; `UpdateDetails("")` xoá về null;
   AddImage tăng sort_order; ReorderImages sai danh sách → ném lỗi; RemoveImage id lạ → ném lỗi.

## Không được làm
Không đổi tên/xoá cột cũ (`name`, `description`, `material`, `image_url`…). Không sửa migration cũ. Không đụng API/DTO (để P02).

## Kiểm chứng
- `dotnet build backend.slnx` 0 lỗi; `dotnet test backend.slnx` PASS, số test ≥ baseline P00 + test mới.
- `docker exec -it vitale_db psql -U postgres -d vitale_db -c "\d products"` thấy đủ cột mới;
  `-c "\d product_images"` thấy bảng.
- `.\scripts\verify.ps1` PASS.

## Commit
`feat(dolls): P01 thêm trường chi tiết búp bê và bảng product_images`

## Dừng lại
Báo cáo, chờ xác nhận.
