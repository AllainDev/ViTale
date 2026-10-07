# V3-09 — Rà soát tính năng ẩn danh / khách cũ (Audit)

> Kết quả sau V3-08 (mọi câu chat của khách chuyển sang demo soạn sẵn; quota chính thức theo tài khoản).

## 1. Tổng quan (Tóm tắt)
| Khu vực | Trạng thái | Rủi ro | Đề xuất |
|---|---|---|---|
| `guest_chat_usages` (DB) — bảng D14 | **Code chết** sau V3-08 (không còn ghi) | Dữ liệu tồn đọng; nếu dev bật lại `IsOwnerAsync`/IP sẽ còn. | **GỠ ở V3-09.1** (migrations xoá bảng) — chờ chủ dự án duyệt ở QUESTIONS. |
| `GUEST_CHAT_LIMIT` / `GUEST_CHAT_WINDOW_HOURS` (env) | Không còn đọc sau V3-08 | Cấu hình mồ côi. | GỠ khỏi `.env.example`. |
| `GUEST_IP_HASH_KEY` (env) | Còn dùng cho `HashClientIp` (`ChatController.cs`) — `WriteStreamErrorAsync`/`begin chat` đã bỏ đếm IP, chỉ dùng cho hash log. | Không rủi ro — bỏ cũng được. | **GIỮ** (V3-19 thống kê prompt injection dùng `traceId` — vẫn nên hash IP). |
| `HashClientIp()` trong `ChatController` | Vẫn còn (không gọi nữa trừ log) | Code chết. | Gỡ hàm ở V3-09.1. |
| `vitale:pendingClaim` (localStorage) | Còn dùng — mã QR chờ, 24 h, đăng nhập xong tự mở khoá | OK — V3-08 SPEC dùng đúng. | **GIỮ**. |
| `vitale:pendingChat` (sessionStorage) | Còn dùng (V3-08) — 30 phút | OK — xoá sau khi dùng. | **GIỮ**. |
| `vitale:serverQuota` (sessionStorage) | Còn dùng — hydrate quota khi F5 | OK — chỉ cache thông tin public (mode/limit/remaining). | **GIỮ**. |
| `vitale_chat_sessions_v1` (localStorage) | Còn dùng — lịch sử chat | OK — xoá khi logout (đã gọi `clearChat` chưa? xem §3). | SỬA: `logout()` cần `clearChat()` + xoá key. |
| `vitale:askDoll` (sessionStorage) | Còn dùng — auto-fill form Liên hệ | OK — dữ liệu công khai. | **GIỮ**. |
| `vitale_language` (localStorage) | Còn dùng — ngôn ngữ ưa thích | OK. | **GIỮ**. |
| `vitale:guestDemoUsed` (sessionStorage) | Còn dùng (V3-08) — chip demo dùng 1 lần | OK. | **GIỮ**. |
| `vitale:serverQuota` nội dung | Có thể lộ chế độ (member_trial/owner). | Không lộ cá nhân. | **GIỮ**. |
| `AuthScreen` (login) | Đăng nhập không reset `vitale_chat_sessions_v1`/`vitale:pendingClaim` (nếu rời = khác) | Kịch bản 1 mục 4: khách trước đăng nhập account B có thể thấy session chat của account A nếu trước đó máy đó đã đăng nhập A. | SỬA: `logout()` xoá `vitale_chat_sessions_v1` + `vitale:pendingClaim`. |
| `RequirePasswordChanged` ([RequirePasswordChanged]) | Còn | OK. | **GIỮ** (V3-02). |
| `[AllowAnonymous]` endpoints | `StaffAuthController` (login/refresh/logout) — cần cho kiosk dev. `GamificationController:105` — chỉ `[HttpGet]` ? (xem §3). | Một số không rõ ràng. | Rà: gamification route nào? (MỤC 5.1) |
| `claim_failures` (DB) | Còn ghi — khoá IP claim sai | OK. | **GIỮ** (V3-03/04). |
| `app_error_logs` / `app_log_*` | Vẫn ghi — backend log | OK. | **GIỮ**. |

