# TASK-P03a — Backend: mỗi sản phẩm có đúng 1 model 3D (Product.modelId → Character)

## Bối cảnh

Hiện Product có thể có nhiều Character link qua `characters.product_id` (FK nullable, không unique).
Trong seed, character "Nàng Mai" (id `11111111-...-001`, model cũ `/models/avatar.glb`) được link với
Product Nàng Tấm (`HanoiDollProductId`). DollToken của dev traveler trỏ tới Product Nàng Tấm, nhưng model
hiện dùng vẫn là `avatar.glb` (cũ), không phải `nangtam.glb` (mới đã được thêm vào
`frontend/public/models/nangtam.glb`).

User yêu cầu:
- Mỗi sản phẩm có **đúng 1 model**.
- Model được xác định qua 1 FK rõ ràng (`Product.modelId`).
- Admin chọn Character model cho từng Product Doll trong form admin.

## Mục tiêu

1. Thêm cột `model_id` (Guid?, FK → `characters.id`) trên bảng `products`. Unique index lọc
   `model_id IS NOT NULL` để đảm bảo 1 Product có tối đa 1 Character (1 model).
3. Sửa seed: link Product Nàng Tấm với Character mới (Nàng Tấm, model `/models/nangtam.glb`) qua
   `products.model_id`. Giữ `characters.product_id` cho tương thích ngược (admin có thể đã set).
3. Admin form Doll: thêm dropdown chọn Character (model) — khi chọn, lưu `Product.model_id`.
4. Admin endpoint `GET products/{id}` và `GET products` trả thêm `modelId`.
5. Query hiện đang dùng `Character.ProductId == doll.Id` (chỉ ở `AdminController.GetDolls`) vẫn chạy
   được vì cột `characters.product_id` vẫn còn, nhưng ưu tiên `products.model_id` cho doll listing mới.

## File được sửa / tạo

### Backend
- `backend/Domain/Entities/Product.cs` — thêm `ModelId` + navigation `Model` (Character).
- `backend/Domain/Entities/Character.cs` — thêm navigation `ProductAsModel` (Product).
- `backend/Application/DTOs/Admin/CreateProductRequest.cs`, `UpdateProductRequest.cs` — thêm `ModelId` (Guid?).
- `backend/Application/DTOs/Admin/CreateCharacterRequest.cs`, `UpdateCharacterRequest.cs` — giữ nguyên (vẫn nhận `ProductId` optional).
- `backend/Infrastructure/Persistence/ApplicationDbContext.cs` — map cột `model_id`, FK + unique index, navigation.
- `backend/Infrastructure/Persistence/DatabaseSeeder.cs` — seed Character mới + set `products.model_id`.
- `backend/Infrastructure/Migrations/<timestamp>_LinkProductModel.cs` (+ Designer + snapshot) — migration mới.
- `backend/WebApi/Controllers/AdminController.cs` — `GetProduct`, `GetProducts`, `CreateProduct`, `UpdateProduct` trả/nhận `ModelId`. Trang admin form cần danh sách Character để chọn — endpoint `GET admin/characters` đã có sẵn (line 261). **KHÔNG** thêm endpoint mới.
- `backend/WebApi/Controllers/CollectionsController.cs` — nếu API công khai cần trả `modelUrl` / `modelId` (xem bước 7).
- `backend/WebApi.IntegrationTests/AdminProductImagesTests.cs` (mở rộng) — test set ModelId qua form.

## Các bước

#### 1. `Product.cs`
- Thêm `public Guid? ModelId { get; private set; }` (private set).
- Thêm `public virtual Character? Model { get; private set; }` (navigation).
- Thêm method `void SetModel(Guid? modelId)` — null = xoá link, có giá trị = gán (FK tới Character tồn tại). Validate character tồn tại + chưa bị xoá mềm — nếu không hợp lệ → ArgumentException. KHÔNG cho set nếu modelId đã được dùng bởi Product khác (ngoại trừ chính Product này) → 409 / ArgumentException tương ứng (chính sách unique do DB, nhưng check trước để trả lỗi đẹp).

#### 2. `Character.cs`
- Thêm navigation `public virtual ICollection<Product> ProductsAsModel { get; private set; } = new List<Product>();`.

