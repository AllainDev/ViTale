#!/usr/bin/env bash
# V3-22: tạo 20 tài khoản thử tải trên API LOCAL rồi đánh dấu đã xác minh email (chỉ DB container vitale_lt_db).
# KHÔNG chạy vào production.
set -euo pipefail
BASE="${BASE:-http://localhost:5099}"
case "$BASE" in *run.app*|*vitale.com.vn*) echo "Chỉ dùng cho môi trường local." >&2; exit 1;; esac

for i in $(seq 1 20); do
  # Mỗi tài khoản 1 IP giả để không đụng giới hạn đăng ký theo IP.
  curl -s -o /dev/null -w "vitale.lt.$i: %{http_code}\n" -X POST "$BASE/api/v1/auth/register" \
    -H 'Content-Type: application/json' -H "X-Forwarded-For: 10.99.0.$i" \
    -d "{\"email\":\"vitale.lt.$i@gmail.com\",\"password\":\"LoadTest123!\",\"fullName\":\"Load Test $i\"}"
done

docker exec vitale_lt_db psql -U postgres -d vitale_lt -c \
  "UPDATE passport_accounts SET is_email_verified = true WHERE email LIKE 'vitale.lt.%@gmail.com';"
