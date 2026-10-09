# Báo cáo kiểm thử tải — V3-22 (2026-10-09)

Môi trường: máy dev (Docker Desktop, Windows). Backend = image production (`--target runtime`) chạy
`--cpus=1 --memory=512m` (giống 1 instance Cloud Run 1 vCPU / 512 MiB), `ASPNETCORE_ENVIRONMENT=LoadTest`,
`AI_PROVIDER=mock` (trả lời giả, stream ~1 s, không gọi MiniMax). DB = PostGIS 16 local (không phải Neon ⇒ độ trễ DB thật
sẽ cao hơn vài ms đến vài chục ms mỗi truy vấn). Dữ liệu: 4 bộ sưu tập seed, 6 tỉnh × 5 điểm giả, 20 tài khoản đã xác minh.
Cách chạy: [`loadtest/README.md`](../../loadtest/README.md). **Không bắn tải vào production.**

## 1. Kết quả trước / sau gia cố

| Kịch bản | Lần 1 (trước) | Lần 2 (sau) |
|---|---|---|
| **load** 30 VU đọc + 10 VU chat, 5 phút | 61,5 RPS · p95 đọc **7,8 ms** · p95 chat 991 ms · lỗi 0 % · CPU đỉnh 20 % · RAM đỉnh 328 MiB | 62,2 RPS · p95 đọc **7,1 ms** · p95 chat 993 ms · lỗi 0 %¹ · RAM đỉnh 360 MiB |
| **spike** 0 → 100 VU trong 10 s, giữ 1 phút | 358 RPS · p95 đọc **77 ms** · max 609 ms · lỗi 0,30 %² · CPU **99 %** · RAM 341 MiB | 356 RPS · p95 đọc **71 ms** · lỗi **0 %** · CPU 96 % · RAM 333 MiB |
| **abuse** — dò mật khẩu 5/s | 5 lần 401 rồi 429 ✅ — nhưng log ghi `ERR … responded 500` + stack trace ❌ | 401 → 429, log `INF … 401/429` ✅ |
| abuse — spam đăng ký 2/s | **61/61 tài khoản được tạo** từ 1 IP ❌ (không có rate limit) | 10 tạo, sau đó 429 ✅ |
| abuse — body 5 MB | server đọc + parse hết 5 MB rồi trả 400 ❌ (Kestrel cho tới 30 MB) | **413** ngay ✅ (lần đầu sửa: 500 + ghi `app_error_logs` ⇒ đã sửa) |
| abuse — spam form `/requests` | 5 tạo, sau đó 429 ✅ | như cũ ✅ |
| abuse — spam chat ẩn danh | 401 ✅ (log ERR 500 ❌) | 401, log INF ✅ |
| abuse — 5 khách thường cùng lúc | 100 % OK, p95 12 ms ✅ | 100 % OK, p95 37–71 ms ✅ |
| **slow client** 200 kết nối nhỏ giọt header 45 s | `/health` vẫn 4–211 ms ✅ | — (không đổi gì) |
| **soak** 10 VU × 30 phút | — | 87 015 request · 48 RPS · p95 **11 ms** · lỗi 0 % · RAM 361 → **194 MiB** sau 10 phút rồi đứng yên 194–195 MiB tới phút 33 (không rò rỉ) · kết nối Postgres cuối bài: 6 |

¹ 503 "Nàng Tấm đang nghỉ" (hết ngân sách AI chung trong ngày — kill switch V3-08) xuất hiện vì đã chạy nhiều lượt chat
trong cùng ngày; đó là từ chối gọn đúng thiết kế ⇒ script tính là hợp lệ.
² 123 lần `/health` 429: lỗi của script (gọi `/health` không giả IP ⇒ 100 VU chung 1 IP, chạm mức mặc định 5000/phút/IP). Đã sửa script.

**Số chính cho 1 instance (1 vCPU / 512 MiB):**

| Chỉ số | Giá trị |
|---|---|
| RPS ổn định tối đa (API đọc: danh mục, tỉnh, quota, beacon) | **≈ 350 RPS** với p95 < 80 ms, 0 lỗi |
| Điểm nghẽn đầu tiên | **CPU** (96–99 % khi spike); RAM còn dư (đỉnh ~360 MiB / 512) |
| Chat (provider giả) | không đè lên đọc: 10 người chat liên tục, p95 đọc vẫn 7 ms; thời gian chat do AI quyết định |
| RAM | đỉnh 360 MiB khi tải nặng; GC trả về ~195 MiB khi tải nhẹ và giữ ổn định 30 phút |

