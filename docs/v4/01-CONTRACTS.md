# 01 — Hợp đồng đợt 4 (bổ sung cho `docs/v3/01-CONTRACTS.md`)

Quy ước giữ nguyên: lỗi trả `{ errorCode, message, traceId, timestamp, details? }` (rate limiter: `{ error, errorCode: "RATE_LIMIT_EXCEEDED", retryAfterSeconds }`); danh sách admin `{ items, total, page, pageSize }`; POST tới `/api/v1/admin/*` cần header `X-ViTale-Staff: 1`. Tên dưới đây phải dùng **đúng nguyên văn**.

---

## A. Mã lỗi mới
| errorCode | HTTP | Khi nào | Task |
|---|---|---|---|
| `TTS_LOGIN_REQUIRED` | 401 | Gọi `/chat/tts` khi chưa đăng nhập | V4-07 |
| `TTS_BUDGET_EXHAUSTED` | 429 | Hết trần ký tự giọng đọc; `details: { scope: "user" \| "global", resetAt }` | V4-07 |
| `AUTH_EMAIL_INVALID` | 400 | Email sai định dạng / email tạm thời khi đăng ký (trước là `VALIDATION_ERROR`) | V4-03 |
| `AUTH_EMAIL_DOMAIN_INVALID` | 400 | Tên miền email không tồn tại (trước là `VALIDATION_ERROR`) | V4-03 |
| `OAUTH_EMAIL_REQUIRED` | — (nội bộ) | Facebook/Google không trả email ⇒ redirect FE `?error=email_required` | V4-02 |
| `OAUTH_EMAIL_UNVERIFIED` | — (nội bộ) | Google `email_verified=false` ⇒ redirect FE `?error=email_unverified` | V4-02 |
| `PAYMENT_NOT_ELIGIBLE` | 403 | Không đủ điều kiện mua; `details: { reason: "LOGIN_REQUIRED" \| "EMAIL_UNVERIFIED" \| "OWNS_DOLL" \| "DISABLED" }` | V4-15 |
| `PAYMENT_CONSENT_REQUIRED` | 400 | Thiếu `consent: true` | V4-15 |
| `PAYMENT_PROVIDER_ERROR` | 502 | PayPal lỗi / không trả link duyệt | V4-15 |
| `PAYMENT_ORDER_NOT_FOUND` | 404 | Mã đơn không có hoặc không thuộc người gọi | V4-15, V4-20 |
| `PAYMENT_EVENT_NOT_FOUND` | 404 | Manager thao tác giao dịch không có | V4-20 |
| `PAYMENT_ALREADY_PAID` | 409 | Gán giao dịch cho đơn đã `paid` | V4-20 |
| `PAYMENT_INVALID_STATE` | 409 | Hành động không hợp trạng thái đơn | V4-20 |
| `ACCOUNT_NOT_FOUND` | 404 | Manager gán theo email không có tài khoản | V4-20 |

Mã lỗi OAuth trên URL FE `/auth/callback?error=`: `email_required`, `email_unverified`, `access_denied`, `auth_failed`, `remote_failure`, `no_claims`, `missing_id` (V4-02, V4-03).

## B. API mới / thay đổi
| Method + path | Thay đổi | Task |
|---|---|---|
| `POST /api/v1/chat/tts` | Bắt đăng nhập + trần ký tự | V4-07 |
| `POST /auth/login`, `/auth/link-account`, `/auth/refresh` | **Bỏ** JWT khỏi body (chỉ cookie) | V4-24 |
| `GET /payments/offer` | `{ enabled, priceUsd: "4.99", priceVnd: 100000, days: 30, eligible, reason, premiumUntil, premiumDailyLimit }` | V4-15 |
| `POST /payments/paypal/orders` | `{ consent, language }` ⇒ `{ code, approveUrl }` | V4-15 |
| `POST /payments/paypal/orders/{code}/capture`, `/cancel` | | V4-15 |
| `GET /payments/orders/{code}` | `{ code, provider, status, premiumUntil }` | V4-15 |
| `GET /payments/orders/unseen` · `POST /payments/orders/{code}/seen` | 204 khi không có | V4-15 |
| `POST /payments/paypal/webhook` | Xác minh chữ ký PayPal, 400 nếu sai | V4-15 |
| `POST /payments/vietqr/orders` | ⇒ `{ code, amount, bankName, accountNo, accountName, content, qrImageUrl, expiresAt }` | V4-16 |
| `POST /payments/sepay/webhook` | HMAC; luôn `200 {"success": true}` khi đã ghi nhận | V4-16 |
| `GET /api/v1/me/dolls` (`MeController`) | Thêm `onlinePass: { productId, status: "active" \| "expired", expiresAt } \| null` | V4-17 |
| `GET/POST /api/v1/admin/payments/…` | `orders`, `events`, `orders/{code}/grant`, `events/{id}/assign`, `orders/{code}/refunded`, `events/{id}/resolve`, `orders/{code}/refund-quote` (Manager) | V4-20 |
| `GET /api/v1/admin/reports/overview` | Thêm `paymentsMonthUsdCents`, `paymentsMonthVnd` | V4-20 |

