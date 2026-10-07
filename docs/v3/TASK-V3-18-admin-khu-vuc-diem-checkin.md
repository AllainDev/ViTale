# TASK-V3-18 — Admin: khu vực (34 tỉnh) & điểm check-in — thứ tự, kiểm GPS, bán kính, xem trước

| Mục | Giá trị |
|---|---|
| Giai đoạn | 4 |
| Phụ thuộc | V3-10 |
| Effort | M |
| Xử lý | E5 |
| Skill | `react-patterns`, `postgres-patterns` |

## 1. Mục tiêu (kiểm được)
1. Báo cáo dữ liệu hiện có (script CHỈ ĐỌC): khu vực chưa có `province_code`, mã tỉnh không khớp `vnMap34.json`, trùng khu vực cùng tỉnh, điểm thiếu tỉnh/thiếu VI/thiếu ảnh/thiếu câu chuyện, tọa độ ngoài VN hoặc nghi đảo lat–lng (lat > 24), điểm cách tâm tỉnh > 250 km, `sort_order` trùng.
2. Trang "Khu vực": đúng 34 tỉnh (theo dữ liệu), thứ tự cố định Bắc → Nam, số điểm đến mỗi tỉnh; không cho tạo khu vực ngoài 34 tỉnh (chọn từ danh sách).
3. Trang "Điểm check-in": lọc tỉnh/miền/công khai/loại, tìm tên; **kéo-thả thứ tự trong 1 tỉnh** (+ nút ↑↓ cho bàn phím); form có tab VI/EN, ô nào thiếu bản dịch có chấm báo; chọn loại ⇒ gợi ý bán kính; thanh trượt 50–5000 m; quản lý ảnh (V3-10).
4. Chọn tọa độ: dán link Google Maps hoặc "lat, lng" ⇒ tự đọc (hỗ trợ `@21.0287,105.8524,17z`, `?q=21.0287,105.8524`, `!3d21.0287!4d105.8524`); bản đồ OpenStreetMap nhúng (iframe `export/embed.html` như `PassportView` đang dùng) để Manager tự xác nhận; cảnh báo nếu ngoài tỉnh đã chọn.
5. Nút "Kiểm tra GPS tại đây" (Manager đứng tại chỗ): dùng `getBestPosition` ⇒ "Cách điểm 35 m (±12 m) — check-in sẽ ĐƯỢC chấp nhận" theo đúng công thức server (bán kính + min(accuracy, 50), accuracy ≤ 150).
6. "Xem trước như khách": mở `DestinationPopup` (V3-12) với dữ liệu chưa công khai.

## 2. Hiện trạng
`app/admin/regions/page.tsx`, `app/admin/checkpoints/page.tsx`, API `Admin/ContentController.cs` (phân trang D16 đã có, `regions/sync-from-legacy`, `regions/options`). Hằng số check-in: `Domain/Constants/GamificationConstants.cs`.

## 3. Phạm vi file
2 trang admin trên + component con TẠO trong `components/admin/content/` (`CheckpointForm.tsx`, `CoordinateInput.tsx` + `parseCoordinates.ts` + test, `ReorderList.tsx`, `GpsCheckButton.tsx`), `ContentController.cs` (endpoint reorder nếu V3-10 chưa có), TẠO `scripts/audit-locations.sql` (chỉ SELECT) + kết quả trong báo cáo.

## 4. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| `parseCoordinates` test 6 dạng + chuỗi rác | PASS |
| `docker exec vitale_db psql -U postgres -d vitale_db -f /…/audit-locations.sql` (copy file vào container) | báo cáo trong PROGRESS |
| Kéo-thả 2 điểm ⇒ F5 | thứ tự giữ nguyên; 2 tab cùng sửa không làm trùng `sort_order` |
| build + test | PASS |

## 5. Commit
`feat(admin-content): V3-18 khu vực 34 tỉnh, sắp xếp điểm đến, chọn & kiểm tọa độ`
