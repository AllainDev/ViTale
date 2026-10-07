# TASK-V3-03 — Chặn chi phí + gia cố backend trên Cloud Run

| Mục | Giá trị |
|---|---|
| Giai đoạn | 0 |
| Phụ thuộc | V3-00 |
| Effort | M |
| Xử lý | E10, FINDINGS V3-001, V3-005, V3-006, V3-007 |
| Skill | `security-review`, `error-handling`, `deployment-patterns` |

## 1. Mục tiêu (kiểm được)
1. Rate limit / khoá claim sai mã nhận đúng **IP của từng khách** trên Cloud Run (không dùng chung 1 IP).
2. Luồng chat SSE không bao giờ gửi thông báo kỹ thuật cho khách.
3. `/health` công khai chỉ còn `{ status }`.
4. Đăng nhập tự động `?dev=1` không còn trong bản build production.
5. Có hướng dẫn lệnh `gcloud` để chủ dự án đặt trần Cloud Run (không tốn tiền khi bị spam).

## 2. Hiện trạng
- `WebApi/Program.cs` ~172–220: `TRUSTED_PROXIES` rỗng ⇒ `ForwardedHeaders.None` ⇒ dùng IP TCP. Trên Cloud Run, IP TCP là hạ tầng Google.
- Cloud Run luôn đứng sau Google Front End (GFE). GFE thêm IP khách vào `X-Forwarded-For`; các phần tử phía trước do client tự gửi được nên KHÔNG tin. **Vị trí chính xác của IP khách phải xác minh trên Cloud Run thật** (bước 0).
- `ChatController.cs` ~366, ~376: `WriteSseEvent("error", new { message = streamError })`, `ex.Message`.
- `HealthController.cs`: trả `database`, `version`, `timestamp`.
- `frontend/src/components/CanvasWrapper.tsx`: khối "Dev bypass" chạy khi có `?dev=1` ở mọi môi trường.

## 3. Phạm vi file
`backend/WebApi/Program.cs`, `backend/WebApi/Controllers/ChatController.cs`, `backend/WebApi/Controllers/HealthController.cs`, `backend/WebApi/Controllers/Admin/SystemController.cs` (nhận phần chi tiết health nếu cần), `.env.example`, test trong `WebApi.IntegrationTests`, `frontend/src/components/CanvasWrapper.tsx`.

## 4. Các bước
0. **Bước 0 — xác minh (DỪNG chờ duyệt)**: đọc tài liệu Google Cloud Run về `X-Forwarded-For` (ghi link vào báo cáo) và viết cho chủ dự án 1 lệnh `curl` gửi `X-Forwarded-For: 9.9.9.9` tới `https://api.vitale.com.vn/...` + cách tìm dòng log tương ứng trong Cloud Logging (log đã ghi IP ở middleware lỗi/rate limit) ⇒ xác định IP thật nằm ở vị trí nào. Ghi kết luận vào báo cáo.
1. **IP khách**: thêm cờ `CLOUD_RUN_TRUST_LAST_XFF` (mặc định: bật khi có biến `K_SERVICE` — Cloud Run tự đặt). Khi bật: middleware nhỏ đặt `HttpContext.Connection.RemoteIpAddress` = phần tử của `X-Forwarded-For` **ở vị trí đã xác minh ở bước 0** (dự kiến: phần tử cuối) (parse IP hợp lệ; sai ⇒ giữ nguyên). Đặt TRƯỚC `UseRateLimiter`. Giữ nguyên nhánh `TRUSTED_PROXIES` cho docker/nginx. (V3-04 sẽ thay bằng `X-Real-IP` có chữ ký proxy.)
2. **SSE lỗi**: thay `message = streamError` / `ex.Message` bằng `{ errorCode: "CHAT_PROVIDER_ERROR", traceId }`; chi tiết chỉ vào log + `app_error_logs`. Frontend `ChatContext` đã hiện câu chung — kiểm lại không in `message` thô.
3. **/health**: công khai trả `{ status: "healthy" | "unhealthy" }` (200/503). Phần DB/version chuyển sang `GET /api/v1/admin/system/health` (đã có — chỉ thêm field nếu thiếu).
4. **?dev=1**: bọc khối dev bypass bằng `if (process.env.NODE_ENV !== 'development') return;` — Next sẽ loại bỏ code này khỏi bản build production.
5. **Hướng dẫn cho chủ dự án** (ghi vào báo cáo + `docs/v3/V3-03-HUONG-DAN-CLOUD-RUN.md`):
   ```bash
   gcloud run services update <service> --region <region> \
     --max-instances=2 --concurrency=80 --min-instances=0 --timeout=120
   ```
   Kèm: cách xem số instance trong Console; kiểm budget alert ≤ 5 USD; kiểm region thuộc nhóm free tier.

## 5. Test
- Integration: request có `X-Forwarded-For: 1.1.1.1, 2.2.2.2` + `K_SERVICE` giả lập ⇒ rate limit đếm theo `2.2.2.2`; không `K_SERVICE`, không `TRUSTED_PROXIES` ⇒ bỏ qua header (như cũ).
- Integration: provider giả ném exception giữa stream ⇒ sự kiện `error` không chứa chuỗi exception.
- `GET /health` ⇒ JSON chỉ có khoá `status`.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| build + test | PASS |
| `npm run build` rồi `grep -rl "DevPass123" frontend/out` | không có kết quả |
| `curl -s localhost:5000/health` | `{"status":"healthy"}` |

## 7. Commit
`fix(security): V3-03 IP khách trên Cloud Run, ẩn lỗi SSE, thu gọn /health, tắt dev bypass ở production`
