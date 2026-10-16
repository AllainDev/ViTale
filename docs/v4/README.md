# ViTale v4 — Kế hoạch đợt 4 (2026-10): bảo mật, chi phí, 2 lỗi chat, thanh toán Premium

> Lập: 2026-10-14 → 15 · Người lập: Claude · Người thực thi: Claude Code CLI / MiniMax trên Windows (hoặc bất kỳ agent nào)
> Thư mục: `docs/v4/`. Chạy sau `docs/v3/` (V3-00 → V3-23 đã ✅). Site đang **chạy thật** ở `vitale.com.vn`.

---

## 1. Đọc theo thứ tự (agent BẮT BUỘC)
1. `AGENTS.md`, `docs/QUY-TRINH.md`, `docs/LESSONS.md` (toàn bộ).
2. `docs/v4/00-DECISIONS.md` — quyết định đợt 4 (**thắng** `docs/v3/00-DECISIONS.md`). Mục G là đề xuất chờ duyệt — làm theo cột "mặc định".
3. `docs/v4/01-CONTRACTS.md` — mã lỗi, API, migration, biến môi trường, header. Dùng **đúng nguyên văn**.
4. Task thanh toán (V4-14 → V4-22): đọc thêm `docs/v4/10-THANH-TOAN-PREMIUM.md` (đặc tả gốc).
5. File `TASK-V4-xx-*.md` đang làm — chỉ làm đúng task đó.

Tài liệu nền (đọc khi cần lý do): `00-KIEM-KE-VA-KE-HOACH.md` (kiểm kê báo cáo 13/10, phân tích chi phí, hướng dẫn mục G), `11-HUONG-DAN-NGUOI-DUNG-TEN.md` (cho người đứng tên PayPal/SePay — không phải việc của agent).

## 2. Cách chạy
Trong Claude Code: `/task V4-07` (hoặc `/task-auto V4-11`). Lệnh làm theo `docs/QUY-TRINH.md`. **Lời dặn của chủ dự án luôn thắng plan.**

Nếu `/task` chưa cập nhật, dán prompt:
```
Bạn là kỹ sư full-stack cẩn thận làm trên repo ViTale (Next.js 16 static export trên Cloudflare Worker + .NET 10 trên Cloud Run, Windows, Git Bash).
Site đang chạy thật ở vitale.com.vn — không được làm hỏng: link QR đã in (https://vitale.com.vn/scan#t=...),
DOLL_TOKEN_HMAC_SECRET, đăng nhập nhân viên 2FA.
1. Đọc AGENTS.md, docs/QUY-TRINH.md, docs/LESSONS.md, docs/v4/README.md, docs/v4/00-DECISIONS.md, docs/v4/01-CONTRACTS.md
   (task V4-14…V4-22: đọc thêm docs/v4/10-THANH-TOAN-PREMIUM.md).
2. Đọc docs/v4/TASK-V4-XX-....md và CHỈ làm đúng task đó. Chỉ sửa/tạo/xoá file ở mục "3. Phạm vi file".
   Thấy lỗi khác → ghi docs/v4/FINDINGS.md (mẫu ở đầu file), KHÔNG tự sửa.
3. Đọc file thật trước khi sửa. Code thật khác mục "2. Hiện trạng" → DỪNG, ghi FINDINGS, hỏi tôi.
4. Task có "Bước 0" / "DỪNG chờ duyệt" → làm tới đó, gửi báo cáo rồi DỪNG.
5. Không thêm package ngoài danh sách trong task. Không nâng version. Không đọc .env*. Không chạy lệnh ghi vào DB production.
6. Làm xong: chạy đủ mục "Kiểm chứng" + powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify.ps1.
   FAIL thì sửa tới khi PASS (chỉ trong phạm vi file). Không skip test, không nới assertion.
7. Commit trên main, author "AllainDev <blablovcl@gmail.com>", message đúng mục "Commit". KHÔNG push.
8. Ghi docs/v4/PROGRESS.md. Báo cáo: file đã sửa, kết quả kiểm chứng, việc chủ dự án phải làm tay, rồi DỪNG.
Lời dặn của tôi luôn thắng các quy định trong plan.
Task hôm nay: TASK-V4-XX
```

