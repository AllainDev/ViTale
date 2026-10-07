# TASK-V16 — Frontend admin: quản lý người dùng + nhân viên

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 |
| Phụ thuộc | V15, V06 |
| Effort | H |

## 1. Mục tiêu (kiểm được)
Admin (kỹ thuật) làm được trên giao diện MỌI thao tác của V15: tìm/lọc/sắp/phân trang, xem hồ sơ chi tiết, tạo, sửa, khoá có lý do, mở khoá,
xác thực hộ, gửi lại email xác thực, gửi email đặt lại mật khẩu, thu hồi phiên, xoá mềm, khôi phục, ẩn danh vĩnh viễn, gỡ búp bê, xuất CSV;
và quản lý nhân viên (tạo, sửa, đổi role, tắt/bật, đặt lại mật khẩu, đặt lại 2FA, mở khoá, xem/thu hồi phiên).

## 2. Phạm vi file
TẠO: `frontend/src/lib/adminUsers.ts`, `frontend/src/app/admin/users/page.tsx`, `frontend/src/app/admin/users/[id]/page.tsx`, `frontend/src/app/admin/staff/page.tsx`,
`frontend/src/components/admin/ConfirmDialog.tsx` (dùng chung: tiêu đề, nội dung, ô lý do tuỳ chọn, ô gõ xác nhận tuỳ chọn), `frontend/src/components/admin/OneTimeSecret.tsx` (hiện mật khẩu tạm 1 lần + sao chép + cảnh báo),
`frontend/src/components/admin/__tests__/ConfirmDialog.test.tsx`
SỬA: `adminNav.ts` (thay `/admin/accounts` bằng `/admin/users` "Người dùng"; thêm `/admin/staff` "Nhân viên" icon `ShieldCheck`, đều `roles: ['Admin']`),
`frontend/src/app/admin/accounts/page.tsx` → GHI ĐÈ thành `redirect('/admin/users')`, `frontend/src/lib/adminApi.ts` (map lỗi: `USER_EMAIL_TAKEN` "Email đã được dùng.", `USER_ALREADY_VERIFIED` "Tài khoản đã xác thực.", `USER_DELETED` "Tài khoản đã bị xoá — khôi phục trước.", `STAFF_USERNAME_TAKEN` "Tên đăng nhập hoặc email nhân viên đã tồn tại.", `CANNOT_MODIFY_SELF` "Không thể tự đổi quyền/khoá/đặt lại cho chính mình.", `LAST_ADMIN` "Phải luôn còn ít nhất một Quản trị kỹ thuật đang hoạt động.")

## 3. `/admin/users`
- Thanh lọc (đồng bộ vào URL query để F5/chia sẻ giữ nguyên): ô tìm (debounce 300 ms), select Trạng thái (Tất cả/Hoạt động/Bị khoá/Chưa xác thực/Đã xoá), Nguồn (Tất cả/Email/Google/Facebook), Có búp bê (Tất cả/Có/Không), Từ ngày–Đến ngày (`type="date"`), nút "Xoá lọc", nút "Xuất CSV" (tải theo bộ lọc hiện tại).
- Bảng: Email (+ tên dòng nhỏ) · Nguồn (badge) · Xác thực (✓/✗) · Trạng thái (Hoạt động xanh / Bị khoá đỏ / Đã xoá xám) · Búp bê (số) · Đăng ký · Đăng nhập gần nhất. Tiêu đề cột Email, Đăng ký, Đăng nhập bấm để sắp (mũi tên chỉ chiều, `aria-sort`).
- Phân trang 20 dòng: "Trang X / Y · Z người dùng", Trước/Sau.
- Nút "Tạo người dùng" ⇒ modal (email, họ tên, checkbox "Gửi email mời đặt mật khẩu" mặc định bật) ⇒ thành công chuyển tới trang chi tiết.
- Bấm dòng ⇒ `/admin/users/{id}`.
## 4. `/admin/users/[id]`
- Đầu trang: email, tên, các badge (nguồn, xác thực, trạng thái); nếu khoá: hộp đỏ "Bị khoá: {lockReason}".
- Cột trái (thẻ): Thông tin (sửa họ tên/email tại chỗ, nút Lưu), Ngày đăng ký, Đăng nhập gần nhất, Phiên còn hiệu lực (số).
- Cột phải: Hộ chiếu (XP, cấp, số tem, số check-in) · Búp bê đã sở hữu (bảng: tên, ngày mở khoá, nút "Gỡ" ⇒ ConfirmDialog có ô lý do bắt buộc) · Phiếu yêu cầu gần đây (mã, loại, trạng thái; link `/admin/requests?code=` CHỈ hiện nếu loại AccountSupport vì Admin chỉ xem được loại đó).
- Thanh hành động (nút phụ, nhóm theo mức nguy hiểm, mọi nút có ConfirmDialog):
  An toàn: Xác thực email · Gửi lại email xác thực · Gửi email đặt lại mật khẩu · Đăng xuất mọi thiết bị.
  Hạn chế: Khoá (lý do bắt buộc) / Mở khoá.
  Nguy hiểm (đỏ): Xoá (mềm) / Khôi phục · Ẩn danh vĩnh viễn (chỉ khi đã xoá; ô gõ đúng `XOA VINH VIEN` mới bật nút).
- Sau mỗi thao tác: toast + tải lại chi tiết.
## 5. `/admin/staff`
- Bảng: Tên hiển thị (+ username) · Role (badge "Quản trị kỹ thuật"/"Quản lý kinh doanh") · Trạng thái (Hoạt động/Đã tắt/Đang bị khoá đăng nhập) · 2FA (✓/Chưa đăng ký) · Phải đổi mật khẩu · Đăng nhập gần nhất · ⋯ menu.
- Dòng của CHÍNH MÌNH: nhãn "Bạn", ẩn các hành động bị cấm (đổi role, tắt, đặt lại mật khẩu, đặt lại 2FA) — vẫn cho sửa tên/email.
- Tạo nhân viên: modal (username, tên hiển thị, email, role) ⇒ `OneTimeSecret` hiện mật khẩu tạm + hướng dẫn "Gửi mật khẩu này cho nhân viên qua kênh riêng. Lần đăng nhập đầu sẽ bắt đổi mật khẩu và đăng ký 2FA." Đóng modal = không xem lại được.
- Menu ⋯: Sửa · Đổi role · Tắt/Bật · Đặt lại mật khẩu (⇒ OneTimeSecret) · Đặt lại 2FA · Mở khoá đăng nhập (chỉ khi đang bị khoá) · Phiên đăng nhập (drawer liệt kê + "Đăng xuất tất cả").
## 6. Test
`ConfirmDialog.test.tsx`: có `requireText` ⇒ nút xác nhận disabled tới khi gõ đúng; `requireReason` ⇒ disabled khi lý do rỗng; Esc đóng; focus vào nút Huỷ khi mở (an toàn mặc định).
## 7. Kiểm chứng
| Thao tác | Mong đợi |
|---|---|
| `npx tsc --noEmit && npm run lint && npm test && npm run build` | PASS |
| Lọc "Bị khoá" + F5 | bộ lọc giữ nguyên (URL) |
| Khoá user đang đăng nhập ở trình duyệt khác | sau ≤ 15 phút (hết access token) user bị đăng xuất, không refresh được |
| Admin tự mở menu dòng của mình | không có "Đổi role", "Tắt" |
| Manager vào `/admin/users` | màn không có quyền |
## 8. Commit
`feat(admin-web): V16 trang quản lý người dùng và nhân viên đầy đủ`
