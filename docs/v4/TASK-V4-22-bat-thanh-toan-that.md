# TASK-V4-22 — Thanh toán P9: bật thật (live)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 (Thanh toán) |
| Phụ thuộc | V4-14 … V4-21 xong **và** đã qua sandbox PayPal + Test mode SePay (FINDINGS không còn mục [SANDBOX] mở); P0 bản **live** xong (PayPal Business live app, live webhook) |
| Effort | L (chủ dự án + agent) |
| Xử lý | `10-THANH-TOAN-PREMIUM.md` P9 |
| Skill | `deployment-patterns` |

## 1. Mục tiêu (kiểm được)
1. Production: `PAYMENTS_ENABLED=true`, `PAYPAL_ENV=live`, `PAYMENTS_TEST_EMAILS` rỗng (nếu đã dùng G1).
2. Chủ dự án mua thật 1 lần mỗi cổng ⇒ Premium +30 ngày (lần 2 cộng dồn), nhận 2 thư biên nhận, Manager nhận 2 thư, trang Thanh toán thấy 2 đơn ⇒ Manager hoàn lại cả 2 ⇒ đánh dấu `refunded`.
3. Màn `premium` vào sitemap.

## 2. Hiện trạng
- Sau V4-18: màn `premium` **không** nằm trong `PUBLIC_SCREENS` (`frontend/src/lib/seo.ts`) ⇒ chưa vào sitemap.
- Migration `AddPayments` chưa chạy trên Neon production.

## 3. Phạm vi file (agent)
`frontend/src/lib/seo.ts` (thêm `'premium'` vào `PUBLIC_SCREENS`) + test seo/sitemap; `docs/v4/PROGRESS.md`.

## 4. Các bước
### Agent
1. Thêm `'premium'` vào `PUBLIC_SCREENS`; chạy test seo/sitemap; commit. **Chỉ push khi chủ dự án báo đã xong bước tay 4** (để sitemap không trỏ tới trang chưa bán).

### Chủ dự án (theo thứ tự)
1. Neon → Branches → tạo nhánh sao lưu.
2. Chạy migration `AddPayments` trên production (cách chạy migration như các lần trước).
3. Cloud Run: đặt biến live — `PAYPAL_ENV=live`, `PAYPAL_CLIENT_ID`, `PAYPAL_CLIENT_SECRET`, `PAYPAL_WEBHOOK_ID` (webhook **live** trỏ `https://vitale.com.vn/api/v1/payments/paypal/webhook`, đủ 7 sự kiện), `SEPAY_WEBHOOK_SECRET`, `VIETQR_ACCOUNT_NO`, `VIETQR_ACCOUNT_NAME`, `PAYMENT_NOTIFY_EMAIL`; vẫn `PAYMENTS_ENABLED=false`. Deploy BE (nếu chưa) rồi FE.
4. Đặt `PAYMENTS_TEST_EMAILS=<email của bạn>` + `PAYMENTS_ENABLED=true` ⇒ mua thật 4,99 USD bằng PayPal ⇒ mua thật 100.000 đ bằng QR ⇒ kiểm mục tiêu 2. Manager hoàn lại (PayPal → giao dịch → Refund; MB → người đứng tên chuyển trả) ⇒ trang Thanh toán "Đánh dấu đã hoàn tiền".
5. Bỏ `PAYMENTS_TEST_EMAILS` (để trống) ⇒ mọi khách đủ điều kiện mua được. Báo agent push commit sitemap.
6. 7 ngày đầu: mỗi ngày xem tab "Giao dịch chưa khớp"; PayPal → Activity: đơn nào bị giữ tiền ⇒ đánh dấu "Completed" theo `10-THANH-TOAN-PREMIUM.md` 7.6.

Rollback: `PAYMENTS_ENABLED=false` (nút mua biến mất, API 404; đơn và gói đã có giữ nguyên).

## 5. Test
| Lệnh | Mong đợi |
|---|---|
| `npm test -- seo sitemap` | PASS |
| `scripts/verify.ps1` | PASS |

## 6. Kiểm chứng
Mục tiêu 2 đạt; `curl -s https://vitale.com.vn/sitemap.xml | grep premium` ⇒ có `/en/premium`, `/vi/premium` (sau khi push).

## 7. Việc chủ dự án làm tay
Toàn bộ mục 4 phần "Chủ dự án".

## 8. Commit
`feat(seo): V4-22 đưa trang Premium vào sitemap khi bật bán thật`