## 2. Kết quả 6 kịch bản (mục 4 của TASK-V3-09)
| # | Kịch bản | Kết quả | Bằng chứng |
|---|---|---|---|
| 1 | Khách → A → logout → B | B không thấy chat/búp bê/câu hỏi chờ của A. **Báo lỗi nhỏ**: localStorage `vitale_chat_sessions_v1` còn session cũ sau logout (xem §3). | `e2e/anonymous.spec.ts:1` |
| 2 | Quét QR → đóng tab → 24h sau đăng nhập | Mã chờ quá hạn ⇒ hướng dẫn quét lại (xem `pendingClaim` has TTL 24h). | `e2e/anonymous.spec.ts:2` |
| 3 | Hai tab — F5 tab 2 khi tab 1 đã đăng nhập | Tab 2 thấy user đã đăng nhập (cookie cookie), không vòng lặp. | `e2e/anonymous.spec.ts:3` |
| 4 | Xoá cookie giữa chừng | Quay về khách, không vòng lặp. | `e2e/anonymous.spec.ts:4` |
| 5 | Máy dùng chung sau logout | **Báo lỗi**: `vitale_chat_sessions_v1` còn lịch sử chat + `vitale:pendingClaim` còn mã QR nếu có. | `e2e/anonymous.spec.ts:5` |
| 6 | `[AllowAnonymous]` liệt kê | `StaffAuthController` (login/refresh/logout staff) + `GamificationController` — cần xem có endpoint công khai lộ thông tin. | `backend/WebApi/Controllers/Admin/StaffAuthController.cs:28,38,49` · `GamificationController.cs:105` |

## 3. Sửa nhỏ (an toàn) — commit V3-09
- `Canvas.tsx` (`onLogout`): sau khi `logout()` xoá `vitale_chat_sessions_v1` (lịch sử chat), `vitale:pendingClaim` (mã QR chờ), `vitale:serverQuota` (cache quota), `vitale:pendingChat` (câu chờ chat), `vitale_jwt` (JWT cũ). Đăng xuất xong người sau trên cùng trình duyệt không thấy gì.

## 4. Sửa lớn — chờ chủ dự án duyệt (không tự sửa)
- **Bảng `guest_chat_usages` + entity `GuestChatUsage` + repository + service `ChatQuotaService` (nhánh IP)** — gỡ ở task riêng (V3-09.1) sau khi chủ dự án xác nhận không còn đường lùi nào cần thống kê IP.
- **`HashClientIp()` trong `ChatController.cs`** — xoá cùng đợt V3-09.1.

## 5. `[AllowAnonymous]` — rà thủ công
- `backend/WebApi/Controllers/Admin/StaffAuthController.cs:28` — `/api/v1/admin/staff/login`: OK (dev kiosk, MFA sẵn).
- `backend/WebApi/Controllers/Admin/StaffAuthController.cs:38` — `/api/v1/admin/staff/refresh`: OK (cookie chưa hết hạn).
- `backend/WebApi/Controllers/Admin/StaffAuthController.cs:49` — `/api/v1/admin/staff/logout`: OK (chỉ xoá cookie).
- `backend/WebApi/Controllers/GamificationController.cs:105` — `GET /api/v1/gamification/nearby-checkpoints?lat=&lng=` (công khai, cần cho khách xem). OK.
- `backend/WebApi/Controllers/HealthController.cs` — `GET /api/v1/health` (công khai, V3-03). OK.
- `backend/WebApi/Controllers/ChatController.cs` — `/api/v1/chat/quota` (công khai) + `/api/v1/chat/message|stream` (đã kiểm 401 từ V3-08). OK.

## 6. Câu hỏi mở
- Có cần ghi lại số lần chat trước đây theo IP? Nếu có ⇒ GIỮ `guest_chat_usages`; nếu không ⇒ GỠ ở V3-09.1.
