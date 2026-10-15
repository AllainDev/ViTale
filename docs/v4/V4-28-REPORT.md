# V4-28 — Báo cáo kiểm tra tổng đợt 4

- Ngày: 2026-10-15 · code: `main` @ `d7aaa15` (V4-00 … V4-27; V4-22 phần sitemap ở nhánh `v4-22-sitemap`)
- **Production chưa có code V4**: `origin/main` vẫn là `34e50b3` (14/10), `main` local đi trước 35 commit, chưa push / deploy. Mọi dòng cần production được kiểm **trạng thái trước deploy** (đọc, không ghi) và để ⏸️ cho chủ dự án kiểm lại sau deploy.
- Trạng thái: ✅ đạt · ❌ không đạt · ⏸️ chờ chủ dự án (deploy / dashboard / số liệu).
- Không sửa code trong task này.

| # | Mục | Lệnh / thao tác đã chạy | Kết quả thật (rút gọn) | TT |
|---|---|---|---|---|
| 1 | Toàn bộ test | `scripts/verify.ps1` | build 0 lỗi · backend **699 passed, 0 failed** · tsc 0 · jest **561 passed, 0 failed** | ✅ |
| 1b | Playwright | `npx playwright test --project=chromium --workers=2`, rồi `--last-failed --workers=1` | 51 pass / 9 fail ⇒ chạy lại tuần tự: 2 pass, **7 fail**. Chạy 2 test có mock API (`anonymous.spec.ts:14`, `chat-lock.spec.ts:13`) trên frontend **trước V4** (`34e50b3`, bản sao tạm, `next dev --webpack`): **cũng fail** ⇒ có từ trước. 5 test còn lại cần backend / dữ liệu thật (`chat-stability`, `destinations-map`, `passport-book` ×2, `showcase`) — cùng nhóm 7 fail đã ghi ở V4-12. Chi tiết: FINDINGS V4-012 | 🟡 không có lỗi mới do V4 |
| 2 | S1/N2/N3/L3 OAuth | `dotnet test --filter "OAuthSignIn\|AuthFlowTests"` | 14/14 PASS. Thử tay Google / Facebook: chưa có kết quả của chủ dự án | ✅ test · ⏸️ tay |
| 3 | S2/P4 TTS | `dotnet test --filter TtsBudget` · Playwright `chat-guest.spec.ts:15` (3 chip demo, bắt request `/chat/*`) | 6/6 PASS · `ok` — bấm chip không gọi `/chat/*`. `curl` POST `/chat/tts` không đăng nhập ⇒ 401: chỉ có trên production sau deploy (test `TtsBudget` đã kiểm 401) | ✅ test · ⏸️ prod |
| 4 | S3 traveler | `dotnet test --filter AnonymousTraveler` · `curl -s -D - https://api.vitale.com.vn/api/v1/collections` | 8/8 PASS · production (bản cũ): còn `set-cookie: vitale_session=…` ⇒ đúng như trước sửa. Đếm `travelers` 20 request: không chạy (backend local không chạy; DB dev chậm migration) — test `AnonymousTraveler` kiểm cùng điều | ✅ test · ⏸️ prod |
| 5 | S4 | `dotnet test --filter AuthFlowTests` | 7/7 PASS (gồm đặt lại mật khẩu thu hồi phiên) | ✅ |
| 6 | S5/S6 cookie + HSTS | `dotnet test --filter "CookieFlags\|Hardening\|HealthEndpoint"` · `curl -sI` | 13/13 PASS · production (bản cũ): cookie `samesite=lax; httponly`, **chưa** `secure`, **không** `strict-transport-security` ⇒ chờ deploy | ✅ test · ⏸️ prod |
| 7 | S7 proxy | `curl -s -o /dev/null -w "%{http_code}" https://vitale.com.vn/api/v1/health` | `404` — Worker proxy (V4-09 commit 1) chưa deploy; V4-09 commit 2 còn chờ | ⏸️ |
| 8 | S9 email | `dotnet test --filter EmailThrottle` | 6/6 PASS | ✅ |
| 9 | N1 workflow | `gh run list --workflow health-snapshot.yml --limit 3` | `gh` không cài trên máy này. Workflow mới (V4-00) chưa push | ⏸️ |
| 10 | N4/N5 thông báo lỗi | `npx jest authErrors passwordPolicy AuthScreen src/app/privacy src/app/terms` | 40/40 PASS (câu lỗi EN/VI, gửi lại email xác minh). Playwright `/en/login`, `/vi/login` với backend thật: không có backend local ⇒ thử tay sau deploy | ✅ jest · ⏸️ tay |
| 11 | N6 chấm vàng | `curl -N "https://api.vitale.com.vn/api/v1/chat/accessory/nonBaTam?language=vi"` | `event: content` + `data: {"delta":"N"}` … ⇒ production **đã có** dữ liệu (14/10 là 404) | ✅ |
| 12 | C1 | `dotnet test --filter "ChatQuota\|ChatLimits"` | 10 Domain + 24 integration PASS | ✅ |
| 13 | C2 | Playwright `chat-guest.spec.ts:54` | lượt song song: fail (`next dev` nguội — V4-010) · chạy lại `--workers=1`: **ok** | ✅ |
| 14 | P1 nén | `dotnet test --filter Compression` · `curl -H "Accept-Encoding: br" -D - …/collections` | 4/4 PASS · production (bản cũ): `200`, **không** `content-encoding` ⇒ chờ deploy | ✅ test · ⏸️ prod |
| 15 | P2 tĩnh | `ls -l` · `curl -sI https://vitale.com.vn/models/…` | `nangtam.v2.glb` **704.612 B** (cũ 4.038.296 B), `images/bg-texture-v2.webp` **63.784 B**; `_headers` có `/models/*`, `/images/*` cache 30 ngày. Production (bản cũ): `nangtam.v2.glb` / `bg-texture-v2.webp` 404, `nangtam.glb` `max-age=0` ⇒ chờ deploy | ✅ repo · ⏸️ prod |
| 16 | P3 | `dotnet test --filter CurrentTraveler` | 6/6 PASS (1 lần đọc traveler / request) | ✅ |
| 17 | P5 | `dotnet test --filter "JobsProbe\|Health"` | 26/26 PASS. Trang Sức khoẻ "Job nền" xanh: sau deploy + 1 lượt workflow | ✅ test · ⏸️ prod |
| 18 | L1/L5/L6/L7/L9/L10/L11 | `dotnet test --filter "ConnectionString\|AuthFlowTests\|HealthEndpoint\|TokenHash\|PassportAccount"` · `grep X-XSS _headers Program.cs` · `git ls-files \| grep <7 file rác>` | 8 Domain + 24 integration PASS · `X-XSS` chỉ còn trong chú thích `Program.cs:717` · `git ls-files`: **không còn** file rác. Production (bản cũ) còn `x-xss-protection: 1; mode=block` ⇒ chờ deploy | ✅ repo · ⏸️ prod |
| 19 | Riêng tư | `dotnet test --filter "AccountErasure\|UserAdmin"` · đọc `privacy/page.tsx` | 7/7 PASS · `/privacy` EN/VI có mục "How long we keep data" / "Thời gian lưu giữ" | ✅ |
| 20 | Thanh toán | `dotnet test --filter "Payment\|PayPal\|Sepay\|AdminPayments"` · Playwright `premium.spec.ts`, `scan-claim.spec.ts` | 39/39 PASS · Playwright 3/3 + 3/3 ok. Mua thật / hoàn tiền (V4-22): chưa bật bán thật | ✅ test · ⏸️ live |
| 21 | Lighthouse | — | Không chạy: Lighthouse không cài trong dự án (không thêm package); 5 trang cần bản đã deploy. Chủ dự án chạy PageSpeed Insights (Mobile) sau deploy | ⏸️ |
| 22 | Chi phí | — | Chờ chủ dự án gửi: Neon CU-giờ tháng này, GitHub Actions phút, MiniMax ký tự TTS / ngày | ⏸️ |

