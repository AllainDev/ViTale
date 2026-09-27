# P00-REPORT — Khảo sát hiện trạng trang Búp bê (2026-09-28)

| # | Mục | Kết quả |
|---|---|---|
| 1 | Khối collections trong `Canvas.tsx` | ĐÚNG. Dòng **453–514** (`<div style={{ display: activeScreen === 'collections' ...`), kết thúc ngay trước comment `SCREEN 3: AI PASSPORT` (dòng 515–517). Có `data-testid` `product-card`, `product-title`, `product-price`. Fetch `apiProducts` ở dòng 320–330, fallback `ALL_PRODUCTS`. |
| 2 | `CanvasWrapper.tsx` giữ tham số URL khác | ĐÚNG (dòng 42–55, `new URLSearchParams(params)`). Chưa xoá `doll` → P04 bước 7. |
| 3 | `ActiveScreen` có `collections`, `contact` | ĐÚNG (`types.ts` dòng 34). |
| 4 | `Product.cs` | Thuộc tính: Id, Name, Description, Material, Price, IsHighlight, IsDeleted, Sku, ProductType, ImageUrl, Region, CreatedAt, DollTokens, Characters, RegionEntity, RegionId. **Chưa có `Slug`** (đúng kỳ vọng). Có `Create`, `Update`, `LinkRegion`, `UpdateImageUrl`, `MarkAsDeleted`. |
| 5 | `CollectionItemDto` | Id, Title, VietnameseTitle, Price, LegacyPrice, Region, Material, Image, Desc, Badge, ProductType. |
| 6 | `CollectionsController` | Chỉ có `GET collections`. Chưa có endpoint theo id/slug. Không có `[Authorize]`. |
| 7 | Seeder | ĐÚNG. `HanoiDollProductId = 44444444-0000-0000-0000-000000000001`, tên "Búp Bê Thăng Long", DollToken của dev traveler trỏ tới id này (dòng 105–116). Seed bằng `ExecuteSqlRawAsync ... ON CONFLICT (id) DO UPDATE SET name = EXCLUDED.name`. File thật: `backend/Infrastructure/Persistence/DatabaseSeeder.cs`. |
| 8 | `ApplicationDbContext` | ĐÚNG, `backend/Infrastructure/Persistence/ApplicationDbContext.cs` dòng 108+, mọi cột `HasColumnName` snake_case. |
| 9 | Migration mới nhất | `20260926162659_AddHanoiKnowledgeSearchVector`. |
| 10 | Admin products API | `GET products` (165), `GET products/doll-options` (195), `POST products` (208), `PUT products/{id}` (229), `DELETE products/{id}` (249), `POST upload-product-image` (96), `GET upload-presigned-url` (138). Request: `CreateProductRequest(Name, Region, ProductType, Sku?, Description?, Material?, Price?, ImageUrl?, IsHighlight)`, `UpdateProductRequest(Name, Region, Sku?, Description?, Material?, Price?, ImageUrl?, IsHighlight)` trong `Application/DTOs/Admin/`. **KHÁC:** không có `GET products/{id}` → P03 bước 5 phải thêm. |
| 11 | Form admin | Loại SP (Doll/PassportCover), Tên, Khu vực, Giá, Chất liệu, SKU, Mô tả, Hình ảnh. |
| 12 | Form Liên hệ | Option: `general`, `press`, `support`. Không đọc tham số URL. **KHÁC:** `handleContactSubmit` (dòng 387) chỉ hiện toast, KHÔNG gửi lên server → P07 bước 4 không cần sửa backend. |
| 13 | e2e showcase | Regex `/Old crafts, new discoveries|Nghề xưa, khám phá mới/i` (2 chỗ). |
| 14 | Ảnh `public/images/dolls/nang-tam/` | ĐÚNG, đủ 7 file. |
| 15 | Component tái dùng | Có đủ. `HeritageStamp{label,size,collected,animate,animateOnHover,tone,ariaLabel}` — chữ chạy vòng = `"<LABEL> • VITALE • "` lặp lại; `BrocadeBand{palette:'brand'\|'hmong'\|'thai'\|'ede'\|'kinh', cell}`; `DongSonDrum{size,opacity}`; `Button{variant:'primary'\|'secondary'\|'soft', fullWidth}`; `SectionTitle{title,scriptVi,description,onDark,align,id,as}`; `RevealObserver`; `displayVnd(input, locale)`. |
| 16 | Baseline build/test | **CHƯA CHẠY ĐƯỢC** trong môi trường Cowork: VM không có `dotnet`/`docker`, `node_modules` cài cho Windows (`@next/swc-win32-x64-msvc`). → Chạy baseline trên máy Windows (xem FINDINGS F1) trước P01. |

Project test backend: `Domain.Tests`, `Application.Tests`, `WebApi.IntegrationTests`.

## Quyết định chủ dự án (2026-09-28)
- Mục 8 #9: **ẩn** sản phẩm không phải búp bê trên trang Búp bê.
