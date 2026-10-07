# TASK-V3-09 — Rà soát tính năng ẩn danh / khách cũ có ảnh hưởng bản hiện tại không

| Mục | Giá trị |
|---|---|
| Giai đoạn | 1 |
| Phụ thuộc | V3-08 |
| Effort | M |
| Skill | `security-review`, `e2e-testing` |

## 1. Mục tiêu (kiểm được)
`docs/v3/V3-09-ANONYMOUS-AUDIT.md` liệt kê mọi phần "khách/ẩn danh" còn trong code, trạng thái (còn dùng / code chết), rủi ro, đề xuất (GIỮ / GỠ / SỬA) và kết quả 6 kịch bản ở mục 4. Lỗi nhỏ an toàn sửa luôn; lỗi lớn và **xoá bảng DB phải hỏi** trước.

## 2. Hiện trạng cần rà
- D14: `guest_chat_usage`, `GUEST_CHAT_LIMIT`, `GUEST_IP_HASH_KEY`, `ChatQuotaService` nhánh IP (sau V3-08 không còn gọi?).
- Mã QR chờ: `lib/pendingClaim.ts` (D6: lưu 24 giờ trên trình duyệt — localStorage?), `PendingClaimRunner.tsx`.
- `chatHistory.ts` (lịch sử chat lưu trình duyệt?), `pendingChat` mới (V3-08).
- `claim_failures` (khoá IP claim sai) — phụ thuộc IP đúng (V3-03/04).
- Mọi chỗ `localStorage`/`sessionStorage`: `grep -rn "localStorage\|sessionStorage" frontend/src --include=*.ts*`.
- Endpoint `[AllowAnonymous]`: `grep -rn "AllowAnonymous" backend/WebApi --include=*.cs`.

## 3. Phạm vi file
TẠO `docs/v3/V3-09-ANONYMOUS-AUDIT.md`, `e2e/anonymous.spec.ts`. Sửa nhỏ: chỉ các file trong bảng audit được đánh "SỬA — an toàn", liệt kê trong báo cáo.

## 4. Kịch bản phải chạy
1. Khách → đăng nhập A → đăng xuất → đăng nhập B: B không thấy chat, búp bê, câu hỏi chờ, mã QR chờ của A.
2. Khách quét QR → đóng trình duyệt → hôm sau mở lại → đăng nhập: mã chờ còn trong 24 giờ thì mở khoá, quá hạn thì hướng dẫn quét lại, không lỗi.
3. Hai tab: tab 1 đăng nhập, tab 2 vẫn khách ⇒ F5 tab 2 thấy đã đăng nhập; không vòng lặp chuyển hướng.
4. Xoá cookie giữa chừng ⇒ không vòng lặp, quay về trạng thái khách.
5. Máy dùng chung: đăng xuất xong, `localStorage`/`sessionStorage` không còn dữ liệu cá nhân (email, lịch sử chat, mã QR).
6. Mọi endpoint `[AllowAnonymous]` liệt kê ra đều có lý do; endpoint dev (`gamification/create-test-checkpoint`) chỉ chạy ở Development.

## 5. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `npx playwright test e2e/anonymous.spec.ts` | PASS |
| build + test | PASS |

## 6. Commit
`test(auth): V3-09 rà soát tính năng ẩn danh/khách + sửa nhỏ`
