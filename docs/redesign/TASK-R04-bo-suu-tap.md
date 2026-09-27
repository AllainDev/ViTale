# TASK-R04 — Trang Bộ sưu tập (+ chi tiết sản phẩm nếu có)

## Trang Bộ sưu tập
- Tiêu đề h2 "The collection" + 1 câu. Bỏ tiêu đề cũ "Timeless Craft, Modern Discovery".
- Bộ lọc dạng chip (cuộn ngang trên mobile): All · Dolls · Gifts · theo vùng (North, Central, Highlands, South)
  — chỉ hiện vùng thực sự có sản phẩm. Lọc phía client, không đổi API.
- Lưới ProductCard: 2 cột mobile, 3 cột tablet, 4 cột desktop.
- Giá: tất cả qua `formatVnd` (xoá mọi chuỗi kiểu "850k VND"). Sản phẩm không có giá → "Ask us" dẫn tới Liên hệ.
- Nhãn phụ ("100% Organic", "Zero-Waste", "Indigenously Dyed"): chuẩn hoá thành 1 tag nhỏ, chữ thường sentence case,
  nền `giay-do-dam`, chữ `nau-canh-gian`. Tối đa 1 tag/thẻ.
- Tên sản phẩm: thống nhất theo ngôn ngữ đang chọn (không trộn Anh/Việt trong cùng một chế độ).
- Trạng thái rỗng khi lọc không ra kết quả: 1 câu hướng dẫn + nút "Show all".

## Trang chi tiết sản phẩm (nếu tồn tại)
Bố cục: ảnh lớn (trái) | thông tin (phải). Thứ tự: con dấu dân tộc, tên, giá, nút mua `primary`,
"About her dress" (đoạn văn về trang phục — `[CẦN XÁC NHẬN]` nội dung), chất liệu, kích thước, cách bảo quản.
Không bịa kiến thức văn hoá; để placeholder nếu dữ liệu chưa có.

## Tiêu chí hoàn thành
Lọc hoạt động, giá thống nhất, thêm giỏ/mua vẫn hoạt động như cũ, build + lint sạch.

## Dừng lại
Báo cáo, chờ xác nhận.
