# TASK-P02 — Backend: seed Nàng Tấm + API danh sách/chi tiết

## Đọc trước
`DOLLS-BRIEF.md` mục 2, 8, 9. `P00-REPORT.md` mục 5–7.

## File được sửa / tạo
- `backend/Infrastructure/Persistence/DatabaseSeeder.cs` (sửa `SeedProductsAsync`)
- `backend/Application/DTOs/Products/CollectionItemDto.cs` (sửa — CHỈ thêm trường, giữ thứ tự trường cũ)
- `backend/Application/DTOs/Products/ProductDetailDto.cs` (mới) + `ProductImageDto.cs`, `OutfitItemDto.cs`, `LocalizedTextDto.cs`
- `backend/Application/Interfaces/Repositories/IProductRepository.cs` (thêm `GetBySlugWithImagesAsync`, sửa `GetCatalogAsync` để kèm Images)
- `backend/Infrastructure/Repositories/ProductRepository.cs`
- `backend/WebApi/Controllers/CollectionsController.cs`
- Test: `backend/WebApi.Tests/...CollectionsControllerTests.cs` hoặc project integration test đang có (xem P00) — thêm test.

## Các bước
1. **Seed — giữ đúng id `44444444-0000-0000-0000-000000000001`** (DollToken của `dev@vitale.vn` đang trỏ tới; tài khoản dev
   PHẢI luôn có búp bê mở khoá sẵn). Đổi nội dung sản phẩm này thành Nàng Tấm:
   - `name` = "Nàng Tấm", `name_vi` = "Nàng Tấm", `slug` = "nang-tam", `region` giữ "Hà Nội", `product_type` = Doll,
     `is_highlight` = true, `price` = NULL (DOLLS-BRIEF mục 8 #1), `stamp_text` = "QUAN HỌ".
   - `subtitle_en` = "AI travel companion · Hand-crocheted in Vietnam"; `subtitle_vi` = "Bạn đồng hành AI · Móc tay tại Việt Nam".
   - `description` (EN) / `description_vi`: 2 câu hook — lấy câu đầu của câu chuyện ở DOLLS-BRIEF mục 2.
   - `story_en` / `story_vi`: đúng nguyên văn DOLLS-BRIEF mục 2.
   - `material` = "Organic yarn", `material_vi` = "Len hữu cơ".
   - `outfit_en` = `outfit_vi` = mảng tên (không note): "Nón quai thao", "Áo tứ thân", "Yếm", "Thắt lưng lụa", "Hoa sen".
   - `accessories` = `[{en:"Nàng Tấm doll",vi:"Búp bê Nàng Tấm"},{en:"Quai thao hat",vi:"Nón quai thao"},{en:"Crocheted lotus",vi:"Hoa sen móc len"},{en:"Nàng Tấm gift box with window",vi:"Hộp quà Nàng Tấm có cửa sổ"}]`
     + comment C# `// CẦN XÁC NHẬN: có kèm nón lá không`.
   - `image_url` = "/images/dolls/nang-tam/nang-tam-trong-hop.webp" (ảnh sản phẩm hoàn chỉnh = ảnh bìa).
   - `product_images` (xoá ảnh cũ của id này rồi chèn lại, để seed chạy nhiều lần không nhân đôi), đúng thứ tự:
     1. `nang-tam-trong-hop.webp` — EN "Nàng Tấm doll in her quai thao hat, standing in her windowed ViTale gift box decorated with lotus flowers and the Turtle Tower" / VI "Búp bê Nàng Tấm đội nón quai thao, đứng trong hộp quà ViTale có cửa sổ, trang trí hoa sen và Tháp Rùa"; caption "In her gift box" / "Trong hộp quà"
     2. `nang-tam-non-quai-thao.webp` — EN "Nàng Tấm doll wearing a flat quai thao hat, holding a pink lotus" / VI "Búp bê Nàng Tấm đội nón quai thao, tay cầm hoa sen hồng"; caption "With her quai thao hat" / "Với nón quai thao"
     3. `nang-tam-non-la.webp` — "Nàng Tấm wearing a conical nón lá" / "Nàng Tấm đội nón lá"; caption "With a conical hat" / "Với nón lá"
     4. `nang-tam-non-quai-thao-hoa-tiet.webp` — "Quai thao hat stitched with red thread, lotus in full bloom" / "Nón quai thao khâu chỉ đỏ, hoa sen nở"; caption "Detail of the hat" / "Cận cảnh chiếc nón"
     5. `nang-tam-khong-non.webp` — "Nàng Tấm without her hat, showing her long braid and áo tứ thân" / "Nàng Tấm không đội nón, lộ tóc tết dài và áo tứ thân"; caption "Without a hat" / "Không đội nón"
   - Seeder hiện dùng `ExecuteSqlRawAsync ... ON CONFLICT (id) DO UPDATE SET name = EXCLUDED.name` → sửa để UPDATE tất cả cột
     nêu trên (hoặc chuyển sang dùng entity + `UpdateDetails`, tuỳ cách nào ít rủi ro hơn — ghi lý do trong báo cáo).
   - Các sản phẩm không phải búp bê đang seed: GIỮ NGUYÊN.
2. **DTO danh sách**: thêm vào cuối `CollectionItemDto`: `string? Slug, string? NameVi, string? SubtitleEn, string? SubtitleVi,
   string? StampText, string? SecondaryImage, bool IsHighlight`. Controller map đủ; `SecondaryImage` = ảnh sort_order thứ 2.
3. **DTO chi tiết** `ProductDetailDto` theo DOLLS-BRIEF mục 9. Nếu `Images` rỗng mà có `ImageUrl` → 1 ảnh với alt = tên.
4. **Endpoint** `GET /api/v1/collections/{slug}` (`[AllowAnonymous]` giống endpoint danh sách):
   slug không khớp regex → 400; không có / đã xoá mềm → 404 `{ message: "Doll not found" }`; OK → 200.
   Application KHÔNG tham chiếu EF: truy vấn nằm trong `ProductRepository`.
   Thêm header `Cache-Control: public, max-age=60` cho cả 2 endpoint collections.
5. **Test**: list trả `slug = "nang-tam"` và `isHighlight = true` cho sản phẩm seed; detail 200 có 5 ảnh đúng thứ tự, ảnh đầu là `nang-tam-trong-hop.webp`;
   slug lạ → 404; slug "NANG TAM" → 400.

## Kiểm chứng
- `dotnet build` / `dotnet test` PASS. `.\scripts\verify.ps1` PASS.
- Chạy WebApi, `curl http://localhost:5000/api/v1/collections/nang-tam` → JSON có `images` 5 phần tử, `price: null`.
- `curl http://localhost:5000/api/v1/collections` → vẫn có các trường cũ (`title`, `vietnameseTitle`, `price`, `image`, `desc`, `badge`, `productType`).
- Đăng nhập `dev@vitale.vn` → trợ lý 3D vẫn mở được (DollToken còn liên kết).

## Commit
`feat(dolls): P02 seed Nàng Tấm và API chi tiết búp bê theo slug`

## Dừng lại
Báo cáo, chờ xác nhận.
