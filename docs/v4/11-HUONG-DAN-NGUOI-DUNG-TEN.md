# Hướng dẫn cho người đứng tên tài khoản nhận tiền ViTale

Dành cho người **đứng tên** tài khoản PayPal và tài khoản ngân hàng MB nhận tiền bán gói Premium của ViTale. Không cần biết lập trình. Làm lần lượt, xong mỗi phần thì gửi các thông tin ở mục **D** cho chủ dự án ViTale **qua kênh riêng** (gặp trực tiếp, hoặc ghi chú có mật khẩu) — **không** gửi qua chat nhóm, email thường hay ảnh chụp màn hình.

> Giao diện PayPal / SePay có thể đổi tên nút một chút so với hướng dẫn (bản 14/10/2026). Nếu không thấy đúng tên, tìm mục gần nghĩa nhất hoặc hỏi chủ dự án — **đừng đoán** ở những bước có chữ "bắt buộc".

---

## A. Trước khi bắt đầu

- Đọc mục **E** (trách nhiệm) và đồng ý.
- **Nên mở một tài khoản MB riêng chỉ để nhận tiền ViTale.** SePay sẽ thấy lịch sử giao dịch của tài khoản được liên kết; dùng tài khoản riêng thì đối soát dễ và không lộ giao dịch cá nhân.
- Chuẩn bị: CCCD, điện thoại có số đã đăng ký với MB (để nhận OTP), một email dùng lâu dài.
- Bật xác thực 2 lớp (2FA) cho email đó.

---

## B. PayPal (cho khách nước ngoài trả 4,99 USD)

### B1. Tạo tài khoản PayPal doanh nghiệp
1. Vào **paypal.com/vn** → **Đăng ký** → chọn **Tài khoản doanh nghiệp** (PayPal khuyên dùng loại này cho người bán hàng, **kể cả khi chưa đăng ký kinh doanh**).
2. Điền email, mật khẩu mạnh; thông tin cá nhân **đúng như CCCD** (họ tên, ngày sinh, địa chỉ). Loại hình: cá nhân / chưa đăng ký kinh doanh (chọn mục gần nhất PayPal đưa ra).
3. Tên hiển thị doanh nghiệp: **ViTale**. Mô tả: bán quyền truy cập số (digital access) cho website vitale.com.vn.
4. **Xác nhận email** (bấm link PayPal gửi) và **số điện thoại** (OTP).
5. **Liên kết tài khoản ngân hàng / thẻ** theo hướng dẫn trên màn hình. **Bắt buộc**: tên chủ tài khoản ngân hàng phải trùng tên trên PayPal. Làm bước xác minh ngân hàng nếu PayPal yêu cầu (thường là nhập lại số tiền nhỏ PayPal gửi vào).
6. Làm đủ bước **xác minh danh tính** nếu PayPal yêu cầu (ảnh giấy tờ / gọi video). Chưa xong bước này thì tiền có thể bị giữ.
7. Bật **xác thực 2 bước** cho PayPal (Cài đặt → Bảo mật).

### B2. Tạo "ứng dụng" để website kết nối (bản THỬ — Sandbox)
1. Vào **developer.paypal.com** → **Log in to Dashboard** bằng chính tài khoản PayPal ở B1.
2. Mở **Apps & Credentials**, chọn chế độ **Sandbox** (thử nghiệm).
3. **Create App** → tên: `ViTale` → loại: **Merchant** → Create.
4. Ghi lại **Client ID** và **Secret** (bấm hiện Secret). ⇒ mục D.
5. Trong trang app vừa tạo, phần **Webhooks** → **Add Webhook**:
   - **Webhook URL** (bắt buộc đúng từng ký tự): `https://vitale.com.vn/api/v1/payments/paypal/webhook`
   - **Event types** (bắt buộc chọn đủ 7, không chọn thêm):
     - `Checkout order approved` (CHECKOUT.ORDER.APPROVED)
     - `Payment capture completed` (PAYMENT.CAPTURE.COMPLETED)
     - `Payment capture pending` (PAYMENT.CAPTURE.PENDING)
     - `Payment capture denied` (PAYMENT.CAPTURE.DENIED)
     - `Payment capture refunded` (PAYMENT.CAPTURE.REFUNDED)
     - `Payment capture reversed` (PAYMENT.CAPTURE.REVERSED)
     - `Customer dispute created` (CUSTOMER.DISPUTE.CREATED)
   - **Save** ⇒ ghi lại **Webhook ID** hiện trong danh sách. ⇒ mục D.
6. Mục **Testing Tools → Sandbox Accounts**: PayPal tự tạo sẵn tài khoản thử (người mua "Personal"). Bấm vào tài khoản Personal → ghi email + mật khẩu thử ⇒ mục D (để chủ dự án mua thử, tiền ảo).

### B3. Tạo ứng dụng THẬT (Live) — chỉ làm khi chủ dự án báo "đã thử xong"
1. developer.paypal.com → **Apps & Credentials** → chuyển sang **Live**.
2. **Create App** → tên `ViTale` → ghi **Live Client ID** + **Live Secret**.
3. **Add Webhook** giống hệt B2 bước 5 (cùng URL, cùng 7 sự kiện) → ghi **Live Webhook ID**.
4. Gửi 3 giá trị Live ⇒ mục D.

