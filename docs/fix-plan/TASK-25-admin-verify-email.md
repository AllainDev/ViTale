# TASK-A01 — Admin kích hoạt tài khoản (xác thực email) hộ người dùng

> Đổi số `A01` thành số kế tiếp trong `docs/fix-plan/` nếu cần.

## Mục tiêu
Có những người dùng đã đăng ký nhưng chưa bấm link xác thực email. Admin cần xác thực email hộ họ bằng một nút trên trang danh sách người dùng. Sau khi admin bấm, tài khoản đó hoạt động giống hệt như khi người dùng tự bấm link.

## Quy tắc bắt buộc
- Làm đúng phạm vi task này. Không refactor, không đổi tên, không "tiện tay" sửa chỗ khác.
- Tái sử dụng những gì đã có: middleware kiểm tra đăng nhập/admin, định dạng response, component UI, toast, hộp xác nhận. Không viết lại cái mới nếu repo đã có.
- Không được thay đổi hành vi của luồng xác thực email bình thường (người dùng bấm link).
- Giao diện admin chỉ dùng tiếng Việt.
- Không đụng tới tài khoản seed `dev@vitale.vn` và dữ liệu seed.
- Gặp điểm nào không khớp với mô tả trong file này thì **DỪNG LẠI và hỏi**, không tự đoán.

---

## Bước 0 — Khảo sát (chưa sửa code)
Tìm và ghi lại đường dẫn file cho từng mục sau:

1. Model/schema User và trường đánh dấu đã xác thực email (ví dụ `emailVerified`, `isVerified`, `verifiedAt`, `status`).
2. Cơ chế lưu token xác thực email. Token có thể nằm trong bảng riêng hoặc là trường trên User.
3. Handler xử lý link xác thực email. Ghi rõ handler này thay đổi những trường nào, và có làm thêm việc gì khác không (đổi `status`, ghi log, gửi email chào mừng…).
4. Chỗ đăng nhập chặn tài khoản chưa xác thực, nếu có.
5. Middleware kiểm tra quyền admin, và file route/controller admin quản lý người dùng.
6. Endpoint danh sách người dùng của admin. Response hiện có trả về trạng thái xác thực không?
7. Component trang danh sách người dùng trong admin, và file API client frontend gọi endpoint admin.
8. Framework test đang dùng (nếu có) và vị trí các file test.

**Báo cáo kết quả khảo sát rồi mới làm tiếp.** Phải DỪNG và hỏi nếu gặp một trong các trường hợp:
- không có trường xác thực email;
- có nhiều trường chồng chéo nhau;
- handler xác thực làm nhiều việc phức tạp.

---

## Bước 1 — Backend: hàm dùng chung
1. Tách phần "đánh dấu user đã xác thực" trong handler link xác thực ra thành một hàm dùng chung, ví dụ `markEmailVerified(userId)`, đặt trong service/lib auth hiện có. Hàm này:
   - đặt trường xác thực thành "đã xác thực", và nếu có trường thời gian (`verifiedAt`…) thì gán thời điểm hiện tại;
   - làm đúng các việc phụ mà handler cũ đang làm, ví dụ đổi `status` từ pending sang active;
   - xoá (hoặc vô hiệu hoá) mọi token xác thực email còn treo của user đó;
   - chạy toàn bộ trong một transaction, nếu ORM hỗ trợ.
2. Sửa handler link xác thực cũ để gọi hàm này. Hành vi của nó phải giữ nguyên 100%.
3. Nếu handler cũ có gửi email chào mừng hoặc tạo phiên đăng nhập thì **không** đưa phần đó vào hàm dùng chung. Hàm dùng chung chỉ cập nhật dữ liệu.

## Bước 2 — Backend: endpoint admin
Tạo endpoint `PATCH /api/admin/users/:id/verify-email`. Nếu repo dùng prefix admin khác thì theo prefix đó.

- Gắn đúng middleware đăng nhập và admin mà các route admin khác đang dùng.
- Xử lý theo thứ tự:
  1. `id` sai định dạng → 400.
  2. Không tìm thấy user → 404, message: `Không tìm thấy người dùng`.
  3. User đã xác thực rồi → 409, message: `Tài khoản đã được xác thực trước đó`.
  4. Còn lại → gọi `markEmailVerified(id)`, trả 200 kèm user đã cập nhật.