Quy ra khách thật: một khách mở app gọi ~5 API trong vài giây đầu rồi thưa dần ⇒ 1 instance chịu thoải mái
**một đoàn 100 người quét QR cùng lúc**; 2 instance ≈ 700 RPS. Giới hạn thật trên production sẽ đến trước từ
**MiniMax** (hạn mức/chi phí chat) và **Neon free** (compute giờ, kết nối) hơn là từ Cloud Run.

## 2. Đã sửa (kèm lý do + số đo)

| Thay đổi | Lý do (số đo lần 1) | Sau |
|---|---|---|
| `Program.cs`: Kestrel `MaxRequestBodySize = 100 KB`; `[RequestSizeLimit]` riêng cho import điểm đến (10 MB), QR import/commit, export, bulk-revoke, bulk-print (2 MB); upload ảnh (5 MB) và import QR CSV (3 MB) đã có sẵn | body 5 MB vẫn bị đọc + parse (mặc định 30 MB) ⇒ 1 IP gửi vài chục body lớn là tốn RAM/CPU | 413 tức thì |
| `ExceptionHandlingMiddleware`: bắt `BadHttpRequestException` ⇒ trả đúng mã (413 `PAYLOAD_TOO_LARGE` / 400), không ghi `app_error_logs` | khi đã giới hạn body, Kestrel ném exception ⇒ rơi vào catch chung ⇒ 500 + ghi DB lỗi (kẻ xấu spam được bảng lỗi) | 413, không ghi DB |
| Rate limit theo IP: `/auth/register` 10/10 phút, `/auth/forgot-password` 5/10 phút, `/auth/resend-verification` 5/10 phút | 61 tài khoản / 30 s từ 1 IP; 2 endpoint còn lại gửi email không giới hạn ⇒ đốt hạn mức email miễn phí | 429 sau ngưỡng |
| Thứ tự middleware: Serilog request log bọc ngoài exception handler | mọi 401/429 từ `AppException` bị log `ERR responded 500` + stack ⇒ log production nhiễu, che lỗi thật, tốn dung lượng log | log đúng mã, mức INF |
| `MockChatProvider` + `AI_PROVIDER=mock` (chỉ nhận khi môi trường Development/LoadTest) | chạy tải chat không tốn tiền MiniMax | — |

Không đổi: timeout header/body Kestrel (mặc định 30 s header + tốc độ body tối thiểu 240 B/s) — slow client không làm
chậm `/health`; trên production Cloudflare + Google Front End đã chặn kết nối chậm trước khi tới container.
Lưu ý: đếm "kết nối còn sống" của `slow_client.py` không tin được trên Docker Desktop (proxy cổng giữ phía client).

## 3. Đề xuất cấu hình Cloud Run

```bash
gcloud run services update <service> --region <region> \
  --cpu=1 --memory=512Mi --concurrency=80 \
  --min-instances=0 --max-instances=2 --timeout=120
```

- **CPU 1 / RAM 512 MiB**: đủ — RAM đỉnh 360 MiB, nghẽn ở CPU. Không cần 1 GiB.
- **concurrency 80**: giữ. Ở 100 VU (~350 RPS, mỗi request ~3–70 ms) số request đồng thời thực tế < 30.
- **max-instances 2**: giữ (V3-03). 2 × 350 RPS dư xa nhu cầu; rate limit đếm trong RAM nên 2 instance ⇒ giới hạn thực tế
  gấp đôi (chấp nhận được). Muốn rate limit chính xác tuyệt đối thì đặt 1 — 1 instance vẫn chịu được spike 100 người.
- **min-instances 0**: giữ (0 đồng khi không có khách). Cold start ~5–10 s ở lượt đầu là cái giá chấp nhận.
- Chat stream: `--timeout=120` đủ cho câu trả lời dài nhất (MiniMax thường < 30 s).

## 4. Chưa làm

- **Production smoke chưa chạy** — cần chủ dự án đồng ý. Khi đồng ý: chỉ `smoke.js` (2 VU × 30 s), trỏ vào domain API
  qua proxy, ngoài giờ có khách. Không chạy `load`/`spike`/`abuse` lên production.
- Chưa đo trên Neon thật (branch test) — DB local nhanh hơn; nếu cần con số sát hơn: tạo Neon branch, trỏ
  `DB_CONNECTION_STRING` của container `vitale_lt_api` vào branch, chạy lại `load.js`.
