# 00 — Quyết định đợt 3 (nguồn sự thật, agent không được đổi)

Ngày chốt: 2026-10-07. Người chốt: chủ dự án (Bình), qua hỏi–đáp trong `QUESTIONS.md`.
Chỗ nào khác `docs/v2/00-DECISIONS.md` hoặc `docs/v2/03-BO-SUNG.md` thì **file này thắng**.

---

## E1. Điều hướng
- Gõ `vitale.com.vn` → **thẳng màn Trợ lý 3D (Nàng Tấm)**.
- Bỏ `?screen=` → **URL thật có tiền tố ngôn ngữ**:
  | Màn | URL |
  |---|---|
  | Trợ lý 3D (gốc) | `/en/`, `/vi/` |
  | Khám phá (trang hành trình cũ "Home") | `/en/discover`, `/vi/discover` |
  | Búp bê / chi tiết | `/en/dolls`, `/en/dolls?doll=<slug>` |
  | Hộ chiếu số | `/en/passport` |
  | Liên hệ | `/en/contact` |
  | Đăng nhập / Hồ sơ | `/en/login`, `/en/account` |
- `/` → `/en/` (khách mới mặc định EN — giữ D12). Người đã chọn VI → tự chuyển `/vi/`.
- Link cũ `/?screen=xxx` vẫn chạy (chuyển sang URL mới).
- **`/scan#t=…` giữ nguyên tuyệt đối** (D6, D17 — 50 thiệp đã in).
- Đăng nhập xong → quay lại trang trước đó. **Đăng xuất → trang Khám phá** (`/{lang}/discover`).
- Đổi trang không được tải lại model 3D.

## E2. Tên gọi
- "AI Passport" / "Hộ chiếu AI" → **"Digital Passport" / "Hộ chiếu số"** ở mọi nơi khách nhìn thấy.
- Không dùng chữ "AI" trong giao diện khách (nhân vật là Nàng Tấm, không phải "AI assistant").
- Menu header: **Nàng Tấm · Khám phá · Búp bê · Hộ chiếu số · Liên hệ** / **Nang Tam · Discover · Dolls · Digital Passport · Contact** (⚠ chờ Q-25; mặc định dùng đúng như này).

## E3. Chat với Nàng Tấm (THAY D14)
| Người dùng | Được gì |
|---|---|
| Khách chưa đăng nhập | **3 câu demo soạn sẵn** (nút gợi ý, KHÔNG gọi AI). Ô chat bị khoá nhưng vẫn gõ được; Enter/Gửi → lưu câu hỏi → đăng nhập → **tự gửi lại câu đó** |
| Đã đăng nhập, chưa Premium / chưa quét QR | **5 lượt / 24 h** tính từ câu đầu (cửa sổ của Dương), đếm theo tài khoản ở server; 1 lượt = `CHAT_TOKENS_PER_QUESTION` token (câu/trả lời dài tốn nhiều lượt hơn). Phải xác minh email. Hết lượt → modal Premium / xin lời chào |
| Premium (gói Dương) hoặc chủ búp bê (đã quét QR) | **50 lượt / 24 h**, vẫn chịu rate limit + ngân sách hệ thống |

**Sửa 2026-10-07 (chủ dự án, khi hợp nhất freemium của Dương):** thay "5 câu/ngày giờ VN" và "chủ búp bê không giới hạn" ở bảng cũ. Chống gian lận: quota theo tài khoản (đổi IP / ẩn danh không thêm lượt), giữ chỗ nguyên tử, bắt buộc xác minh email, tối đa `CHAT_FREE_ACCOUNTS_PER_IP` (3) tài khoản thường / IP / 24 h. Mô hình chính là MiniMax; Groq chỉ dự phòng nếu có key.
- Bỏ cơ chế "2 câu/IP/30 ngày" của D14 (khách chưa đăng nhập giờ không gọi AI nên không cần đếm IP).
- Mỗi câu hỏi ≤ **500 ký tự**. Câu trả lời ngắn (system prompt yêu cầu ≤ ~120 từ). Gửi kèm tối đa **6 lượt** lịch sử gần nhất.
- Ngân sách token: mỗi tài khoản theo lượt quy ra token (ở trên), toàn hệ thống ≤ `CHAT_GLOBAL_DAILY_TOKENS`/ngày (`CHAT_USER_DAILY_TOKENS` bỏ).
- **Chống prompt injection**: system prompt cố định ở server; client chỉ gửi nội dung câu hỏi; không đưa bí mật/dữ liệu người khác vào prompt; render trả lời an toàn.
- Trả lời **hiện dần như người gõ** (SSE đã có từ trước — làm mượt phía client, câu demo cũng hiện dần).

## E4. Bản đồ "09 — Destinations" trên trang Khám phá
- **Bỏ danh sách bên trái**, bản đồ **tràn hết chiều ngang**, to.
- **Giữ animation vẽ nét** (người dùng thích) và nâng lên: vẽ viền cả nước → ranh giới tỉnh hiện dần Bắc→Nam → đảo + nhãn → ghim điểm đến.
- Dùng ranh giới 34 tỉnh có sẵn `frontend/src/data/vnMap34.json` (D11). Luôn có Hoàng Sa (Đà Nẵng), Trường Sa (Khánh Hòa), "Biển Đông".
- **Tỉnh chưa có điểm đến → không bấm được.** Tỉnh có điểm đến: hover nổi lên, bấm → zoom vào tỉnh + **popup bật lên** 3 tab: **Ảnh / Vị trí & GPS / Câu chuyện**.
- Không đè nhãn.

