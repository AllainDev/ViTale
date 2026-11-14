# Trang "Traffic" trong admin — bản thiết kế

Ngày: 2026-11-14 · Người yêu cầu: chủ dự án · Mockup: `traffic-dashboard-v2` (visual companion, dữ liệu giả)

## 1. Ý định và lý do

Chủ dự án đang xem traffic trên Cloudflare (Requests, Unique Visitors, Top paths / countries / browsers / OS / device types / user agents) và muốn **một trang thống kê riêng trong admin, chi tiết và đẹp như Cloudflare**, nhưng trả lời câu hỏi của ViTale:

- Có bao nhiêu **người dùng thật** (không trùng lặp), bao nhiêu **lượt xem trang**?
- **Trang nào** được dùng nhiều nhất?
- Khách dùng **thiết bị / hệ điều hành / trình duyệt / màn hình** gì, ở **nước** nào?
- **Chat với Nàng Tấm**: bao nhiêu câu theo thời gian, chia khách / tài khoản thường / Premium; trung bình mỗi người chat bao nhiêu câu; bao nhiêu lần chạm hạn mức; tốn bao nhiêu token AI.

Số liệu Cloudflare hiện bị bot làm méo: ~962/1,4k request có trình duyệt "Unknown/Others", 551 lỗi 4xx từ máy quét `/.env`, `/credentials.yml`; IP đứng đầu là máy Google Cloud. Trang này phải đếm **người thật**.

## 2. Mục tiêu

1. Mục mới **"Traffic"** trong menu admin, **cả Admin và Manager** xem được. Chủ dự án: "số liệu kĩ thuật là của admin, số liệu kinh doanh của manager; khó chọn thì cả 2 cũng được" — trang này trộn cả hai (lưu lượng/thiết bị = kỹ thuật, chat theo nhóm/tài khoản mới = kinh doanh) ⇒ cho cả 2 vai trò. Hiện `StaffPolicies.Manager` chỉ nhận Manager ⇒ endpoint mới cần policy nhận cả hai.
2. Bố cục theo mockup v2 (mục 6), chủ dự án nhấn mạnh: **dùng nhiều biểu đồ đường (area) và cột chồng theo thời gian**; danh sách thanh ngang chỉ để xếp hạng.
3. Khoảng thời gian: 24 giờ (cột/điểm theo giờ), 7 ngày và 30 ngày (theo ngày), tuỳ chọn từ–đến. Mỗi thẻ số có % thay đổi so với kỳ trước cùng độ dài.
4. Bộ lọc thiết bị / quốc gia / trang áp cho mọi biểu đồ lưu lượng.
5. **Không xoá dữ liệu thống kê** (chủ dự án: "ko xóa") — bỏ việc xoá `analytics_events` > 90 ngày.

## 3. Không làm (non-goals)

- **Không có bot / máy quét / user agent thô** (chủ dự án: "ko cần bot"). Không ghi log mọi request ở server.
- Không thay Cloudflare; không tích hợp API Cloudflare.
- Không theo dõi cá nhân: không lưu IP, không lưu nội dung câu chat, không ghép lượt xem với email.
- Không thời gian thực từng giây (tự làm mới mỗi phút là đủ).

## 4. Anti-goals (chạy được mà vẫn là thất bại)

- Số "người dùng duy nhất" bị thổi phồng bởi bot hoặc đếm mỗi tab là 1 người.
- Trang chậm dần theo thời gian vì dữ liệu giữ vĩnh viễn (chọn 30 ngày / cả năm phải mở trong vài giây).
- Thu thập làm chậm hoặc làm hỏng trang của khách (thống kê không bao giờ được ném lỗi, không chặn render).
- Biểu đồ khó đọc: nhiều trục y, màu cầu vồng, số trên mọi điểm.

## 5. Ràng buộc (đã xác minh trong repo)

- Backend .NET 10 / EF Core 9.0.6 / PostgreSQL 16; frontend Next.js 16.2.9 (đọc `frontend/node_modules/next/dist/docs/` trước khi viết code Next), React 19, Tailwind 4, **recharts 3.9 đã cài** (dùng nó, không thêm thư viện biểu đồ).
- Đã có sẵn và nên tái dùng:
  - `frontend/src/lib/analytics.ts` — `track()` gửi `navigator.sendBeacon` (text/plain) tới `POST /api/v1/events`; `sessionId` hiện ở **sessionStorage** (mỗi tab một mã).
  - `backend/WebApi/Controllers/EventsController.cs` + `Domain/Entities/AnalyticsEvent.cs` — danh sách tên/khoá props cho phép, không lưu IP, props ≤ 40 ký tự, `device` suy từ UA (chỉ mobile/desktop), quốc gia từ header `CF-IPCountry` / `X-Country`, có rate limit theo IP.
  - `backend/WebApi/Controllers/Admin/ReportsController.cs` — `ResolveRange` (giờ VN, tối đa 366 ngày), mẫu gom theo ngày; policy `StaffPolicies.Manager`.
  - `MaintenanceCleanupService` — đang xoá `analytics_events` > 90 ngày (dòng ~77): **bỏ**.
  - Admin: `frontend/src/components/admin/adminNav.ts`, trang `frontend/src/app/admin/*`.
