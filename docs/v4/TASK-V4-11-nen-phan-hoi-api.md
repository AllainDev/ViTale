# TASK-V4-11 — Nén phản hồi API (gzip/brotli), không nén SSE và MP3

| Mục | Giá trị |
|---|---|
| Giai đoạn | 2 |
| Phụ thuộc | — |
| Effort | L |
| Xử lý | P1 (phần nén) |
| Skill | `backend-patterns`, `csharp-testing` |

## 1. Mục tiêu (kiểm được)
1. `GET /api/v1/collections` với `Accept-Encoding: br, gzip` ⇒ có `Content-Encoding: br` (hoặc `gzip`), `Vary: Accept-Encoding`; body giải nén = JSON như cũ.
2. SSE (`/chat/stream`, `/chat/accessory/*`, `Content-Type: text/event-stream`) **không** nén ⇒ chữ vẫn về từng sự kiện.
3. `/chat/tts` (`audio/mpeg`), ảnh, file ZIP **không** nén lại.
4. Lý do: giảm dung lượng ra khỏi Cloud Run (`asia-southeast1` tính phí băng thông ra ngoài) và tải trang nhanh hơn trên 4G.

## 2. Hiện trạng (đã xác minh)
- `backend/WebApi/Program.cs`: không có `AddResponseCompression`/`UseResponseCompression`. Thứ tự middleware ~dòng 600–736: `UseForwardedHeaders` ⇒ XFF Cloud Run ⇒ proxy secret ⇒ `FORCE_HTTPS_SCHEME` ⇒ (1) TraceId ⇒ (1b) Serilog ⇒ (2) ExceptionHandling ⇒ (3) CORS ⇒ (4) Security headers ⇒ … ⇒ `MapControllers`.
- Danh sách MIME mặc định của `ResponseCompressionDefaults.MimeTypes` (.NET 10): `text/plain`, `text/css`, `application/javascript`, `text/html`, `application/xml`, `text/xml`, `application/json`, `text/json`, `application/wasm` — **không** có `text/event-stream`, `audio/*`, `image/*`, `application/zip`.

## 3. Phạm vi file
`backend/WebApi/Program.cs`, TẠO `backend/WebApi.IntegrationTests/CompressionTests.cs`, `docs/v4/PROGRESS.md`.

## 4. Các bước
1. Đăng ký dịch vụ (gần các `builder.Services` khác):
   ```csharp
   builder.Services.AddResponseCompression(o =>
   {
       o.EnableForHttps = true;   // Cloud Run kết thúc TLS phía trước; khách vẫn là HTTPS
       o.Providers.Add<BrotliCompressionProvider>();
       o.Providers.Add<GzipCompressionProvider>();
       // Giữ danh sách MIME mặc định (không có text/event-stream) — KHÔNG thêm event-stream.
   });
   builder.Services.Configure<BrotliCompressionProviderOptions>(o => o.Level = System.IO.Compression.CompressionLevel.Fastest);
   builder.Services.Configure<GzipCompressionProviderOptions>(o => o.Level = System.IO.Compression.CompressionLevel.Fastest);
   ```
   `EnableForHttps` an toàn ở đây vì không có phản hồi nào trộn bí mật với dữ liệu khách nhập trong cùng body nén (BREACH) — token nằm trong cookie, không trong body. (Ghi đúng câu này thành chú thích.)
2. Pipeline: `app.UseResponseCompression();` đặt **ngay trước** bước (1) TraceId (sau khối `FORCE_HTTPS_SCHEME`) ⇒ bọc mọi phản hồi kể cả lỗi.
3. Không đổi controller nào.

## 5. Test (`CompressionTests.cs`, `[Collection("api")]`, client tạo bằng `_factory.CreateClient()` — HttpClient của TestServer **không** tự giải nén ⇒ đọc được header thật)
1. `GET /api/v1/collections` + header `Accept-Encoding: br` ⇒ `Content-Encoding: br`; giải nén bằng `BrotliStream` ⇒ parse JSON được.
2. `GET /api/v1/collections` + `Accept-Encoding: gzip` ⇒ `gzip`.
3. Không gửi `Accept-Encoding` ⇒ không có `Content-Encoding`.
4. `GET /api/v1/chat/accessory/nonBaTam?language=vi` (seed 1 dòng `hanoi_knowledge` đúng topic như test hiện có — tìm `AccessoryQuick` trong test) + `Accept-Encoding: br` ⇒ **không** có `Content-Encoding`, `Content-Type` bắt đầu `text/event-stream`.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `dotnet test backend/backend.slnx --filter "FullyQualifiedName~Compression"` | PASS |
| `scripts/verify.ps1` | PASS |
| Sau deploy: `curl -s -o /dev/null -w "%{size_download}\n" -H "Accept-Encoding: br" https://api.vitale.com.vn/api/v1/collections` so với không có header | Nhỏ hơn rõ rệt |
| Tay: chat 1 câu | Chữ vẫn hiện dần |

## 7. Việc chủ dự án làm tay
Deploy BE; thử chat 1 câu.

## 8. Commit
`perf(api): V4-11 nén phản hồi JSON bằng brotli/gzip, không nén SSE`