## Việc chủ dự án làm để đóng các dòng ⏸️ (sau push + deploy)

Thứ tự deploy và migration: xem "Việc chủ dự án phải làm tay" của từng task trong `PROGRESS.md` (migration cần chạy: `AddTtsChars`, `AddEmailSendLog`, `AddPayments`, `NormalizeAccountEmails`, `HashAccountTokens` — tạo nhánh Neon sao lưu trước).

```bash
curl -sI https://vitale.com.vn/vi | grep -iE "permissions-policy|x-xss|strict-transport"     # có permissions-policy, KHÔNG x-xss
curl -s -D - -o /dev/null https://api.vitale.com.vn/api/v1/collections | grep -iE "set-cookie|strict-transport"   # KHÔNG set-cookie; có HSTS
curl -s -D - -o /dev/null -H "Accept-Encoding: br" https://api.vitale.com.vn/api/v1/collections | grep -i content-encoding   # br
curl -s -o /dev/null -w "%{http_code}\n" -X POST https://api.vitale.com.vn/api/v1/chat/tts -H "Content-Type: application/json" -d '{"text":"xin chao"}'   # 401
curl -s -o /dev/null -w "%{http_code}\n" https://vitale.com.vn/api/v1/health   # 200 (sau V4-09)
curl -sI https://vitale.com.vn/models/nangtam.v2.glb | grep -iE "^HTTP|cache-control"   # 200, max-age=2592000
gh run list --workflow health-snapshot.yml --limit 3   # xanh
```
Thêm: thử Google / Facebook đăng nhập (dòng 2); `/en/login`, `/vi/login` sai mật khẩu / chưa xác minh / email đã có / mật khẩu yếu (dòng 10); trang Sức khoẻ "Job nền" (dòng 17); PageSpeed Mobile 5 trang (dòng 21); số liệu chi phí (dòng 22).