- User trả về phải cùng định dạng/serializer với endpoint danh sách admin. Không được lộ password hash, token hay refresh token.
- Ghi log (dùng logger có sẵn, không có thì `console.info`): id admin, id user, thời điểm. Không tạo bảng mới cho việc này.
- Endpoint **không** gửi email, không tạo phiên đăng nhập, không đổi mật khẩu, không cấp token cho user.
- Nếu response danh sách user của admin chưa có trạng thái xác thực, thêm trường đó vào (ví dụ `emailVerified: boolean`).

## Bước 3 — Frontend admin
1. Trong API client, thêm hàm `verifyUserEmail(userId)` gọi endpoint ở Bước 2. Hàm này dùng cùng cách gửi token và xử lý lỗi như các hàm admin khác.
2. Trong bảng danh sách người dùng:
   - Nếu chưa có cột trạng thái thì thêm cột **"Xác thực"**, hiển thị `Đã xác thực` hoặc `Chưa xác thực`, dùng style badge có sẵn.
   - Nút **"Kích hoạt"** chỉ hiện ở dòng **chưa xác thực**.
3. Khi bấm "Kích hoạt":
   - Hiện hộp xác nhận (dùng component confirm có sẵn; nếu không có thì dùng `window.confirm`) với nội dung:
     `Xác thực email cho tài khoản {email}? Người dùng sẽ đăng nhập được mà không cần bấm link xác thực.`
   - Trong lúc chờ API trả về: nút bị vô hiệu hoá và hiển thị `Đang kích hoạt…`. Không cho bấm lặp.
   - Thành công: cập nhật **đúng dòng đó** trong state bằng dữ liệu API trả về, không reload trang. Hiện toast `Đã kích hoạt tài khoản {email}`.
   - Lỗi 409: vẫn cập nhật dòng thành "Đã xác thực" và hiện toast thông báo.
   - Lỗi khác: hiện toast với message từ server, nút trở lại bình thường.
4. Giữ đúng style, kích thước và màu của các nút hành động khác trong bảng.

## Bước 4 — Link xác thực cũ sau khi admin đã kích hoạt
Mở lại link xác thực mà user nhận trước đó. Hệ thống phải xử lý êm: báo đã xác thực hoặc link hết hạn, **không** được crash hay trả lỗi 500. Nếu hiện tại đang lỗi 500 thì sửa để trả thông báo phù hợp, bằng ngôn ngữ trang đó đang dùng.

## Bước 5 — Kiểm thử
Nếu repo có framework test, viết test cho endpoint:
- chưa đăng nhập → 401;
- user thường gọi → 403;
- id không tồn tại → 404;
- user đã xác thực → 409;
- admin gọi với user chưa xác thực → 200, trường xác thực được cập nhật, token xác thực của user đó bị xoá;
- luồng bấm link xác thực bình thường vẫn chạy đúng như trước.

Chạy toàn bộ test, lint và build của backend lẫn frontend. Tất cả phải pass.

Kiểm tra thủ công và ghi lại kết quả:
1. Đăng ký tài khoản mới, không bấm link. Xác nhận tài khoản đang ở trạng thái chưa xác thực (và bị chặn đăng nhập, nếu hệ thống có chặn).
2. Đăng nhập admin. Dòng của tài khoản đó có nút "Kích hoạt", các dòng đã xác thực thì không có.
3. Bấm "Kích hoạt" rồi xác nhận. Dòng chuyển sang "Đã xác thực", nút biến mất, trang không reload.
4. Đăng nhập bằng tài khoản vừa kích hoạt → thành công.
5. Mở link xác thực cũ → không có lỗi 500.
6. Gọi endpoint bằng token user thường → 403.
7. `dev@vitale.vn` vẫn đăng nhập bình thường và vẫn có búp bê được mở sẵn.

## Bước 6 — Commit
- Commit thẳng lên `main`, author `AllainDev <blablovcl@gmail.com>`.
- Message: `feat(admin): kích hoạt tài khoản (xác thực email) hộ người dùng`
- **Chưa push.** Báo cáo xong và chờ người dùng đồng ý thì mới `git push origin main`.

## Báo cáo khi xong (rồi DỪNG)
- Danh sách file đã sửa hoặc tạo mới, mỗi file một dòng mô tả.
- Kết quả test, lint, build.
- Kết quả 7 bước kiểm tra thủ công.
- Những điểm đã phải tự quyết hoặc còn nghi ngờ.
- Đề xuất mức effort cho task tiếp theo.