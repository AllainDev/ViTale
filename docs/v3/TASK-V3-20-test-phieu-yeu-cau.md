# TASK-V3-20 — Test phiếu yêu cầu end-to-end

| Mục | Giá trị |
|---|---|
| Giai đoạn | 5 |
| Phụ thuộc | V3-16 |
| Effort | M |
| Skill | `e2e-testing`, `csharp-testing`, `security-review` |

## 1. Ma trận (mỗi dòng = 1 test tự động hoặc 1 bước tay có ghi kết quả)
| # | Kịch bản | Kỳ vọng |
|---|---|---|
| 1 | Khách gửi 4 loại (Order / ProductQuestion / AccountSupport / Other) | Lưu đúng loại + trường riêng (D7), mã `VT-XXXXXX`, email xác nhận đúng ngôn ngữ, phiếu vào đúng hàng đợi (AccountSupport → Admin, còn lại → Manager) |
| 2 | Khách đã đăng nhập gửi | Gắn tài khoản, hiện ở "Phiếu của tôi" (Hồ sơ) |
| 3 | Manager: danh sách phân trang, lọc loại/trạng thái/ngày, tìm theo email/mã | đúng |
| 4 | Nhận phiếu, đổi trạng thái theo luồng D7, ghi chú nội bộ, xem lịch sử | Luồng sai bị chặn; lịch sử đủ ai/khi nào |
| 5 | Phân quyền | Manager không thấy AccountSupport; Admin không thấy Order; khách A đổi id trên URL/API xem phiếu B ⇒ 404 |
| 6 | Dữ liệu độc: `<img src=x onerror=alert(1)>`, 2001 ký tự | Hiện dạng chữ ở admin + email; 2001 ⇒ 400 |
| 7 | Spam: gửi 6 phiếu/10 phút cùng IP, bấm Gửi 5 lần nhanh | lần 6 ⇒ 429; chỉ 1 phiếu |
| 8 | SMTP lỗi (cấu hình sai trên local) | Phiếu vẫn lưu, khách vẫn thấy thành công, lỗi ghi `app_error_logs` |
| 9 | Phiếu > 24 h chưa nhận | Hiện ở dashboard (V3-19) |

## 2. Hiện trạng
`RequestsController.cs`, `Admin/AdminRequestsController.cs`, `app/admin/requests/page.tsx`, `components/admin/requests/*`, e2e `contact-request.spec.ts`, test integration `RequestsTests` (có rate limit 6 phiếu/10 phút).

## 3. Phạm vi file
Test: `WebApi.IntegrationTests/RequestsE2eMatrixTests.cs` (TẠO), `frontend/e2e/requests-matrix.spec.ts` (TẠO). Sửa code CHỈ cho lỗi nhỏ an toàn tìm thấy (liệt kê); lỗi lớn ⇒ FINDINGS + hỏi.
Bắt email khi test: dùng cơ chế giả gửi mail sẵn có trong test integration; nếu chưa có, Mailpit chạy bằng `docker run -p 8025:8025 -p 1025:1025 axllent/mailpit` (miễn phí, chỉ local).

## 4. Kiểm chứng
Bảng PASS/FAIL 9 dòng trong báo cáo + build/test PASS.

## 5. Commit
`test(requests): V3-20 ma trận kiểm thử phiếu yêu cầu end-to-end`
