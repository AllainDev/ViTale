# Kiểm thử tải (V3-22)

Kết quả và đề xuất cấu hình: [`docs/v3/LOADTEST-REPORT.md`](../docs/v3/LOADTEST-REPORT.md).

> **Chỉ bắn tải vào môi trường LOCAL.** Không bao giờ trỏ vào `*.run.app` (script tự chặn). Production chỉ chạy
> `smoke.js` (2 VU × 30 s) **sau khi chủ dự án đồng ý**.

| File | Kịch bản |
|---|---|
| `smoke.js` | 2 VU × 30 s — kiểm nhanh sau deploy |
| `load.js` | 0 → 30 VU trong 5 phút; `-e CHAT=1` thêm 10 VU chat (provider giả) |
| `spike.js` | 0 → 100 VU trong 10 s, giữ 1 phút, rồi đo hồi phục |
| `soak.js` | 10 VU × 30 phút (`-e DURATION=5m` để chạy ngắn) — tìm rò rỉ RAM / kết nối DB |
| `abuse.js` | 1 IP: dò mật khẩu, spam form, spam chat, spam đăng ký, body 5 MB — kèm 5 khách thường phải không bị ảnh hưởng |
| `slow_client.py` | 200 kết nối nhỏ giọt header (kiểu slowloris) |
| `prepare-users.sh` | tạo 20 tài khoản `vitale.lt.N@gmail.com` + đánh dấu đã xác minh email (cho `CHAT=1`) |
| `seed-destinations.sql` | 6 tỉnh × 5 điểm giả để trang tỉnh có dữ liệu |

## Dựng môi trường (giống Cloud Run: 1 vCPU, 512 MB)

```bash
docker network create --subnet 172.19.0.0/16 vitale_lt
docker run -d --name vitale_lt_db --network vitale_lt -e POSTGRES_PASSWORD=loadtest -e POSTGRES_DB=vitale_lt postgis/postgis:16-3.4-alpine
docker build -t vitale-api:loadtest --target runtime backend

# lt.env: giá trị GIẢ chỉ dùng cho máy local (không dùng secret thật)
#   ASPNETCORE_ENVIRONMENT=LoadTest        # không bật log SQL như Development
#   AI_PROVIDER=mock                       # provider chat giả, chỉ nhận khi môi trường Development/LoadTest
#   RUN_MIGRATIONS_ON_STARTUP=true
#   DB_CONNECTION_STRING=Host=vitale_lt_db;Port=5432;Database=vitale_lt;Username=postgres;Password=loadtest
#   JWT_SECRET=..., DOLL_TOKEN_HMAC_SECRET=..., STAFF_SECRET_KEY=<base64 32 byte> (chuỗi giả)
#   TRUSTED_PROXIES=172.19.0.0/16          # để k6 giả IP từng khách qua X-Forwarded-For
#   FRONTEND_URL=http://localhost:3000
docker run -d --name vitale_lt_api --network vitale_lt --cpus=1 --memory=512m -p 5099:5000 --env-file lt.env vitale-api:loadtest

docker exec -i vitale_lt_db psql -U postgres -d vitale_lt < loadtest/seed-destinations.sql
bash loadtest/prepare-users.sh
```

## Chạy

```bash
# Git Bash cần MSYS_NO_PATHCONV=1 để không đổi /scripts thành đường dẫn Windows
export MSYS_NO_PATHCONV=1
K="docker run --rm --network vitale_lt -v $(pwd -W)/loadtest:/scripts grafana/k6 run"
$K /scripts/smoke.js
$K -e CHAT=1 /scripts/load.js
$K /scripts/spike.js
$K /scripts/abuse.js
$K /scripts/soak.js &  while sleep 30; do docker stats --no-stream --format '{{.MemUsage}}' vitale_lt_api; done
PYTHONIOENCODING=utf-8 python loadtest/slow_client.py 127.0.0.1 5099 200
```

Production smoke (đã được đồng ý): `docker run --rm -v $(pwd -W)/loadtest:/scripts grafana/k6 run -e BASE=https://<domain API qua proxy> /scripts/smoke.js`.

## Ghi chú

- 429 / 503 trong `load`/`spike` được coi là **từ chối gọn** (không tính `http_req_failed`); `check` vẫn đếm riêng.
- Chat `403` = khách hết lượt trong ngày; `503` = hết ngân sách AI chung (kill switch) — chạy nhiều lần trong ngày sẽ gặp.
- k6 không gửi lại cookie `secure` qua http local ⇒ `load.js` tự gắn header `Cookie: vitale_jwt=...`.
- Dọn: `docker rm -f vitale_lt_api vitale_lt_db && docker network rm vitale_lt`.
