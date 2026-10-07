# 02 — Tổng hợp issue đã đọc & nơi xử lý

Nguồn: `docs/fix-plan/FINDINGS.md` (F-001…F-044), `docs/redesign/dolls/FINDINGS.md` (F1…F10), các báo cáo R00–R06, P00–P09,
và lần rà code ngày 2026-10-02 (đánh dấu **N-xx** — phát hiện mới).

## A. Issue cũ còn mở
| Mã | Nội dung ngắn | Mức | Xử lý ở |
|---|---|---|---|
| F-001 | Điền kết quả kiểm tra lạm dụng secret đã lộ | 🔴 | Chủ dự án tự làm (không phải code) |
| F-003 | Rate limiter lưu RAM từng instance | 🟡 | D13 — để sau |
| F-004 | Bảng `refresh_tokens` không ai dọn | 🟢 | **V01** (dịch vụ dọn dẹp nền) |
| F-005 | Đổi secret HMAC làm hỏng QR đã in | 🟠 | Đã đóng bởi F-035 (chỉ có `VID-DEV`); V07 thêm cảnh báo trong admin |
| F-007 | Groq luôn là provider chính | 🟡 | D13 — để sau |
| F-009 | MiniMax 200 kèm lỗi trong body | 🟢 | D13 — để sau |
| F-012 | Key MiniMax không hợp lệ | 🟠 | Chủ dự án tạo key mới |
| F-015 | Reset mật khẩu không thu hồi phiên | 🟠 | **V15** |
| F-016 | Phát hiện token reuse đăng xuất nhầm | 🟡 | V02 kiểm lại single-flight; phần backend để sau |
| F-017 | Token admin trong localStorage | 🟠 | **V04 + V06** |
| F-019 | Rate limiter không nhận ra user đăng nhập | 🟡 | **V10** (đặt `UseAuthentication` trước `UseRateLimiter`) |
| F-020, F-021 | Cấu hình deploy GCP | 🟠 | D13 — khi làm hạ tầng |
| F-022 | `.dockerignore` không loại `.env` | 🟡 | **V01** (1 dòng, an toàn) |
| F-027 | DTO trùng tên trong Application | 🟡 | để sau (ghi chú) |
| F-030 | 3.621 traveler trong DB dev | 🔴 | Chủ dự án xác nhận nguồn; V00 ghi lại số hiện tại |
| F-033 | Tài khoản demo mật khẩu công khai | 🗑️ | Giữ có chủ đích (demo). Không đụng |
| F-037 | Thiếu R2 ⇒ mọi trang admin 500 | 🟡 | **V01** (R2 khởi tạo lười) |
| F-038 | Admin `admin/123456` ở mọi môi trường | 🔴 | **V03** |
| F-039 | Auto-refresh phiên không chạy ⇒ bị đăng xuất sau 15' | 🟠 | **V02** (phương án a) — cần cho luồng quét QR |
| F-040 | Biến OAuth rỗng ⇒ mọi request 500 | 🟡 | **V01** |
| F-044 | Admin filter trả 401 thay vì 403 | 🟡 | **V04** (thay hẳn filter) |
| Dolls F2 | Form Liên hệ không gửi lên server | 🟠 | **V13 + V14** |
| Dolls F3 | Loại yêu cầu Liên hệ chưa đúng | 🟡 | **V13 + V14** |
| Dolls F4 | Sản phẩm mẫu giả trong `data.ts` | 🟡 | **V23** (xoá) |
| Dolls F6 | Chưa có e2e trang Búp bê | 🟢 | **V25** |
| Dolls F7 / TASK-P10 | Tên điểm check-in, chương truyện, voucher chỉ 1 ngôn ngữ | 🟠 | **V24** (chạy TASK-P10 bên trong) |

