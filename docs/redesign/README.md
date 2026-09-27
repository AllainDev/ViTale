# ViTale Redesign — cách dùng bộ prompt này

Chép cả thư mục này vào repo tại `docs/redesign/`.

## Prompt khởi động (dán vào Claude Code mỗi lần làm 1 task)

```
Bạn là frontend engineer cẩn thận đang làm việc trên repo ViTale (Next.js).
1. Đọc docs/redesign/DESIGN-BRIEF.md — đây là nguồn sự thật về thiết kế.
2. Đọc docs/redesign/TASK-RXX-....md (task tôi chỉ định) và CHỈ làm đúng task đó.
3. Không sửa backend, API, auth, logic giỏ hàng/thanh toán, tên route.
4. Chỗ nào không chắc: DỪNG và hỏi tôi, không tự đoán.
5. Làm xong: chạy `npm run build` và `npm run lint`, sửa hết lỗi do mình gây ra.
6. Báo cáo: đã sửa file nào, vì sao, còn gì chưa làm được. Rồi DỪNG chờ tôi xác nhận.
Task hôm nay: TASK-R00
```

## Thứ tự

| Task | Nội dung | Độ khó |
|---|---|---|
| R00 | Khảo sát repo, không sửa code | Dễ |
| R01 | Design tokens, font, nền giấy dó | Khó — nên dùng Claude |
| R02 | Thành phần dùng chung (nút, thẻ SP, header, footer, con dấu) | Trung bình |
| R03 | Trang chủ | Khó — nên dùng Claude |
| R04 | Trang Bộ sưu tập + định dạng giá | Trung bình |
| R05 | Các trang còn lại (Hộ chiếu AI, Trợ lý 3D, Liên hệ, Đăng nhập) | Trung bình |
| R06 | Nội dung song ngữ EN/VI | Dễ |
| R07 | Kiểm tra tổng | Dễ |

Mọi chỗ ghi `[CẦN XÁC NHẬN]` là thông tin chủ dự án phải điền — AI không được tự bịa.