## 3. Luật riêng đợt 4
- Mỗi task 1 commit; task ghi rõ nhiều commit (V4-07, V4-09, V4-24) thì làm đúng số commit đó, ghi đủ hash vào PROGRESS.
- Dashboard Cloudflare / Google Cloud / Neon / PayPal / SePay / GitHub: agent **chỉ viết hướng dẫn**, chủ dự án tự bấm.
- Có migration ⇒ chủ dự án tạo **nhánh Neon sao lưu** trước khi chạy trên production.
- Push `main` = frontend tự lên production. Task ghi thứ tự deploy FE/BE thì phải theo (vd V4-07: FE trước BE).
- Secret (PayPal, SePay, proxy, health) **không bao giờ** dán vào chat, commit, log.

## 4. Thứ tự & effort
Ký hiệu: **L** ≤ 2 giờ · **M** ≤ 1 ngày · **H** > 1 ngày. Chạy theo **đúng số thứ tự** (phụ thuộc đã xếp sẵn).

| Task | Nội dung | Phụ thuộc | Effort |
|---|---|---|---|
| **Đợt 0 — Việc tay của chủ dự án** (`00-KIEM-KE-VA-KE-HOACH.md` mục C) | gỡ mã QR khỏi Project, đo hiện trạng, `max-instances=1`, nạp chấm vàng (SQL 0.5), đặt `HEALTH_SNAPSHOT_SECRET` (mục G) | — | ~1 giờ |
| **Giai đoạn 0–1 — Lỗi Cao + lỗi khách gặp trực tiếp** ||||
| V4-00 | Workflow sức khoẻ gọi thẳng API, 12 giờ/lần (đã sửa sẵn trong working tree) | Đợt 0 mục G | L |
| V4-01 | Đặt lại mật khẩu thu hồi mọi phiên (S4) | — | L |
| V4-02 | Sửa luồng OAuth: chiếm tài khoản trước, Facebook không email, máy dùng chung (S1, L3, N2, N3) | V4-01 | M |
| V4-03 | Thông báo lỗi đăng nhập/đăng ký EN/VI + gửi lại email xác minh (N4, N5) | V4-02 | M |
| V4-04 | Mỗi câu hỏi trừ đúng 1 lượt (C1) | — | M |
| V4-05 | Thẻ "Hỏi Nàng Tấm" sau đăng nhập, lưu 24 giờ (C2) | V4-03, V4-04 | M |
| V4-06 | Chỉ tạo traveler ẩn danh khi cần + dọn rác (S3) | V4-02 | M |
| V4-07 | TTS bắt đăng nhập + trần ký tự + MP3 làm sẵn (S2, P4) | V4-05, SQL 0.5 | M |
| **Giai đoạn 2 — Cấu hình & chi phí nền** ||||
| V4-08 | Cookie `Lax` + `Secure`, HSTS (S5, S6) | V4-02, V4-06 | L |
| V4-09 | Proxy `/api/*` bằng Worker `vitale` (S7) | V4-08, V4-00 | M |
| V4-10 | Trang Sức khoẻ theo lịch 12 giờ, bỏ dọn mỗi lần khởi động (P5) | V4-00, V4-06 | L |
| V4-11 | Nén phản hồi API (P1) | — | L |
| V4-12 | Giảm tải tĩnh: model, nền, cache 30 ngày (P2) — có bước duyệt bằng mắt | V4-07 | M |
| V4-13 | Chống lạm dụng email (S9) | V4-10 | M |
| **Giai đoạn 3 — Thanh toán Premium** (`10-THANH-TOAN-PREMIUM.md`; P0 tạo tài khoản làm song song từ bây giờ) ||||
| V4-14 | P1 dữ liệu + lõi cấp Premium | V4-13 | M |
| V4-15 | P2 PayPal | V4-14 | H |
| V4-16 | P3 Chuyển khoản QR qua SePay | V4-15 | M |
| V4-17 | P4 Thư + "Búp bê của tôi" bản online | V4-16 | M |
| V4-18 | P5 Màn `premium` | V4-17 | H |
| V4-19 | P6 Hiệu ứng mở khoá mới — có bước duyệt video | V4-18 | M |
| V4-20 | P7 Trang Manager "Thanh toán" | V4-17 | M |
| V4-21 | P8 Điều khoản & hoàn tiền | V4-18 | L |
| V4-22 | P9 Bật thật | V4-14…21 + sandbox | L |
| **Giai đoạn 4 — Dọn dẹp & riêng tư** ||||
| V4-23 | Traveler 1 lần/request, email chuẩn hoá (P3) | V4-06 | M |
| V4-24 | JWT khỏi body, email khỏi log, SSL, thư viện thừa, file rác (L1, L7, L9, L10, L11) — có Bước 0 | V4-23 | M |
| V4-25 | `Permissions-Policy`, bỏ `X-XSS-Protection` (L5) | V4-08, V4-12 | L |
| V4-26 | Băm token xác minh/đặt lại (L6) | V4-01, V4-02, V4-13 | M |
| V4-27 | Riêng tư: xoá tài khoản xoá chat/check-in/tem; chat + GPS 12 tháng — có Bước 0 | V4-10, V4-21 | M |
| **Giai đoạn 5** ||||
| V4-28 | Kiểm tra tổng | tất cả | M |

