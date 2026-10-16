# TASK-V4-21 — Thanh toán P8: điều khoản thanh toán & hoàn tiền, bổ sung chính sách riêng tư

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 (Thanh toán) |
| Phụ thuộc | V4-18 (màn premium có chỗ đặt link) |
| Effort | L |
| Xử lý | `10-THANH-TOAN-PREMIUM.md` P8 |
| Skill | `react-testing` |

**Đặc tả gốc**: `10-THANH-TOAN-PREMIUM.md` mục 11.1, 11.2, 11.4. Nội dung pháp lý **giữ đúng ý** 11.1/11.2 — không thêm cam kết mới (vd hoàn tiền sau 14 ngày, tự gia hạn).

## 1. Mục tiêu (kiểm được)
1. `/terms` (EN + VI) có mục mới **"Premium & payments" / "Premium & thanh toán"**: sản phẩm (Premium 30 ngày, không tự gia hạn, mua thêm cộng dồn), giá (4,99 USD qua PayPal; 100.000 đ chuyển khoản), khi nào có hiệu lực (ngay khi hệ thống xác nhận thanh toán), chính sách hoàn tiền 11.1 (đủ 3 ý + cách yêu cầu), câu đồng ý 11.2 nguyên văn và ý nghĩa của nó.
2. `/privacy` (EN + VI) có đoạn 11.4: dữ liệu thanh toán do PayPal / ngân hàng xử lý; ViTale chỉ lưu mã đơn, số tiền, mã giao dịch, thời điểm; không lưu số thẻ.
3. Màn premium (V4-18) có link tới mục điều khoản (ngay dưới ô đồng ý); thư biên nhận (V4-17) có link `{FrontendUrl}/terms#premium`.
4. Ngày cập nhật (`updated`) của 2 trang = ngày làm task.

## 2. Hiện trạng (đã xác minh)
- `frontend/src/app/terms/page.tsx` (36 dòng), `frontend/src/app/privacy/page.tsx` (32 dòng): dùng `LegalPage` (`components/site/LegalPage.tsx`) với prop `en`/`vi` = `{ title, sections: [{ heading, body }] }`, `updated="05/10/2026"`. Mục "Orders and requests" hiện nói về phiếu yêu cầu búp bê thật — giữ nguyên.
- Liên hệ: `CONTACT_EMAIL` từ `lib/contactInfo`.

## 3. Phạm vi file
`frontend/src/app/terms/page.tsx`, `frontend/src/app/privacy/page.tsx`, `frontend/src/components/site/LegalPage.tsx` (chỉ nếu cần thêm `id` cho mục để làm neo `#premium`), `components/premium/PremiumScreen.tsx` (link), `backend/Infrastructure/Templates/Emails/PaymentReceipt.{en,vi}.html` (link), test liên quan; `docs/v4/PROGRESS.md`.

## 4. Các bước
1. `LegalPage`: nếu section chưa hỗ trợ `id` ⇒ thêm trường tuỳ chọn `id?: string` gắn vào thẻ tiêu đề mục (không đổi giao diện).
2. `terms`: thêm mục `id: 'premium'` **trước** mục "Changes", nội dung mục 1.1, chia 4–6 đoạn ngắn hoặc danh sách; câu 11.2 đặt trong ngoặc kép; nói rõ "trong 14 ngày kể từ lúc mua" và công thức "phần ngày chưa dùng" bằng lời ("số tiền × số ngày còn lại / 30"). Cách yêu cầu: trang Liên hệ → phiếu "Hỗ trợ tài khoản" / "Account support", ghi mã `VTL…`, hoặc email `CONTACT_EMAIL`.
3. `privacy`: thêm mục "Payments" / "Thanh toán" (11.4).
4. `PremiumScreen`: dưới ô đồng ý: "Xem điều khoản Premium & hoàn tiền" / "See Premium & refund terms" ⇒ `/terms#premium` (mở cùng tab).
5. Thư biên nhận: dòng cuối phần chính sách thêm link `{{FrontendUrl}}/terms#premium`.
6. Cập nhật `updated` 2 trang.

## 5. Test
- Jest (hoặc test trang hiện có của `LegalPage`): trang terms EN có tiêu đề "Premium & payments" và chuỗi "14 days"; VI có "14 ngày"; có phần tử `id="premium"`.
- Test mẫu thư V4-17 vẫn PASS (không còn `{{` chưa thay).

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `npm test` | PASS |
| `scripts/verify.ps1` | PASS |
| Tay: `/terms#premium` EN/VI cuộn đúng mục | Đúng |

## 7. Việc chủ dự án làm tay
Đọc duyệt văn bản EN + VI trước khi bật thật (V4-22). Nếu muốn ghi **tên người bán / người nhận tiền** trên điều khoản (khách EU có quyền biết người bán), báo agent tên hiển thị — task này **không** tự ghi tên người đứng tên tài khoản.

## 8. Commit
`docs(legal): V4-21 điều khoản Premium & hoàn tiền, chính sách riêng tư phần thanh toán`