## FINDINGS còn mở

| ID | Tiêu đề | Trạng thái |
|---|---|---|
| V4-001 | Cổng thử nghiệm thanh toán cần địa chỉ công khai | 👀 |
| V4-002 | Xoá `nangtam.glb`, `new-bg-texture.svg` cũ sau 30 ngày | 🆕 |
| V4-004 | Thông báo hết lượt ghi cứng "50 câu", mặc định thật 30 | 🆕 |
| V4-005 | Playwright WebKit / Mobile Safari: click trên màn Nàng Tấm treo | 🆕 |
| V4-006 | Cột `travelers."IsAnonymous"` không theo snake_case | 🆕 |
| V4-007 | Model Nàng Tấm production có thể tải từ R2 | 👀 |
| V4-008 | Giới hạn thư "Quên mật khẩu" theo địa chỉ nhận | 🆕 |
| V4-009 | PayPal: chỗ [SANDBOX] chưa kiểm thật | 🆕 |
| V4-010 | Playwright song song trên `next dev` nguội: 500 ngẫu nhiên | 🆕 |
| V4-011 | "Account help" / "Account support" không thống nhất | 🆕 |
| V4-012 | 7 test Playwright fail từ trước V4 (2 test lỗi thời, 5 cần backend) | 🆕 (mới, task này) |

## Đề xuất cho đợt sau (không tự làm)
1. Sửa / cập nhật 2 test Playwright lỗi thời (V4-012) và cho 5 test cần backend chạy với backend thử (Testcontainers + `dotnet run`) hoặc mock — để `npx playwright test` xanh làm cổng thật.
2. Xử lý V4-004 (câu "50 câu" sai số lượt) — khách thấy trực tiếp.
3. Turnstile cho form gửi thư (S9 phần để sau) và V4-008.
4. CSP (L5 phần còn lại) sau khi proxy V4-09 ổn định.
5. Sau 30 ngày kể từ deploy V4-12: V4-002 xoá tài nguyên cũ.
