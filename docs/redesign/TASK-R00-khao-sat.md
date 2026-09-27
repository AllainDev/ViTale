# TASK-R00 — Khảo sát repo (KHÔNG sửa code)

## Mục tiêu
Hiểu cấu trúc frontend trước khi thiết kế lại. Chỉ đọc và báo cáo.

## Cần trả lời trong báo cáo
1. Phiên bản Next.js, App Router hay Pages Router, React version.
2. Styling: Tailwind v3 hay v4? File config ở đâu? Có CSS module / global CSS nào?
3. Màu và font hiện đang khai báo ở đâu (liệt kê file + dòng). Có màu hard-code rải rác trong component không? Đếm sơ bộ.
4. Danh sách route/trang: trang chủ, bộ sưu tập, chi tiết sản phẩm (nếu có), Hộ chiếu AI, Trợ lý 3D, Liên hệ, Đăng nhập, khác.
5. Cơ chế đa ngôn ngữ VI/EN: thư viện gì, file dịch ở đâu, chuỗi nào đang hard-code không qua dịch.
6. Component dùng chung hiện có (Header, Footer, ProductCard, Button...), đường dẫn.
7. Ảnh đang lấy từ đâu (`lh3.googleusercontent.com`?), cấu hình `images.remotePatterns`.
8. Màn hình loading "Đang thức tỉnh di sản..." nằm ở file nào, chạy bao lâu.
9. Dữ liệu sản phẩm lấy từ API hay hard-code? Có trường nào cho dân tộc/vùng miền không?
10. `npm run build` và `npm run lint` hiện có chạy sạch không? (ghi lại lỗi có sẵn, KHÔNG sửa)
11. **Background hiện tại** (sẽ được GIỮ NGUYÊN): hex màu nền `body`/layout, có ảnh nền / texture / gradient / pattern không,
    khai báo ở file + dòng nào, trang nào có nền khác trang chủ. Chụp lại đoạn CSS nguyên văn vào báo cáo.

## Tiêu chí hoàn thành
Báo cáo dạng markdown, lưu tại `docs/redesign/R00-REPORT.md`. Không file code nào bị thay đổi.

## Dừng lại
Gửi báo cáo và chờ xác nhận trước khi sang R01.