Giai đoạn 4 không phụ thuộc thanh toán (trừ V4-27 cần V4-21 vì cùng sửa `/privacy`) ⇒ có thể làm V4-23 → V4-26 trước V4-14 nếu chủ dự án muốn.

## 5. Task có điểm DỪNG chờ chủ dự án
| Task | Dừng ở đâu |
|---|---|
| V4-06 | Bước 0: danh sách bảng tham chiếu `travelers` |
| V4-07 | Bước 9: chủ dự án chạy script sinh MP3 (cần mật khẩu `dev@vitale.vn` production) |
| V4-09 | Commit 2: sau khi chủ dự án bật `REQUIRE_PROXY_SECRET` |
| V4-12 | Bước 0: ảnh so sánh model/nền + URL model production |
| V4-15, V4-16 | Kiểm tay sandbox / Test mode SePay (cần P0) |
| V4-19 | Bước 1: video xem thử hiệu ứng |
| V4-22 | Bật thật — chủ dự án làm |
| V4-24 | Bước 0: danh sách xoá |
| V4-27 | Bước 0: bảng Xoá / Ẩn / Giữ |

## 6. Việc chủ dự án phải tự làm (tổng hợp)
| Khi | Việc |
|---|---|
| Ngay | Đợt 0 (mục C của `00-KIEM-KE…`), commit + push V4-00 sau khi đặt secret mục G |
| Ngay (song song) | Giao `11-HUONG-DAN-NGUOI-DUNG-TEN.md` cho người đứng tên: PayPal Business + sandbox, SePay + MB |
| Mỗi task | Deploy theo mục 7 của task; task có migration ⇒ nhánh Neon sao lưu trước |
| V4-09 | 8 bước chuyển proxy (Cloudflare, Google/Facebook OAuth, Cloud Run) |
| V4-15 → V4-22 | Đặt biến PayPal/SePay; thử sandbox; mua thật 1 lần mỗi cổng; hoàn lại |
| Trả lời | Mục G của `00-DECISIONS.md` (G1–G7) |

## 7. Các file trong thư mục
| File | Vai trò |
|---|---|
| `00-KIEM-KE-VA-KE-HOACH.md` | Kiểm kê báo cáo 13/10 + kế hoạch tổng + phân tích (F.1–F.4) + hướng dẫn secret (G) |
| `00-DECISIONS.md` | Quyết định đợt 4 (F1–F16, D13–D15, đề xuất G1–G7) |
| `01-CONTRACTS.md` | Mã lỗi, API, migration, biến môi trường, header, file tĩnh mới |
| `10-THANH-TOAN-PREMIUM.md` | Đặc tả gốc thanh toán (D1–D12, dữ liệu, luồng PayPal/SePay, chính sách) |
| `11-HUONG-DAN-NGUOI-DUNG-TEN.md` | Hướng dẫn cho người đứng tên tài khoản PayPal / SePay / MB |
| `sql/0.5-nap-cham-vang.sql` | Nạp dữ liệu chấm vàng lên Neon (Đợt 0) |
| `TASK-V4-00 … 28` | Hướng dẫn từng task |
| `PROGRESS.md` / `FINDINGS.md` | Agent ghi trong lúc làm |