- Quy ước: cột DB `HasColumnName("snake_case")`; Id `Guid.CreateVersion7()`; `Application` không tham chiếu EF; không sửa migration đã sinh; `.ps1` chỉ ASCII; site đang chạy thật — không đổi link QR `/scan#t=`, `DOLL_TOKEN_HMAC_SECRET`, định dạng token.
- Bản tiếng Việt + tiếng Anh cho chữ hiển thị trong admin theo cách các trang admin hiện có đang làm.

## 6. Bố cục trang (theo mockup v2)

Hàng trên: chọn khoảng (24 giờ / 7 ngày / 30 ngày / tuỳ chọn) · bộ lọc thiết bị / quốc gia / trang.

**Thẻ số** (số lớn + % so kỳ trước + sparkline): Người dùng duy nhất · Lượt xem trang · Câu chat · TB câu / người chat · Tài khoản mới.

**Lưu lượng**
- Người dùng duy nhất theo thời gian — area 1 đường.
- Lượt xem trang theo thời gian — area 1 đường.
- Lượt xem theo trang — cột chồng (4 trang nhiều nhất + "Khác").
- Người mới vs quay lại — 2 đường.

**Thiết bị & nơi truy cập** (cột chồng theo thời gian, tối đa 4 nhóm + "Khác")
- Loại thiết bị (điện thoại / máy tính / máy tính bảng).
- Hệ điều hành (iOS / Android / Windows / macOS / Khác).
- Trình duyệt — **tách riêng trình duyệt trong app Zalo và Facebook** (phổ biến ở VN).
- Quốc gia.

**Chat với Nàng Tấm**
- Câu chat theo thời gian — cột chồng khách / tài khoản thường / Premium.
- Số người chat theo thời gian — area.
- Lần chạm hết hạn mức — cột chồng (khách hết lượt / tài khoản thường hết lượt / Premium hết lượt).
- Token AI đã dùng so với ngân sách `CHAT_GLOBAL_DAILY_TOKENS` — theo ngày (dữ liệu token hiện chỉ có theo ngày).

**Xếp hạng** (thanh ngang, cả khoảng): Trang · Quốc gia · Kích thước màn hình (+ trình duyệt, HĐH nếu cần chỗ).

Quy tắc vẽ (skill `dataviz`): một trục y; màu theo thứ tự cố định và **màu đi theo nhóm, không theo thứ hạng** (lọc không đổi màu nhóm còn lại); tối đa 5 nhóm/biểu đồ, còn lại gộp "Khác"; luôn có chú thích kèm tổng; di chuột hiện tooltip; trục/lưới nhạt; tông màu admin hiện có.

## 7. Thu thập dữ liệu (quyết định đã chốt với chủ dự án + phần tôi chọn)

Đã chốt: đếm **người thật** bằng tín hiệu từ trình duyệt (bot không chạy JS ⇒ tự loại); không bot; giữ vĩnh viễn.

Tôi chọn (builder được điều chỉnh nếu có lý do):

1. **Lượt xem trang**: mỗi lần đổi route (kể cả điều hướng client-side), frontend gửi 1 sự kiện `page_view` qua `track()` hiện có. Props: `path` (đã chuẩn hoá: bỏ query/hash; gộp tham số động như `/scan#t=…` → `/scan`, slug điểm đến → mẫu route), `device`, `os`, `browser`, `screen` (vd. `390x844`, làm tròn theo bucket nếu cần), `source` (referrer domain rút gọn, tuỳ chọn).
2. **Mã khách ẩn danh dài hạn**: thêm mã ngẫu nhiên lưu **localStorage** (khác `sessionId` theo tab) để đếm người dùng duy nhất và người quay lại. Không phải cookie theo dõi bên thứ ba, không gắn IP. Chủ dự án chốt: **không có banner hỏi đồng ý**, chỉ thêm một câu giải thích vào trang `/privacy` (vi + en).
3. **Phân tích User-Agent ở server** (một hàm thuần, có test): device (mobile / tablet / desktop), OS, browser, cờ in-app Zalo / Facebook / Instagram. Không lưu chuỗi UA thô.
4. **Chat lấy từ server, không từ beacon** (beacon có thể bị chặn bởi trình chặn quảng cáo): ghi sự kiện phía server tại thời điểm giữ lượt thành công / hết lượt trong luồng chat (`ChatQuotaService` / `ChatController`), kèm nhóm `guest` / `member` / `premium`, và traveler id để đếm người chat. Sự kiện client `chat_message` hiện có có thể giữ cho phễu cũ.
5. **Tài khoản mới**: từ `PassportAccounts.CreatedAt` (như `ReportsController.Overview`).
6. **Mở rộng `AnalyticsEvent`** thay vì tạo hệ thống mới: thêm tên `page_view`, các khoá props mới; trường visitor id (cột riêng, có index) thay vì nhét trong JSON. Giới hạn kích thước giữ nguyên.