#### 3. `ApplicationDbContext.OnModelCreating`
- Trong `modelBuilder.Entity<Product>(...)`:
  - `e.Property(x => x.ModelId).HasColumnName("model_id").IsRequired(false);`
  - `e.HasOne(x => x.Model).WithMany(c => c.ProductsAsModel).HasForeignKey(x => x.ModelId).IsRequired(false).OnDelete(DeleteBehavior.SetNull);`
  - Unique index: `e.HasIndex(x => x.ModelId).IsUnique().HasDatabaseName("idx_products_model_id").HasFilter("model_id IS NOT NULL");`
- Trong `modelBuilder.Entity<Character>(...)`:
  - KHÔNG thay đổi `Character.ProductId` (vẫn là FK nullable như cũ).
- Lưu ý: nếu Product có `model_id` trỏ tới Character cũ, nhưng Character có `product_id` trỏ ngược tới Product khác → đó là mối quan hệ legacy, không xung đột FK (cả hai đều nullable).

#### 4. Migration mới
- Tên: `LinkProductModel` (timestamp auto).
- Up:
  - `AddColumn model_id (Guid, nullable)` trên `products`.
  - `CreateIndex IX_products_model_id unique filter "model_id IS NOT NULL"`.
  - `CreateForeignKey FK_products_characters_model_id`.
- Down: ngược lại.

#### 5. `DatabaseSeeder.cs`
- **Trước** khi `SeedProductsAsync`, thêm hàm `SeedNangTamCharacterAsync`:
  - Insert Character mới id = `NangTamCharacterId = 99999999-...-001` (Guid mới, không xung đột),
    name = "Nàng Tấm", region = "VN-HN", model_url = "/models/nangtam.glb".
  - Idempotent: `ON CONFLICT (id) DO UPDATE SET name=..., model_url=...`.
- Trong `SeedProductsAsync`:
  - **Thay** `UPDATE characters SET product_id = ...` (line 505-508) bằng:
    `UPDATE products SET model_id = {0} WHERE id = {1} AND model_id IS NULL` (chỉ set khi admin chưa gán).
  - Vẫn giữ `characters.product_id` link cho tương thích ngược với AdminController.GetDolls cũ.
- Seed DevDollToken vẫn dùng `HanoiDollProductId` (giữ nguyên id, chỉ đổi cách load Model).

#### 6. Admin DTO + endpoint
- `CreateProductRequest`/`UpdateProductRequest`: thêm `Guid? ModelId`.
- `AdminController.CreateProduct` / `UpdateProduct`: nhận `req.ModelId`, gọi `product.SetModel(req.ModelId)`.
  - `GetProduct`, `GetProducts`: trả `modelId` trong projection.
- `GetProduct` validation: nếu `modelId` không tồn tại → 400.
- MapProductDetail: thêm `p.ModelId`.
- Khi `SetModel` thất bại (modelId đang được Product khác dùng, hoặc Character không tồn tại) → 400 `{ message }`.

#### 7. Collection công khai (`CollectionsController`)
- `GetBySlug` (`ProductDetailDto`): thêm `string? ModelUrl` (join Character theo `product.ModelId`).
- `GetAll` (`CollectionItemDto`): KHÔNG cần thêm (chỉ là danh sách, model là chi tiết).

#### 8. Frontend
- `frontend/src/app/admin/products/page.tsx`:
  - Trong nhóm "Trang chi tiết búp bê", thêm dropdown "Model 3D" (select từ `GET /admin/characters`).
  - Cột "Model" trong bảng danh sách (tên Character hoặc "(chưa gán)").
- `frontend/src/app/admin/products/page.tsx`: trong `handleSave`, gửi `modelId: editingProduct.modelId || null` cùng các trường Doll khác.

#### 9. Tests
- `backend/WebApi.IntegrationTests/AdminProductImagesTests.cs` mở rộng (hoặc file mới):
  - Tạo Character, set Product.ModelId, GET trả đúng modelId.
  - Set Product.ModelId trùng với Product khác → 400.
  - Set ModelId không tồn tại → 400.
- `backend/Domain.Tests/Entity/ProductModelLinkTests.cs` (mới, nếu cần) — unit test cho `Product.SetModel`.

## Kiểm chứng

- `dotnet build` 0 lỗi.
- `dotnet test` PASS; test mới ≥ 3.
- `npm run lint && npm run build` PASS.
- Tay thức: sửa Nàng Tấm trong admin → chọn Character "Nàng Tấm" → lưu → vào chat assistant 3D → model hiện ra là Nàng Tấm (không phải avatar cũ).

## Commit

`feat(dolls): P03a mỗi sản phẩm có đúng 1 model 3D qua Product.modelId`

## Dừng lại

Báo cáo, chờ xác nhận.