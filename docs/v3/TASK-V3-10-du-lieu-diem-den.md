# TASK-V3-10 — Backend điểm đến: câu chuyện, ảnh, loại, bán kính tới 5 km + API công khai theo tỉnh

| Mục | Giá trị |
|---|---|
| Giai đoạn | 2 |
| Phụ thuộc | V3-00 |
| Effort | H |
| Xử lý | E5, FINDINGS V3-010 |
| Skill | `database-migrations`, `postgres-patterns`, `contract-first`, `csharp-testing` |

## 1. Mục tiêu (kiểm được)
1. Điểm check-in (`checkpoints`) mang đủ nội dung điểm đến theo `01-CONTRACTS.md`: loại, tóm tắt + câu chuyện EN/VI, nguồn, thứ tự, công khai; bảng ảnh `checkpoint_images`.
2. Bán kính cho phép **50–5000 m**; tạo mới không truyền bán kính ⇒ lấy mặc định theo loại (150/400/1500/3000).
3. API công khai `GET /api/v1/destinations/provinces` và `…/provinces/{provinceCode}` (chỉ điểm `is_published`, có cache).
4. Manager CRUD được ảnh điểm đến (upload R2 presigned, prefix `destinations/`, tự sinh ảnh nhỏ).
5. Thuật toán check-in V18 không đổi hành vi (test cũ vẫn xanh).

## 2. Hiện trạng
- `Domain/Entities/Checkpoint.cs`: `Name`, `NameVi`, `Latitude/Longitude` (decimal), `Radius` (10–1000), `RegionId` → `Region.ProvinceCode` (34 mã, vd `HN`, `LCAI`, `KH` — khớp `id` trong `frontend/src/data/vnMap34.json`), `StoryChapterId`, `StoryAssetUrl`, `IsActive`.
- Admin: `WebApi/Controllers/Admin/ContentController.cs` (`checkpoints`, `regions`, phân trang D16).
- Công khai: `GamificationController` (`all-checkpoints`, `checkpoints/nearby`, `checkin`).
- Upload R2 presigned + xác minh: V08 (`ModelsController.cs`) — tái dùng service ký URL, KHÔNG viết lại.

## 3. Phạm vi file
`Domain/Entities/Checkpoint.cs` (+ test `Domain.Tests`), TẠO `Domain/Entities/CheckpointImage.cs`, TẠO `Domain/Enums/PlaceType.cs`, `Infrastructure/Persistence/ApplicationDbContext.cs`, migration `CheckpointDestinationContent`, `Application/DTOs/Admin/CreateCheckpointRequest.cs`, `PatchCheckpointRequest.cs`, TẠO `Application/DTOs/Destinations/*`, TẠO `Application/Interfaces/Services/IDestinationService.cs`, `Infrastructure/Services/DestinationService.cs`, `WebApi/Controllers/Admin/ContentController.cs`, TẠO `WebApi/Controllers/DestinationsController.cs`, `WebApi/Program.cs` (DI), test `WebApi.IntegrationTests/DestinationsTests.cs`, `frontend/src/lib/adminApi.ts` hoặc file API admin checkpoint đang dùng (chỉ thêm kiểu + hàm, UI ở V3-18), TẠO `frontend/src/lib/destinationsApi.ts`.

## 4. Các bước
1. `PlaceType` (`Spot|Complex|Town|Vast`) + `DefaultRadius(PlaceType)` = 150/400/1500/3000. Lưu DB dạng text thường (`spot`…), CHECK constraint.
2. `Checkpoint`: thêm thuộc tính theo hợp đồng; `Create`/`UpdateRadius` đổi giới hạn 50–5000; thêm `UpdateContent(...)`, `Publish()/Unpublish()`; `Publish` yêu cầu: có `RegionId` có `ProvinceCode`, có `story_en` + `story_vi`, có ≥ 1 ảnh ⇒ không thì lỗi nghiệp vụ `DESTINATION_INCOMPLETE` (thêm vào bảng mã lỗi của `01-CONTRACTS.md` trong cùng commit).
3. Migration: thêm cột (default an toàn cho dữ liệu cũ: `place_type='spot'`, `is_published=false`), đổi CHECK bán kính, CHECK tọa độ, tạo `checkpoint_images`. Điểm cũ có bán kính 10–49 m ⇒ migration nâng lên 50 (ghi số dòng bị đổi vào báo cáo).
4. `DestinationService` công khai: nhóm theo `ProvinceCode`, chọn ngôn ngữ theo `lang` (thiếu VI ⇒ dùng EN, như P10), sắp xếp `sort_order` rồi tên. `Cache-Control: public, max-age=300`.
5. Ảnh: `POST …/checkpoints/{id}/images/upload-url` (presigned PUT, ≤ 8 MB, `image/jpeg|png|webp`) ⇒ client PUT ⇒ `POST …/images` xác minh object + đọc kích thước. Ảnh nhỏ: frontend tự resize 480 px bằng `<canvas>` trước khi upload bản thứ hai (không thêm thư viện xử lý ảnh vào backend). `credit` + `license` bắt buộc.
6. Admin PATCH `…/checkpoints/reorder` 1 transaction.

## 5. Test
- Domain: bán kính 49 ⇒ lỗi, 5000 ⇒ ok, 5001 ⇒ lỗi; mặc định theo loại; `Publish` thiếu ảnh ⇒ lỗi.
- Integration: `GET /destinations/provinces` chỉ đếm điểm published; `…/provinces/XX` ⇒ 404; `lang=vi` thiếu bản VI ⇒ trả EN; Admin role ⇒ 403 ở API ảnh; các test check-in V18 vẫn PASS.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet ef migrations has-pending-model-changes --project Infrastructure --startup-project WebApi` | không còn thay đổi chưa có migration |
| build + test | PASS |
| `curl localhost:5000/api/v1/destinations/provinces?lang=vi` | JSON đúng hợp đồng |

## 7. Commit
`feat(destinations): V3-10 nội dung điểm đến, ảnh, bán kính theo loại, API công khai theo tỉnh`