### B4. Việc thường xuyên
- **Tiền bị giữ**: hàng số có thể bị giữ 7 ngày (hiếm khi 21 ngày). Vào **Activity** → giao dịch → **Get your money** → chọn **Service or virtual product** → **Completed** → Submit. Sau 7 ngày tiền được dùng.
- **Hoàn tiền** khi Manager ViTale yêu cầu (có mã `VTL…` và số tiền): Activity → tìm giao dịch (mã `VTL…` nằm ở Invoice ID) → **Refund** → nhập đúng số tiền Manager báo → gửi. Báo lại Manager "đã hoàn".
- **Khiếu nại (dispute)**: PayPal gửi email ⇒ chuyển ngay cho Manager, không tự đóng khiếu nại.
- **Rút tiền**: Wallet → Transfer money → về tài khoản ngân hàng đã liên kết (phí rút ~60.000 đ/lần + tỷ giá PayPal; nên rút gộp).
- **Không** đổi mật khẩu app / xoá app / xoá webhook khi chưa báo chủ dự án — website sẽ ngừng nhận tiền.

---

## C. SePay + MB Bank (cho khách chuyển khoản QR 100.000 đ)

### C1. Tạo tài khoản SePay
1. Vào **my.sepay.vn** → Đăng ký bằng email + số điện thoại của bạn → xác nhận.
2. Gói: **Free** (50 giao dịch/tháng; vượt thì SePay tính thêm sau — báo chủ dự án nếu thấy sắp vượt).

### C2. Liên kết tài khoản MB cá nhân (bắt buộc làm đúng kiểu "API")
1. my.sepay.vn → menu **Ngân hàng** → **Kết nối thêm** → chọn **MB**.
2. Chọn tab **Cá nhân**.
3. Nhập: **số tài khoản MB**, **số CCCD**, **số điện thoại đã đăng ký với MB** → **Tiếp tục**.
4. MB gửi **OTP** về điện thoại đó → nhập → **Liên kết API**. (Không cần đưa mật khẩu app MB cho ai.)
5. Kiểm: tự chuyển **1.000 đ** từ tài khoản khác vào tài khoản MB này ⇒ SePay phải hiện giao dịch mới trong vài giây.

### C3. Cấu hình mã thanh toán (bắt buộc đúng)
Trong my.sepay.vn tìm mục **Cấu hình mã thanh toán / Cấu trúc mã thanh toán** (thường trong phần cấu hình công ty hoặc webhook):
- Bật **nhận diện mã thanh toán**.
- **Tiền tố**: `VTL`
- **Độ dài hậu tố**: tối thiểu **8**, tối đa **8**
- **Kiểu ký tự**: **Chữ và số**
- Lưu. (Nhờ cấu hình này, khách ghi nội dung `VTL8K3Q2P9M` thì SePay nhận ra mã đơn.)

### C4. Tạo webhook (bắt buộc đúng)
my.sepay.vn → **Tích hợp** → **Webhooks** → **Thêm webhook**:
- **Tên**: `ViTale`
- **URL**: `https://vitale.com.vn/api/v1/payments/sepay/webhook`
- **Sự kiện**: **Tiền vào**
- **Tài khoản**: chỉ tài khoản MB vừa liên kết
- **Chỉ gửi khi có mã thanh toán / Bỏ qua giao dịch không có mã**: **TẮT** (để ViTale thấy cả khách ghi sai nội dung và xử lý giúp họ)
- **Kiểu nội dung**: `application/json`
- **Tự động gửi lại khi lỗi**: **BẬT**
- **Bảo mật**: **HMAC-SHA256** ⇒ ghi lại **Secret Key** ⇒ mục D
- **Cảnh báo lỗi**: bật, gửi về email của bạn (hoặc Telegram nếu dùng).
- Lưu.

### C5. Việc thường xuyên
- **Hoàn tiền** khi Manager yêu cầu: chuyển khoản từ tài khoản MB này về đúng số tài khoản khách cung cấp, đúng số tiền, nội dung `HOAN VTL…`. Báo lại Manager.
- Đổi số điện thoại MB, khoá thẻ, đóng tài khoản, đổi tài khoản ⇒ **báo chủ dự án trước** (QR trên website đang in số tài khoản này).
- Không sửa cấu hình C3/C4 khi chưa báo chủ dự án.

---

## D. Gửi cho chủ dự án (qua kênh riêng)

| Thông tin | Từ bước | Bí mật? |
|---|---|---|
| PayPal Sandbox Client ID | B2.4 | có |
| PayPal Sandbox Secret | B2.4 | **có** |
| PayPal Sandbox Webhook ID | B2.5 | có |
| Email + mật khẩu tài khoản người mua Sandbox | B2.6 | (tiền ảo) |
| PayPal Live Client ID / Secret / Webhook ID | B3 | **có** |
| Số tài khoản MB | C2 | — |
| Tên chủ tài khoản MB (in hoa, không dấu, đúng như app ngân hàng hiển thị) | C2 | — |
| SePay webhook Secret Key (HMAC) | C4 | **có** |

**Không** gửi: mật khẩu PayPal, mật khẩu SePay, mã OTP, mật khẩu app MB.

---

## E. Trách nhiệm cần biết

- Tiền bán Premium chảy vào **tài khoản đứng tên bạn** ⇒ trên giấy tờ là **doanh thu của bạn**. Theo Nghị định 141/2026/NĐ-CP, hộ / cá nhân kinh doanh doanh thu ≤ 1 tỷ đồng/năm không nộp thuế GTGT và TNCN; tuy vậy cơ quan thuế có hướng dẫn về việc **thông báo doanh thu hằng năm** — nên hỏi chi cục thuế nơi cư trú. (Đây không phải tư vấn pháp lý.)
- Bạn và chủ dự án nên có **thoả thuận bằng văn bản** (ai giữ tiền, chia thế nào, ai hoàn tiền cho khách, khi dừng hợp tác thì chuyển tài khoản ra sao).
- Không cho ai khác đăng nhập PayPal / SePay / MB của bạn; bật 2FA ở cả ba.
