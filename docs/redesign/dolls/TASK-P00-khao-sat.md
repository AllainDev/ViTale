# TASK-P00 — Khảo sát (KHÔNG sửa code)

## Mục tiêu
Xác minh các giả định của bộ kế hoạch trước khi sửa. Kết quả ghi vào `docs/redesign/dolls/P00-REPORT.md`.

## File được sửa
Chỉ tạo mới: `docs/redesign/dolls/P00-REPORT.md`, `docs/redesign/dolls/FINDINGS.md` (tạo rỗng có tiêu đề).

## Việc cần kiểm tra — ghi "ĐÚNG" hoặc "KHÁC: <thực tế>" cho từng mục
1. `frontend/src/components/Canvas.tsx`: khối màn hình `activeScreen === 'collections'` (khoảng dòng 450–515)
   render danh sách từ `apiProducts` / `ALL_PRODUCTS`, có `data-testid="product-card"`, `product-title`, `product-price`.
   Ghi lại số dòng bắt đầu/kết thúc chính xác của khối.
2. `frontend/src/components/CanvasWrapper.tsx`: effect đồng bộ `?screen=` giữ nguyên các tham số khác của URL.
3. `frontend/src/types.ts`: `ActiveScreen` có giá trị `collections` và `contact`.
4. `backend/Domain/Entities/Product.cs`: các thuộc tính hiện có (liệt kê). Có `Slug` chưa? (kỳ vọng: CHƯA).
5. `backend/Application/DTOs/Products/CollectionItemDto.cs`: liệt kê các trường.
6. `backend/WebApi/Controllers/CollectionsController.cs`: chỉ có `GET collections`? Có endpoint theo id/slug chưa?
7. `backend/Infrastructure/Persistence/DatabaseSeeder.cs`: `HanoiDollProductId = 44444444-0000-0000-0000-000000000001`,
   tên đang seed "Búp Bê Thăng Long"; `DollToken` của `dev@vitale.vn` trỏ tới id này.
8. `backend/Infrastructure/Persistence/ApplicationDbContext.cs`: cấu hình `Entity<Product>` dùng `HasColumnName` snake_case.
9. Migration mới nhất trong `backend/Infrastructure/Migrations/` (tên file).
10. `backend/WebApi/Controllers/AdminController.cs`: các endpoint `admin/products` (GET/POST/PUT/DELETE, upload ảnh) —
    liệt kê route + request DTO.
11. `frontend/src/app/admin/products/page.tsx`: form có những trường nào.
12. Form Liên hệ trong `Canvas.tsx`: các `option` của select loại yêu cầu (kỳ vọng `general`, `press`, `support`).
    Có đọc tham số URL nào để điền sẵn không?
13. `frontend/e2e/showcase.spec.ts`: regex tiêu đề đang kiểm tra.
14. `frontend/public/images/dolls/nang-tam/` có đủ 7 file webp liệt kê trong README.
15. Các component tái dùng có tồn tại và props của chúng: `ui/HeritageStamp`, `ui/BrocadeBand` (palette nào có),
    `ui/DongSonDrum`, `ui/Button`, `ui/SectionTitle`, `site/RevealObserver`, `lib/formatVnd.displayVnd`.
16. Chạy baseline, ghi kết quả (PASS/FAIL + số test):
    `cd frontend && npm run lint && npm run build && npx jest` ;
    `cd backend && dotnet build backend.slnx && dotnet test backend.slnx`.

## Kiểm chứng
`git status` chỉ thấy 2 file mới trong `docs/redesign/dolls/`.

## Commit
`docs(dolls): P00 khảo sát hiện trạng trang Búp bê`

## Dừng lại
Gửi tóm tắt mục nào KHÁC kỳ vọng. Chờ xác nhận.