## 8. Lưu trữ và hiệu năng

- Bỏ xoá `analytics_events` > 90 ngày.
- Tôi đoán cần **bảng tổng hợp theo giờ** (vd. `traffic_hourly`: giờ, chiều (path/device/os/browser/country/screen), giá trị, số lượt, số người duy nhất) do job nền cập nhật (`MaintenanceCleanupService` đã có khung chạy định kỳ). Trang admin đọc bảng tổng hợp cho các khoảng dài; dữ liệu giờ hiện tại đọc trực tiếp. Lưu ý: **người dùng duy nhất không cộng dồn được** giữa các giờ — với khoảng nhiều ngày cần đếm distinct trên dữ liệu gốc (SQL `COUNT(DISTINCT)`, có index theo thời gian) hoặc lưu thêm tổng hợp theo ngày. Builder chọn cách, miễn đạt anti-goal "mở trong vài giây".
- Gom bằng SQL, không kéo hàng triệu dòng về RAM (ReportsController hiện kéo về RAM — có ghi `ponytail` về giới hạn này).

## 9. API

Một endpoint đọc cho trang, ví dụ `GET /api/v1/admin/traffic?from&to&device&country&path` trả: các thẻ số (+ kỳ trước), chuỗi theo thời gian cho từng biểu đồ (bucket giờ nếu khoảng ≤ 2 ngày, ngày nếu dài hơn — giờ VN), danh sách xếp hạng. Policy cho cả Admin và Manager. Tách nhiều endpoint nếu builder thấy cần.

## 10. Kiểm chứng

- Unit test: phân tích UA (iPhone Safari, Android Chrome, Zalo in-app, Facebook in-app, Windows Chrome/Edge, macOS Safari, iPad), chuẩn hoá path, gom bucket giờ/ngày theo giờ VN.
- Integration test: `POST /events` với `page_view` lưu đúng; endpoint traffic trả đúng số trên dữ liệu seed (unique visitors không đếm trùng; lọc thiết bị áp đúng); quyền Admin + Manager được, khách bị chặn.
- Jest: gửi `page_view` khi đổi route, không ném khi `sendBeacon` lỗi; trang admin render với dữ liệu giả.
- `scripts/verify.ps1` PASS; mở trang thật bằng trình duyệt và chụp màn hình để soát bố cục (nhãn chồng nhau, tràn).

## 11. Rủi ro / điều builder phải kiểm

- **Quốc gia**: `frontend/worker/proxy.ts` proxy `vitale.com.vn/api/v1/*` và đặt `X-Country` từ `CF-IPCountry` (đã xác minh dòng 42), `EventsController` đọc header đó ⇒ nhiều khả năng đã có. Vẫn kiểm vài dòng `analytics_events` thật trên production xem `country` có giá trị; nếu beacon đi thẳng `api.vitale.com.vn` thì đi vòng qua Worker.
- Traveler ẩn danh rỗng bị xoá sau 30 ngày — sự kiện giữ vĩnh viễn không được phụ thuộc vào việc traveler còn tồn tại.
- **`ReportsController.Insights` kéo MỌI sự kiện trong khoảng về RAM** (dòng ~163) — `page_view` sẽ làm bảng phình ⇒ phải lọc theo tên sự kiện ở đó.

## 11b. Quyết định bổ sung sau vòng review (lựa chọn của Claude)

- **Xoá tài khoản** (`AccountDataEraser`): đặt `traveler_id = NULL` trên `analytics_events` của người đó — số đếm giữ nguyên, không còn liên kết người. Cập nhật đoạn "giữ dữ liệu bao lâu" ở `/privacy` cho khớp (thống kê ẩn danh giữ lâu dài).
- **Lịch sử trước khi ra mắt**: lượt xem trang / thiết bị bắt đầu từ ngày deploy (không có nguồn cũ). Chat **backfill** từ `chat_messages` (câu hỏi của người dùng, có thời gian + traveler) và token theo ngày từ `chat_daily_usage`; nhóm khách/thường/Premium tại thời điểm cũ không khôi phục được ⇒ nhóm "Không rõ". Thẻ % so kỳ trước hiện "—" khi kỳ trước chưa có dữ liệu.
- **"Chạm hạn mức"**: đếm **số người khác nhau mỗi ngày** (không đếm từng lần thử lại), 4 nhóm: khách hết lượt (`GUEST_LIMIT_REACHED`), tài khoản hết lượt (`CHAT_DAILY_LIMIT_REACHED`, tách thường/Premium), chặn theo IP (`CHAT_IP_LIMIT_REACHED`), **hết ngân sách AI hệ thống** (`CHAT_BUDGET_EXHAUSTED` — quan trọng nhất để vận hành). `CHAT_EMAIL_UNVERIFIED` không phải hạn mức ⇒ không tính.

## 12. Để lại cho builder

Tên bảng/cột/endpoint cụ thể, cách tổng hợp (job nền hay view), chia component frontend, bucket kích thước màn hình, cách chuẩn hoá path cho từng route.