## B. Phát hiện mới khi rà code (2026-10-02)
| Mã | File | Mô tả | Mức | Xử lý ở |
|---|---|---|---|---|
| N-01 | `AdminController.GetAccounts` | Trả nguyên entity `PassportAccount` ⇒ lộ `passwordHash`, `emailVerificationToken`, `passwordResetToken` ra trình duyệt admin | 🔴 | **V05** (DTO tạm) → V15 |
| N-02 | `AdminController.GetCharacters/CreateCharacter/UpdateCharacter`, `ToggleAccountLock` | Trả nguyên entity EF (vòng tham chiếu, lộ cột nội bộ) | 🟡 | V05 / V07 |
| N-03 | `GamificationController.ClaimDoll` + `CheckinService.ClaimDollAsync` | Hai bản logic mở khoá khác nhau; bản trong service không ai gọi | 🟡 | **V10** |
| N-04 | `CheckinService` bước 2 | `accuracyMeters` do client gửi được cộng THẲNG vào bán kính, không giới hạn ⇒ gửi `accuracyMeters=100000` là check-in ở bất kỳ đâu | 🔴 | **V18** |
| N-05 | `GamificationController.GetNearbyCheckpoints` | Dùng bán kính cứng 100 m, khác bán kính từng điểm khi check-in ⇒ danh sách "gần bạn" và kết quả check-in mâu thuẫn | 🟡 | **V18** |
| N-06 | `lib/geolocation.ts` | `maximumAge: 30000` + `enableHighAccuracy:false` ⇒ có thể dùng vị trí cũ 30 s/kém chính xác cho check-in | 🟠 | **V18** |
| N-07 | Thưởng búp bê theo vùng | So khớp CHUỖI `products.region` = `checkpoints.region` ("Hà Nội"); gõ khác dấu/khoảng trắng là mất thưởng | 🟡 | **V07** (dùng `region_id`, fallback chuỗi) |
| N-08 | `VietnamMap.tsx` | Dùng bản đồ 63 tỉnh cũ (simplemaps) ghép mờ sang 34 tỉnh mới bằng `includes()`; tên lỗi ("Quàng Nam", "Ðong Tháp" ký tự Ð lạ, vùng gộp "Đông Bắc", "Đồng Bằng Sông Hồng") ⇒ tô sai tỉnh; KHÔNG có Hoàng Sa, Trường Sa | 🔴 | **V21** |
| N-09 | `public/data/vietnam-merged.geojson` | Có sẵn 34 tỉnh đúng mã nhưng KHÔNG có quần đảo Hoàng Sa/Trường Sa | 🟠 | **V21** (vẽ thêm) |
| N-10 | Admin: `middleware.ts` | Chỉ bảo vệ 3 route, dựa vào cookie JS đọc được; Next 16 đã đổi tên thành `proxy` | 🟠 | **V06** (xoá) |
| N-11 | Admin JWT | Ký cùng secret/issuer/audience với JWT khách; có claim `tid` ⇒ `BaseController` thử coi admin là traveler | 🟠 | **V04** (bỏ JWT admin) |
| N-12 | `AuthController.DebugJwt` (`GET /debug-jwt`) | Endpoint debug còn sót | 🟢 | **V01** (xoá) |
| N-13 | `ExceptionHandlingMiddleware` | `DEBUG_EXCEPTIONS=true` in nội dung exception ra client ở MỌI môi trường | 🟠 | **V01** (chỉ Development) |
| N-14 | QR in ra chỉ là chuỗi `VID-…` | Camera điện thoại quét ra chữ, không mở web ⇒ khách phải tự vào web rồi bật máy quét trong web | 🟠 | **V07 + V11** (QR = URL) |
| N-15 | `DollToken` | "Thu hồi" và "đã dùng" cùng là `is_used` ⇒ không phân biệt mã bị thu hồi với mã đã nhận | 🟡 | **V07** |
| N-16 | `GetDolls` (admin) | Lọc theo `characters.product_id` trong khi P03a đã chuyển sang `products.model_id` ⇒ búp bê gắn model kiểu mới có thể không hiện | 🟠 | **V07** |
| N-17 | Lock tài khoản khách | Không thu hồi refresh token ⇒ user bị khoá vẫn dùng được tới 30 ngày | 🟠 | **V15** |
| N-18 | `I18N-GLOSSARY.md` | Vẫn ghi tên nhân vật "Mai" | 🟢 | **V24** |
| N-19 | `.env.example` | R2 mô tả "TTS audio, 7-day TTL" ⇒ nếu lifecycle áp cho cả bucket, model 3D sẽ bị XOÁ sau 7 ngày | 🔴 | **V00** kiểm, **V08** |
| N-20 | `DESIGN-BRIEF.md` mục 2 | Cấm glassmorphism — trái quyết định D9 | 🟢 | **V19** |
| N-21 | `AdminController.UploadCharacterModel` | Đọc cả file vào RAM, giới hạn 10 MB, model thật (nangtam 4 MB, avatar 6,4 MB) sát giới hạn | 🟡 | **V08** (presigned) |
| N-22 | Seed "Trường ĐH FPT" | Trùng toạ độ với checkpoint test "Nhà của bạn", bán kính 500 m | 🟢 | Ghi chú; V18 không đụng dữ liệu |
| N-23 | `DatabaseSeeder` upsert `characters` | `ON CONFLICT … SET model_url = EXCLUDED.model_url` chạy mỗi lần khởi động ⇒ ghi đè URL model mà Manager đã upload lên R2 về `/models/*.glb` | 🟠 | **V07** |
| N-24 | `Canvas.tsx` login thành công | Luôn chuyển sang màn Hồ sơ ⇒ phá luồng "đăng nhập xong tự mở khoá" | 🟡 | **V11** |
| N-25 | `ChatController` | Server không kiểm sở hữu búp bê hay giới hạn khách — chỉ frontend chặn ⇒ gọi API trực tiếp là chat AI miễn phí không giới hạn | 🔴 | **V26** |
