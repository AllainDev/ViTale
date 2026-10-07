# TASK-V3-11 — Soạn nội dung điểm đến EN/VI + ảnh có giấy phép

| Mục | Giá trị |
|---|---|
| Giai đoạn | 2 (chạy song song được) |
| Phụ thuộc | V3-10 |
| Effort | H (chia theo miền, mỗi miền 1 commit + chủ dự án duyệt) |
| Xử lý | E5 |

## 1. Mục tiêu (kiểm được)
1. Khoảng 50–70 điểm đến, mỗi tỉnh trong 34 tỉnh 1–3 điểm tiêu biểu với du khách nước ngoài. Tỉnh không đủ tư liệu tin cậy ⇒ để trống (bản đồ không bấm được) thay vì viết qua loa.
2. Mỗi điểm: file `content/destinations/<provinceCode>/<slug>.json` đúng mẫu mục 3, có ≥ 1 nguồn, 2–4 ảnh có giấy phép.
3. Script nhập idempotent đưa nội dung vào DB ở trạng thái **chưa công khai**.

## 2. Hiện trạng
- Chưa có nội dung điểm đến (chỉ 9 tên + 1 dòng mô tả hard-code trong `lib/locales/*.ts` mục `journey.map.places` và vài checkpoint seed Hà Nội).
- Mã tỉnh lấy từ `frontend/src/data/vnMap34.json` (`id`). Tên đơn vị hành chính **sau sáp nhập 2025** (vd Hội An thuộc Đà Nẵng, Sa Pa thuộc Lào Cai, Tràng An thuộc Ninh Bình) — kiểm lại từng trường hợp từ nguồn chính thức.

## 3. Mẫu file
```json
{
  "provinceCode": "QN", "slug": "vinh-ha-long", "placeType": "vast",
  "nameVi": "Vịnh Hạ Long", "nameEn": "Ha Long Bay",
  "latitude": 20.9101, "longitude": 107.1839, "radiusMeters": 3000,
  "checkinPointNote": "Cảng tàu khách quốc tế Tuần Châu",
  "summaryVi": "≤ 25 từ", "summaryEn": "≤ 25 words",
  "storyVi": "180–300 từ, markdown nhẹ", "storyEn": "160–260 words",
  "sources": ["https://whc.unesco.org/…", "https://…"],
  "images": [
    { "file": "_images/vinh-ha-long-1.jpg", "altVi": "…", "altEn": "…",
      "credit": "Tên tác giả", "license": "CC BY-SA 4.0", "sourceUrl": "https://commons.wikimedia.org/…" }
  ]
}
```
(`provinceCode` theo đúng mã trong `vnMap34.json` — ví dụ trên phải kiểm lại mã Quảng Ninh thật.)

## 4. Quy tắc viết
- Giọng ViTale: ấm, cụ thể, như người địa phương kể — mở bằng một khoảnh khắc → lịch sử/truyền thuyết ngắn → nên trải nghiệm gì → mẹo nhỏ (giờ đẹp, lễ hội, ăn mặc kín đáo khi vào chùa).
- **Không bịa**: năm, con số, truyền thuyết phải có trong `sources` (ưu tiên trang chính thức tỉnh, UNESCO, Bộ VHTTDL; Wikipedia là nguồn phụ). Không chắc ⇒ bỏ chi tiết đó.
- Cấm từ sáo rỗng: "nestled", "hidden gem", "tapestry", "vibrant", "bustling", "a must-visit", "viên ngọc ẩn", "không thể bỏ lỡ". Không emoji.
- EN và VI là 2 bài viết tự nhiên cho 2 người đọc, không dịch máy từng câu.
- Tọa độ = chỗ khách thật sự đứng/cổng vào (kiểm trên OpenStreetMap), bán kính theo bảng E5.
- Ảnh: Wikimedia Commons (CC BY / CC BY-SA / PD — bắt buộc tác giả + giấy phép + link), Unsplash, Pexels. KHÔNG ảnh blog/báo/Google Images, KHÔNG ảnh AI. Ngang 3:2, ≥ 1600 px. Tránh mặt người nhận diện được.

## 5. Phạm vi file
TẠO `content/destinations/**` (JSON), `content/destinations/CREDITS.md`, TẠO `backend/tools/ImportDestinations/` (console nhỏ dùng lại `DestinationService`/DbContext) **hoặc** endpoint admin nhập JSON — chọn cách ít code hơn, ghi lý do. Ảnh gốc: KHÔNG commit (thêm `content/destinations/_images/` vào `.gitignore`), script upload thẳng lên R2.

## 6. Quy trình
1. Soạn **5 điểm mẫu**: Văn Miếu (Hà Nội), Vịnh Hạ Long (Quảng Ninh), Đại Nội (Huế), Phố cổ Hội An (Đà Nẵng), Sa Pa (Lào Cai) ⇒ **DỪNG** gửi chủ dự án duyệt giọng văn.
2. Sau duyệt: miền Bắc → Trung → Nam, mỗi miền 1 commit + dừng duyệt.
3. Script nhập: idempotent theo `slug`, `is_published=false`; Manager bật công khai trong admin sau khi xem trước.

## 7. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| Script lint nội dung (tạo trong task): đủ trường, độ dài, ≥ 1 nguồn, mọi ảnh có `credit`+`license`, tọa độ trong 8–24 / 102–118 và cách tâm tỉnh (`centroid` trong `vnMap34.json` sau khi chiếu ngược, hoặc so với checkpoint khác cùng tỉnh) không quá 250 km, không chứa từ cấm | PASS |
| Chạy script nhập 2 lần trên DB local | lần 2 không tạo trùng |

## 8. Commit
`content(destinations): V3-11 <miền> — N điểm đến EN/VI`
