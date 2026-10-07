# V3-03 — Hướng dẫn Cloud Run cho chủ dự án (chặn chi phí + kiểm IP khách)

Agent không có quyền GCP — bạn chạy các lệnh dưới đây (Cloud Shell hoặc máy có `gcloud`). Tên service/region theo V31: `vitale-api`, `asia-southeast1` — đổi nếu khác.

## 1. Đặt trần để không bị tính tiền khi bị spam
```bash
gcloud run services update vitale-api --region asia-southeast1 \
  --max-instances=2 --concurrency=80 --min-instances=0 --timeout=120
```
- `max-instances=2`: tối đa 2 máy chạy cùng lúc ⇒ bị spam cũng không phình chi phí. (V31 khuyên `1` vì bộ đếm rate limit nằm trong bộ nhớ — **giữ `1` nếu muốn rate limit chính xác tuyệt đối**; `2` thì mỗi máy đếm riêng, giới hạn thực tế gấp đôi.)
- `min-instances=0`: không có khách ⇒ không chạy máy nào ⇒ 0 đồng.
- `timeout=120`: request dài nhất 2 phút (đủ cho chat SSE).

Kiểm:
- Console → Cloud Run → `vitale-api` → tab **Metrics** → biểu đồ *Container instance count* phải ≤ 2.
- Console → Billing → **Budgets & alerts**: có budget ≤ 5 USD, cảnh báo 50% / 90% / 100%.
- Region: mở https://cloud.google.com/run/pricing , xem `asia-southeast1` thuộc bậc giá nào và hạn mức miễn phí hằng tháng (request / vCPU-giây / GiB-giây) — agent chưa xác minh được, bạn tự đối chiếu với tab Metrics.

## 2. IP khách — cách code mới hoạt động
- Cloud Run tự đặt biến `K_SERVICE` ⇒ backend tự bật chế độ lấy IP khách từ `X-Forwarded-For`, phần tử **thứ `CLOUD_RUN_XFF_HOPS` tính từ cuối** (mặc định `1` = phần tử cuối, do Google Front End nối vào; các phần tử phía trước do client tự gửi được nên không tin).
- Tắt: đặt `CLOUD_RUN_TRUST_LAST_XFF=false`. Nếu sau này đặt `TRUSTED_PROXIES` thì nhánh này tự tắt.
- Tài liệu Google về header (Cloud Functions/Cloud Run dùng chung hạ tầng GFE): https://cloud.google.com/functions/docs/reference/headers ; với Load Balancer ngoài thì GFE nối `<client-ip>,<lb-ip>` (IP khách là **áp chót** ⇒ khi đó đặt `CLOUD_RUN_XFF_HOPS=2`): https://cloud.google.com/load-balancing/docs/https#x-forwarded-for_header

## 3. Kiểm thật vị trí IP khách (làm 1 lần sau khi deploy V3-03)
1. Trên máy bạn, gửi request giả mạo header tới endpoint có rate limit theo IP:
   ```bash
   for i in $(seq 1 21); do
     curl -s -o /dev/null -w "%{http_code}\n" -X POST https://api.vitale.com.vn/api/v1/client-logs \
       -H "Content-Type: application/json" -H "X-Forwarded-For: 9.9.9.$i" \
       -d '{"level":"warning","message":"kiem-ip-v3-03","url":"https://vitale.com.vn/"}'
   done
   ```
   Lần 21 phải ra `429` (vì IP thật của bạn — phần tử cuối — giống nhau dù phần đầu đổi). Ra toàn `2xx` ⇒ backend đang lấy phần tử do client gửi ⇒ báo lại agent.
2. Cloud Logging → Logs Explorer, lọc:
   ```
   resource.type="cloud_run_revision" AND textPayload:"Rate limit exceeded"
   ```
   Dòng log ghi `from <IP>` — IP đó phải là IP mạng nhà bạn (so với https://ifconfig.me), **không** phải `9.9.9.x` và không phải IP `169.254.x.x` của Google.
3. Thêm: Cloud Logging lọc `textPayload:"Cloud Run: client IP"` ⇒ có dòng xác nhận chế độ đã bật khi khởi động.

## 4. Xác nhận sau deploy
- `curl -s https://api.vitale.com.vn/health` ⇒ `{"status":"healthy"}` (không còn `database`, `version`).
- Mở `https://vitale.com.vn/?dev=1` ⇒ **không** tự đăng nhập.