## E5. Điểm đến (= điểm check-in mở rộng)
- "Khu vực" trong admin = **34 tỉnh** (`regions.province_code`). **Một tỉnh có nhiều điểm đến.**
- Điểm đến có: tên EN/VI, tọa độ, loại, bán kính, tóm tắt, câu chuyện EN/VI, 2–4 ảnh (có tác giả + giấy phép), thứ tự, trạng thái công khai.
- Bán kính check-in theo loại (Manager chỉnh được 50–5000 m):
  | Loại (`place_type`) | Bán kính mặc định | Ví dụ |
  |---|---|---|
  | `spot` (đền, chùa, bảo tàng, cầu) | 150 m | Văn Miếu, Cầu Vàng |
  | `complex` (quần thể, phố cổ) | 400 m | Đại Nội Huế, Phố cổ Hội An |
  | `town` (thị trấn, khu du lịch) | 1 500 m | Sa Pa, Tràng An |
  | `vast` (vịnh, đảo, đèo — tâm đặt tại bến/điểm đón chính) | 3 000 m | Vịnh Hạ Long |
- Thuật toán check-in giữ như V18 (độ chính xác GPS > 150 m → từ chối; đệm tối đa 50 m; chống di chuyển > 300 km/h).
- Nội dung: Claude soạn nháp, **có nguồn**, không bịa; ảnh Wikimedia Commons / Unsplash / Pexels có ghi tác giả + giấy phép; không dùng ảnh AI cho địa danh thật. Chủ dự án duyệt trước khi công khai.

## E6. Hộ chiếu số & Thành tựu
- Chỉ đóng dấu khi **check-in GPS đúng tại điểm đến** (không có dấu "đã xem").
- Làm lại: dạng **cuốn sổ hộ chiếu** to, dễ bấm (bìa, trang thông tin, trang dấu theo 3 miền, dấu son đỏ có ngày, hiệu ứng đóng dấu, lật trang).
- Thành tựu = **tem thị thực** (line-art, không emoji, không cúp/huy hiệu gradient), gộp vào hộ chiếu làm trang cuối.

## E7. Liên hệ
- Facebook: `https://www.facebook.com/profile.php?id=61594140608586`
- TikTok: `https://www.tiktok.com/@vitale.stories`
- Email `vitale.vietnam@gmail.com`, điện thoại `0796028032` (giữ). Mạng khác: chưa có → không hiện.

## E8. Mã QR
- Lô 01 (50 mã Nàng Tấm, D17) phải có trên DB production **trước khi bán hộp đầu tiên**. Đưa lên bằng **công cụ "Nhập mã đã in"** trong admin (dùng lại được cho các lô in sau), không chạy SQL tay.
- Giữ 2 mã đã kích hoạt ngày 06/10.
- **Không** làm chức năng in thiệp PDF mới; xuất ZIP PNG/SVG + `manifest.csv` (đã có ở V27) là đủ để gửi bên thiết kế.
- Manager xem **email đầy đủ** của người kích hoạt (thay "dạng che" ở danh sách của D15). Mỗi lần xuất CSV có email → ghi nhật ký.
- Một nơi quản lý: trang **Mã QR**. Tab "Mã QR" trong chi tiết búp bê chỉ còn tóm tắt + nút mở trang Mã QR đã lọc.

## E9. Model 3D
- Model cũ `frontend/public/models/avatar.glb` + nhân vật seed cũ → **bỏ**.
- Model chính thức = **cô gái Quan họ** = `nangtam.glb` → upload lên R2 qua admin (D4), gắn cho búp bê Nàng Tấm. `public/models/nangtam.glb` chỉ còn dự phòng dev (D4).

## E10. Hạ tầng (đã kiểm tra từ bên ngoài 07/10)
- Frontend: Cloudflare Pages (`vitale.com.vn`, `www` → 301 về gốc). Backend: **Google Cloud Run** (`api.vitale.com.vn`, chưa qua Cloudflare). DB Neon, file R2.
- Không trả tiền: đặt `max-instances` cho Cloud Run; budget alert đã có.
- API đưa ra sau Cloudflare bằng **Pages Functions proxy `vitale.com.vn/api/v1/*`** (phương án A). Backend chỉ nhận request có header bí mật từ proxy.
- Repo trên GitHub → dùng GitHub Actions cron cho việc định kỳ (snapshot sức khoẻ).

## E11. Giao diện
- Giữ D9 (kính mờ + nổi khối mềm, nền `AppBackground`, Fraunces/Nunito/Dancing Script, hồng sen/vàng nón).
- Mọi task giao diện phải tick `STYLE-CHECKLIST.md` ("bớt AI").
- Animation mượt, chỉ animate `transform`/`opacity`, tôn trọng `prefers-reduced-motion`. Dùng GSAP đã có (`components/journey/motion.ts`), không thêm thư viện animation.

## E12. Ngôn ngữ — giữ D12
EN mặc định; ngoài trang Khám phá và tên riêng không trộn EN/VI; admin chỉ tiếng Việt. Mọi chuỗi mới có đủ ở `lib/locales/en.ts` và `vi.ts`.

## E13. Tiền tệ chi phí
Không thêm dịch vụ trả phí. Không thêm API cần thẻ (Google Maps JS, Mapbox, Sentry trả phí…). Link "Chỉ đường" dùng URL Google Maps công khai (không cần key).

## E14. Không làm trong đợt này
Giỏ hàng/thanh toán, app di động, in thiệp PDF mới, Figma, đổi định dạng token QR / thuật toán ký / `DOLL_TOKEN_HMAC_SECRET`.