Rate limit mới (bảng `Program.cs`): `/api/v1/payments/paypal/orders` 10/phút/traveler; `/api/v1/payments/vietqr/orders` 10/phút/traveler; `/api/v1/payments/orders` 60/phút/traveler.

## C. Dữ liệu (migration)
| Migration | Nội dung | Task |
|---|---|---|
| `AddTtsChars` | `chat_daily_usage.tts_chars int not null default 0` | V4-07 |
| `AddEmailSendLog` | Bảng `email_send_log(id bigserial, recipient_hash varchar(64), sent_at timestamptz)`, index `(recipient_hash, sent_at)` | V4-13 |
| `AddPayments` | Bảng `payment_orders`, `payment_events` đúng `10-THANH-TOAN-PREMIUM.md` mục 4 (`payment_events.outcome` cho phép null) | V4-14 |
| `NormalizeAccountEmails` | `UPDATE passport_accounts SET email = lower(trim(email))` | V4-23 |
| `HashAccountTokens` | Băm SHA-256 token xác minh / đặt lại đang chờ | V4-26 |
Không migration: V4-06 (dọn traveler trong job), V4-27 (xoá/ẩn trong job + anonymize).

## D. Biến môi trường mới
| Biến | Nơi đặt | Mặc định | Task |
|---|---|---|---|
| `TTS_DAILY_CHARS_PER_USER` | Cloud Run | `20000` | V4-07 |
| `TTS_GLOBAL_DAILY_CHARS` | Cloud Run | `300000` | V4-07 |
| `EMAIL_PER_RECIPIENT_DAILY` | Cloud Run | `3` | V4-13 |
| `API_ORIGIN`, `PROXY_SECRET` | Cloudflare Worker `vitale` → Settings → Variables and Secrets (runtime, kiểu Secret) | — | V4-09 |
| `PAYMENTS_ENABLED`, `PREMIUM_DAYS`, `PREMIUM_PRICE_USD_CENTS`, `PREMIUM_PRICE_VND`, `PAYPAL_ENV`, `PAYPAL_CLIENT_ID`, `PAYPAL_CLIENT_SECRET`, `PAYPAL_WEBHOOK_ID`, `SEPAY_WEBHOOK_SECRET`, `VIETQR_BANK`, `VIETQR_ACCOUNT_NO`, `VIETQR_ACCOUNT_NAME`, `PAYMENT_NOTIFY_EMAIL` | Cloud Run (bí mật qua Secret Manager) | `10-THANH-TOAN-PREMIUM.md` mục 5 | V4-14 |
| `PAYMENTS_TEST_EMAILS` | Cloud Run | rỗng (G1 — chờ duyệt) | V4-14 |
| `TTS_GEN_API`, `TTS_GEN_EMAIL`, `TTS_GEN_PASSWORD` | Chỉ khi chạy script trên máy chủ dự án | — | V4-07 |

## E. Cookie & header
| Mục | Giá trị | Task |
|---|---|---|
| `vitale_jwt`, `vitale_refresh_token`, `vitale_session` | `HttpOnly; Secure` (ngoài Development); `SameSite=Lax` | V4-08 |
| `Strict-Transport-Security` | `max-age=86400` (API + `_headers`); sau 7 ngày ổn ⇒ `31536000` | V4-08 |
| `Permissions-Policy` | Site: `camera=(self), microphone=(self), geolocation=(self), payment=(), usb=(), serial=(), bluetooth=(), browsing-topics=()`; API: `camera=(), microphone=(), geolocation=()` | V4-25 |
| `X-XSS-Protection` | **Bỏ** | V4-25 |
| `Cache-Control` `/models/*`, `/images/*`, `/audio/*` | `public, max-age=2592000` — đổi nội dung = đổi tên file | V4-12 |
| Nén phản hồi API | brotli/gzip cho JSON; **không** `text/event-stream` | V4-11 |

## F. File tĩnh mới
| Đường dẫn | Ghi chú | Task |
|---|---|---|
| `frontend/public/audio/tts/*.mp3` + `frontend/src/content/staticSpeech.ts` | Sinh bằng `frontend/scripts/gen-static-tts.ts`; chạy lại khi đổi câu demo / nội dung chấm vàng / giọng | V4-07 |
| `frontend/public/models/nangtam.v2.glb`, `frontend/public/images/bg-texture-v2.webp` | Bản nén, giữ file cũ ≥ 30 ngày | V4-12 |
| `frontend/wrangler.jsonc`, `frontend/worker/` | Worker = file tĩnh + proxy `/api/*` | V4-09 |
