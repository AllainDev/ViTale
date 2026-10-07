# FINDINGS — Phát hiện ngoài phạm vi

> Theo luật `R1` trong `00-EXECUTION-RULES.md`: khi phát hiện vấn đề **không nằm trong TASK đang làm**, ghi vào đây và **đi tiếp** — tuyệt đối không tự ý sửa.

---

## Cách ghi

```markdown
### F-NNN — <tiêu đề ngắn>
- **Phát hiện khi làm**: TASK-NN
- **File / dòng**: path/to/file.cs:123
- **Mức độ đề xuất**: 🔴 CRITICAL / 🟠 HIGH / 🟡 MEDIUM / 🟢 LOW
- **Mô tả**: <chuyện gì đang sai>
- **Vì sao không sửa ngay**: <ngoài phạm vi / cần quyết định của người dùng / rủi ro cao>
- **Đề xuất**: <nên làm gì>
- **Trạng thái**: 🆕 mới / 👀 đã báo người dùng / ✅ đã xử lý ở TASK-XX / 🗑️ bỏ qua
```

---

## Mục đã biết trước (điền kết quả vào đây khi làm TASK tương ứng)

### F-001 — Kết quả kiểm tra lạm dụng secret đã lộ
- **Phát hiện khi làm**: TASK-01 Bước 2
- **Mức độ**: 🔴 CRITICAL
- **Cần điền**:
  - Groq Console → Usage: có spike bất thường không? → ______
  - Cloudflare R2 → Metrics: có request lạ không? → ______
  - Gmail → Security activity: có đăng nhập lạ không? → ______
  - Gmail → Sent: có thư spam gửi đi không? → ______
- **Trạng thái**: 🆕

### F-002 — `TokenService` vẫn inject `ApplicationDbContext` trực tiếp
- **Phát hiện khi làm**: rà soát kiến trúc (TASK-14)
- **File**: `backend/Infrastructure/Services/TokenService.cs:49`
- **Mức độ**: 🟢 LOW
- **Mô tả**: `TokenService` inject thẳng `ApplicationDbContext`.
- **Vì sao không sửa**: `TokenService` là **adapter** triển khai port `ITokenService` nằm ở tầng Application. Adapter được phép biết về EF Core — khác hẳn `GamificationService`/`CheckinService` vốn là **use-case** nên không được. Về mặt kiến trúc, đây **không phải vi phạm**.
- **Đề xuất**: giữ nguyên. Ghi lại để lần review sau không báo trùng.
- **Trạng thái**: 🗑️ bỏ qua (có chủ đích)

### F-003 — Rate limiter lưu bộ đếm trong bộ nhớ từng instance
- **Phát hiện khi làm**: TASK-08
- **File**: `backend/WebApi/Program.cs` (khối `AddRateLimiter`)
- **Mức độ**: 🟡 MEDIUM (chỉ khi scale-out)
- **Mô tả**: `GlobalLimiter` giữ bộ đếm trong RAM của từng process. Chạy N instance ⇒ giới hạn thực tế = `limit × N`.
- **Vì sao không sửa**: hiện chỉ chạy 1 instance; giải pháp phân tán cần Redis, là thay đổi hạ tầng.
- **Đề xuất**: khi scale ra nhiều instance, chuyển sang limiter lưu trạng thái ở Redis.
- **Trạng thái**: 🆕

### F-004 — Bộ nhớ rác của `refresh_tokens` chưa có cơ chế dọn
- **Phát hiện khi làm**: TASK-05
- **Mức độ**: 🟢 LOW
- **Mô tả**: `IRefreshTokenRepository.DeleteExpiredBeforeAsync` đã có nhưng **chưa ai gọi**. Bảng sẽ phình dần theo số lần refresh.
- **Đề xuất**: thêm một `BackgroundService` chạy mỗi ngày, xoá token hết hạn quá 7 ngày. Hoặc một cron job gọi endpoint admin.
- **Trạng thái**: 🆕

### F-005 — Đổi `DOLL_TOKEN_HMAC_SECRET` làm hỏng QR đã in
- **Phát hiện khi làm**: TASK-01 / TASK-22
- **Mức độ**: 🟠 HIGH (tuỳ tình huống)
- **Cần điền**: số lượng `doll_tokens` thật đã in ra QR vật lý → ______
- **Mô tả**: nếu đã có QR in trên búp bê thật, đổi secret sẽ làm toàn bộ QR đó không verify được.
- **Đề xuất nếu có QR thật**: bổ sung cơ chế "legacy secret" — `TokenService` verify bằng danh sách secret (mới + cũ), nhưng **ký** chỉ bằng secret mới. Cần một TASK riêng.
- **Trạng thái**: 🆕

---

## Phát hiện mới

<!-- Thêm F-006 trở đi vào đây -->

### F-006 — `verify.ps1` parse sai kết quả do bug encoding Tee-Object
- **Phát hiện khi làm**: TASK-00 (Giai đoạn 4)
- **File**: `scripts/verify.ps1` dòng 42 (`Tee-Object -FilePath $log`) + dòng 45 (`Get-Content $log -Raw`)
- **Mức độ**: 🟡 MEDIUM
- **Mô tả**: PowerShell 5.1 mặc định `Tee-Object` ghi file ở encoding **Unicode (UTF-16 LE)**. `Get-Content` mặc định đọc **UTF-8**. Hai bên không khớp → nội dung file bị đọc thành chuỗi rỗng/garbled (mỗi ký tự cách nhau 1 byte NULL). Regex `(\d+) Error\(s\)`, `Failed:\s+(\d+)`, `Passed:\s+(\d+)` đều không match → script báo "0 passed, 0 failed", "build FAIL (0 error)".
- **Hậu quả thực tế**:
  - Số liệu parse được (0 pass, 0 fail) khiến script nghĩ "đã cải thiện so với baseline 2 fail" và ngược lại tưởng "build FAIL" dù thực tế PASS.
  - Không phải regression do code TASK-00 gây ra.
- **Vì sao không sửa ngay**: ngoài phạm vi TASK-00. Sửa script ảnh hưởng mọi TASK sau, cần quyết định riêng.
- **Đề xuất**: thêm `-Encoding utf8` vào `Tee-Object`, hoặc ép `Get-Content -Encoding Unicode`. Có thể tạo TASK riêng hoặc sửa lẹ ở đầu TASK-09 (vì `verify.ps1` được dùng xuyên suốt).
- **Nguyên nhân gốc (xác minh qua log `_verify-*.txt`)**: không chỉ do encoding. Hàm `Run` cũ đặt tên tham số là `$Args` — trùng biến tự động `$args` của PowerShell — nên lệnh thực tế chạy thành `npx Exe`, `npm Exe`, và `dotnet` **không có đối số**. `tsc` và `jest` **chưa từng chạy**; số liệu trong `_baseline.json` cũ không phản ánh thực tế. File đó đã được đổi tên thành `_baseline.INVALID-do-verify-cu-hong.json`; phải ghi mốc lại.
- **Trạng thái**: ✅ đã xử lý — `verify.ps1` viết lại (đổi `$Args` → `$ArgList`): giữ output trong bộ nhớ thay vì ghi file rồi đọc lại, log UTF-8 không BOM, ép `DOTNET_CLI_UI_LANGUAGE=en` + `-tl:off`. Thêm chốt an toàn: không đọc được dòng tổng kết test ⇒ coi là FAIL (trước đây đọc sai thành "0 failed" = báo PASS giả).

### F-007 — Groq luôn là provider chính khi có cả hai key
- **Phát hiện khi làm**: rà soát TASK-00
- **File**: `backend/Infrastructure/Services/ChatProviderChainBuilder.cs` (comment đầu class + dòng gán `priority`)
- **Mức độ**: 🟡 MEDIUM
- **Mô tả**: Comment nói "provider đứng sau trong .env là provider chính", nhưng code gán `priority` tăng dần theo **thứ tự trong code** (Groq trước, MiniMax sau). `ChatProviderChain` sắp theo `Priority` tăng dần ⇒ **Groq luôn được thử trước**. Groq dùng `EnsureSuccessStatusCode` nên 401 (key đã bị revoke ở TASK-01) là lỗi non-retryable ⇒ chain dừng ngay, **MiniMax không bao giờ được gọi** ⇒ chat trả 503.
- **Hệ quả thực tế**: `backend/WebApi/.env` hiện có cả `GROQ_API_KEYS` (chính là key đã lộ) lẫn `MINIMAX_API_KEY`. Test chat lúc này thực ra đang test **Groq**, không phải MiniMax.
- **Xử lý tạm**: comment 3 dòng `GROQ_*` trong `backend/WebApi/.env`. `check-env.ps1` và `test-minimax.ps1` đã cảnh báo trường hợp này.
- **Đề xuất sửa gốc**: thêm biến `AI_PRIMARY_PROVIDER=minimax|groq` để chọn tường minh; sửa comment cho đúng sự thật. Cần một TASK riêng.
- **Trạng thái**: 🆕

### F-008 — Working tree bị reset lúc ~12:18 (giờ VN) ngày 21/09, mất thay đổi của TASK-00
- **Phát hiện khi làm**: kiểm tra kết quả TASK-00
- **Mức độ**: 🟠 HIGH (quy trình)
- **Mô tả**: Toàn bộ file được git theo dõi bị ghi lại cùng lúc (mtime giống nhau), chuyển sang CRLF; các file trước đó bị xoá cục bộ (`merge.sql`, `ApplyFix.cs`, `apply_fix.js`) xuất hiện trở lại; mọi thay đổi TASK-00 trong 4 file biến mất. Dấu hiệu của `git checkout -- .` / `git restore .` / `git reset --hard` / `git stash` chạy trên Windows. Không có stash để khôi phục.
- **Đã xử lý**: áp dụng lại TASK-00 đúng theo tài liệu (giữ CRLF). Thêm `git restore`, `git stash`, `git checkout .`, `git switch` vào danh sách `ask` trong `.claude/settings.json` để agent phải hỏi trước.
- **Lưu ý**: git trong môi trường Linux (không bật `core.autocrlf`) thấy ~340 file "modified" chỉ vì CRLF. Trên Windows (autocrlf=true) `git status` phải chỉ còn các file thay đổi thật — luôn kiểm tra bằng `git diff --ignore-cr-at-eol --stat`.
- **Trạng thái**: ✅ đã áp dụng lại — cần người dùng xác nhận ai đã chạy lệnh reset để tránh lặp lại

### F-009 — MiniMax trả HTTP 200 kèm lỗi trong body → thông báo lỗi khó hiểu
- **Phát hiện khi làm**: viết `scripts/test-minimax.ps1`
- **File**: `MiniMaxChatProvider.cs` — `result.choices.First()`
- **Mức độ**: 🟢 LOW
- **Mô tả**: Một số lỗi của MiniMax trả 200 với `base_resp.status_code != 0` và `choices` rỗng. `First()` ném `InvalidOperationException: Sequence contains no elements` — người đọc log không biết đó là lỗi tài khoản/key.
- **Đề xuất**: đọc `base_resp` và ném `HttpRequestException` có thông điệp rõ ràng. `test-minimax.ps1` đã xử lý trường hợp này phía script.
- **Trạng thái**: 🆕

### F-010 — `verify.ps1` gọi `npx`/`npm` qua biến → chạy nhầm `npx Exe`
- **Phát hiện khi làm**: ghi baseline (2026-09-24)
- **File**: `scripts/verify.ps1` (khối tsc + jest)
- **Mức độ**: 🟠 HIGH (quy trình)
- **Mô tả**: Trên Windows, `npx`/`npm` được phân giải thành `npx.ps1`/`npm.ps1`. Hai script này đọc lại `$MyInvocation.Line` để lấy tham số, nên khi gọi `& $Exe @ArgList` chúng nhận được chữ `Exe`. Kết quả: `tsc` **không chạy** (npm 404 "Exe") mà vẫn bị đếm là "0 error" (báo PASS giả); jest báo `Unknown command: "Exe"`.
- **Đã xử lý**: gọi thẳng `npx.cmd` / `npm.cmd`. Thêm chốt an toàn: tsc exit ≠ 0 mà không có dòng `error TS` ⇒ coi là KHÔNG đọc được kết quả (FAIL).
- **Trạng thái**: ✅ đã xử lý

### F-011 — Tài liệu fix-plan chứa nguyên văn secret cũ
- **Phát hiện khi làm**: rà soát trước commit tooling (2026-09-24)
- **File**: `TASK-01-rotate-secrets.md` (khối `secrets-to-scrub.txt`), `01-BASELINE.md`, `scripts/check-env.ps1`
- **Mức độ**: 🔴 CRITICAL nếu commit (repo PUBLIC — sẽ lộ lại đúng những gì TASK-01 vừa scrub)
- **Đã xử lý**: thay giá trị đầy đủ bằng placeholder `<...>` hoặc tiền tố ngắn (`qtroxjwm`, `gsk_2KQK...`) đủ để nhận diện. Lịch sử git đã sạch (`git log --all -S` rỗng).
- **Trạng thái**: ✅ đã xử lý

### F-012 — Key MiniMax trong `backend\WebApi\.env` không hợp lệ
- **Phát hiện khi làm**: TASK-00 bước 6.2 (2026-09-24)
- **Mức độ**: 🟠 HIGH (chặn chat runtime)
- **Mô tả**: key loại Coding/Token Plan (`sk-cp-`, 125 ký tự) trả `401 invalid api key (2049)` ở **cả** `api.minimax.io` lẫn `api.minimaxi.com` ⇒ key đã bị thu hồi / hết hạn / copy thiếu. Không phải lỗi code.
- **Đề xuất**: tạo key mới trong console MiniMax, dán vào `backend\WebApi\.env`, comment 3 dòng `GROQ_*` (F-007), rồi chạy runner `test-minimax` → `app-smoke`.
- **Trạng thái**: 👀 đã báo người dùng

### F-013 — Ngưỡng "30% cuối" trong TASK-03 Bước 3.4 sai trên code đúng
- **Phát hiện khi làm**: TASK-03 (2026-09-24)
- **File**: `docs/fix-plan/TASK-03-fix-broken-tests.md` Bước 3.4
- **Mức độ**: 🟢 LOW (lỗi kế hoạch, không phải lỗi code)
- **Mô tả**: `ChatPromptBuilder` nối `SafetyRails` sau cùng (đúng), nhưng khối này dài ~950/3000 ký tự nên câu đầu của nó ở vị trí 69,8% < 70% ⇒ assert fail dù code đúng.
- **Đã xử lý**: người dùng duyệt thay bằng assert cấu trúc (header SAFETY RAILS là header cuối, đứng sau KB/GPS/checkpoint). Đã mutation-test.
- **Trạng thái**: ✅ đã xử lý ở TASK-03

### F-014 — Test chính thức của TASK-04 không kiểm chứng hạn sử dụng
- **Phát hiện khi làm**: TASK-04 (2026-09-24)
- **File**: `backend/Domain.Tests/Services/JwtAuthServiceTests.cs`
- **Mức độ**: 🟡 MEDIUM
- **Mô tả**: 5 test trong TASK chỉ kiểm token mới, chữ ký sửa, chuỗi rác, định dạng refresh token, hash. Không có ca nào khẳng định token **hết hạn** bị `ValidateJwt` từ chối — tức chính lỗ hổng CRITICAL-1. Ai đó đặt lại `ValidateLifetime = false` thì toàn bộ test vẫn xanh.
- **Đã kiểm tay**: 8 ca bằng test tạm (xem PROGRESS TASK-04) — tất cả PASS.
- **Đề xuất**: thêm vĩnh viễn các ca: hết hạn → null; `ValidateExpiredJwt` đọc được; hết hạn 1 ngày → null; HS512 → null; sai secret → null. Cần người dùng duyệt vì ngoài phạm vi chữ của TASK.
- **Trạng thái**: ✅ người dùng duyệt — thêm 7 test vào JwtAuthServiceTests (mutation-test: gỡ ValidateLifetime ⇒ 2 test đỏ)

### F-015 — Reset mật khẩu qua email KHÔNG thu hồi các phiên cũ
- **Phát hiện khi làm**: TASK-06 (2026-09-24)
- **File**: `backend/WebApi/Controllers/AuthController.cs` — action `ResetPassword` (POST /auth/reset-password)
- **Mức độ**: 🟠 HIGH
- **Mô tả**: TASK-06 Bước 3.8 chỉ thu hồi phiên ở `ChangePassword`. Luồng "quên mật khẩu" — chính là luồng người dùng dùng khi nghi bị chiếm tài khoản — đổi mật khẩu nhưng refresh token của kẻ tấn công vẫn sống 30 ngày.
- **Đề xuất**: sau `await _accounts.UpdateAsync(account, ct);` trong `ResetPassword`, tìm traveler liên kết với `account.Id` và gọi `_refreshTokens.RevokeAllForTravelerAsync(travelerId, ct)`. Không cấp phiên mới (người dùng sẽ đăng nhập lại). Cần 1 TASK nhỏ riêng.
- **Trạng thái**: 👀 đã báo người dùng

### F-016 — Phát hiện token reuse có thể đăng xuất nhầm người dùng hợp lệ
- **Phát hiện khi làm**: TASK-06 (2026-09-24)
- **File**: `AuthController.Refresh`
- **Mức độ**: 🟡 MEDIUM (UX) — hành vi đúng về bảo mật
- **Mô tả**: Mọi token đã revoke gửi lên đều bị coi là reuse ⇒ thu hồi **toàn bộ** phiên. Các tình huống hợp lệ vẫn kích hoạt: (1) 2 tab cùng gọi `/auth/refresh` gần như đồng thời với cùng cookie — request thứ hai thấy token đã revoke; (2) token đã revoke do logout/đổi mật khẩu bị gửi lại (B5b, B7c đều trả "Session revoked…" và đăng xuất luôn các thiết bị khác).
- **Đề xuất**: (a) TASK-07 phía frontend phải gộp refresh (single-flight: chỉ 1 request refresh tại một thời điểm, các request 401 khác chờ kết quả); (b) cân nhắc "grace window" ~10–30 giây: token vừa bị xoay vòng mà gửi lại trong khoảng đó thì trả 401 thường, không revoke-all; (c) chỉ coi là reuse khi token có `ReplacedByTokenId != null` (bị xoay vòng), còn token revoke do logout thì trả 401 thường.
- **Trạng thái**: 👀 đã báo người dùng

### F-017 — Token admin vẫn lưu ở localStorage
- **Phát hiện khi làm**: TASK-07 (2026-09-24)
- **File**: `frontend/src/app/admin/**`, `components/admin/AdminGuard.tsx`, `FileDropzone.tsx`, `hooks/useR2Upload.ts` (key `vitale_admin_token`); backend `AdminAuthFilter` chỉ đọc header `Authorization`
- **Mức độ**: 🟠 HIGH — token admin sống 24h, XSS ở bất kỳ trang nào cùng origin đọc được ⇒ chiếm quyền admin
- **Vì sao không sửa**: ngoài phạm vi TASK-07 (TASK chỉ nói `vitale_jwt`); cần đổi cả backend (cookie admin riêng, Path `/api/v1/admin`) lẫn ~10 file frontend.
- **Đề xuất**: TASK riêng — admin login set cookie HttpOnly `vitale_admin_jwt`; `AdminAuthFilter` đọc cookie khi không có header; frontend admin bỏ localStorage, dùng `credentials: 'include'`.
- **Trạng thái**: 👀 đã báo người dùng

### F-018 — 2 jest suite "failed to run" có sẵn, và verify.ps1 không thấy
- **Phát hiện khi làm**: TASK-07 (2026-09-24)
- **File**: `frontend/src/lib/__tests__/generators.ts` (helper không có test, nằm trong `__tests__`); `frontend/e2e/showcase.spec.ts` (spec Playwright bị jest quét nhầm); `scripts/verify.ps1` (chỉ đọc dòng `Tests:`)
- **Mức độ**: 🟡 MEDIUM
- **Mô tả**: `Test Suites: 2 failed` từ trước TASK-07 (có trong log jest trước khi sửa). verify.ps1 chỉ đếm test fail nên báo "0 failed" — một suite mới không chạy được cũng sẽ lọt qua.
- **Đề xuất**: jest.config thêm `testPathIgnorePatterns: ['/e2e/']` và `testMatch` chỉ `*.test.ts(x)` (hoặc dời generators.ts ra khỏi `__tests__`) — hợp với TASK-20; verify.ps1 đọc thêm `Test Suites: N failed` vào baseline.
- **Trạng thái**: ✅ đã xử lý — jest `testMatch` chỉ nhận `*.test|*.spec`, bỏ qua `e2e/` và `.next/` ⇒ 22/22 suite chạy; verify.ps1 cộng số suite "failed to run" vào `jest_failed`.

### F-019 — Rate limiter không nhận ra người dùng đã đăng nhập (JWT)
- **Phát hiện khi làm**: TASK-08 (2026-09-24)
- **File**: `backend/WebApi/Middleware/AnonymousIdentityMiddleware.cs` (chỉ gán `Items["CurrentTraveler"]` khi KHÔNG có JWT) + khối `AddRateLimiter` trong Program.cs
- **Mức độ**: 🟡 MEDIUM
- **Mô tả**: Limiter chạy trước `UseAuthentication`, và `CurrentTraveler` chỉ có cho khách ẩn danh. Với người đã đăng nhập: luật "theo traveler" (chat, checkins, vouchers, profile, gamification) rơi về **theo IP**, và mức chat 30/phút cho người đã đăng ký **không bao giờ áp dụng** (luôn 20). Middleware cũ còn tệ hơn: bỏ qua giới hạn hoàn toàn với người đăng nhập. Hệ quả mới: nhiều người dùng chung Wi-Fi/NAT (khách du lịch cùng khách sạn) chia chung quota.
- **Đề xuất**: dùng `tid` từ `HttpContext.User` bằng cách đặt `UseAuthentication()` trước `UseRateLimiter()` (limiter vẫn chạy trước `UseAuthorization`), hoặc để AnonymousIdentityMiddleware gán traveler cho cả request có JWT hợp lệ.
- **Trạng thái**: 👀 đã báo người dùng

### F-020 — TRUSTED_PROXIES khi deploy lên Google Cloud
- **Phát hiện khi làm**: TASK-08 (2026-09-24)
- **Mức độ**: 🟠 HIGH (khi deploy)
- **Mô tả**: Đứng sau reverse proxy (Caddy/nginx trên VM, hoặc Google Cloud Load Balancer) mà để TRUSTED_PROXIES trống ⇒ mọi request có cùng IP của proxy ⇒ cả hệ thống chung quota 5 login/phút. Khai báo quá rộng (`0.0.0.0/0`) ⇒ lỗ hổng giả IP quay lại.
- **Đề xuất**: proxy cùng máy ⇒ `TRUSTED_PROXIES=127.0.0.1,::1`; proxy là container cùng mạng docker ⇒ CIDR của mạng đó; Google Cloud HTTPS Load Balancer ⇒ dải `35.191.0.0/16,130.211.0.0/22` (kiểm tra lại tài liệu GCP lúc deploy) và `ForwardLimit` có thể cần = 2 nếu vừa LB vừa nginx.
- **Trạng thái**: 👀 đã báo người dùng — cần chốt khi thiết kế hạ tầng

### F-021 — Deploy production cần bước migrate riêng (sau TASK-09)
- **Phát hiện khi làm**: TASK-09 (2026-09-24)
- **File**: `docker-compose.prod.yml` (`ASPNETCORE_ENVIRONMENT: Production`, không có bước/job migrate)
- **Mức độ**: 🟠 HIGH (khi deploy)
- **Mô tả**: Từ TASK-09, ngoài Development API chỉ KIỂM TRA migration và từ chối khởi động nếu còn thiếu. Nếu deploy lên Google Cloud bằng docker-compose.prod.yml mà không chạy `scripts/migrate.sh` (hoặc một container/job migrate một lần) TRƯỚC khi start API, lần deploy đầu tiên sẽ không lên.
- **Đề xuất**: khi thiết kế hạ tầng (cùng TASK-10/11): thêm service `migrate` chạy một lần trong compose prod (`depends_on` db, API `depends_on` migrate với `condition: service_completed_successfully`), hoặc bước migrate trong pipeline CI trước khi `docker compose up`.
- **Trạng thái**: 👀 đã báo người dùng

### F-022 — `.dockerignore` không loại `.env` và file DB
- **Phát hiện khi làm**: TASK-10 (2026-09-24)
- **File**: `backend/.dockerignore`
- **Mức độ**: 🟡 MEDIUM
- **Mô tả**: `COPY . .` ở stage build đưa `backend/WebApi/.env` (secret thật) và `vitale.db` vào build context + layer của stage build. Image runtime cuối **không** chứa (đã kiểm), nhưng layer build nằm trong cache máy build/CI và sẽ lộ nếu ai đó push/export stage build hoặc dùng remote builder.
- **Đề xuất**: thêm vào `backend/.dockerignore`: `**/.env`, `**/.env.*`, `**/*.db`, `**/*Tests/`.
- **Trạng thái**: 👀 đã báo người dùng

### F-023 — `dotnet watch` trong container dev không tự restart khi "rude edit"
- **Phát hiện khi làm**: TASK-12 (2026-09-24)
- **File**: `backend/Dockerfile` stage `dev`
- **Mức độ**: 🟡 MEDIUM (trải nghiệm dev)
- **Mô tả**: Sửa kiểu đổi field/constructor (ENC0020…) ⇒ log "Restart is needed to apply the changes" rồi app tiếp tục chạy **code cũ**; container không có TTY để trả lời prompt restart. Dev tưởng đã có code mới nhưng thực ra chưa.
- **Đề xuất**: thêm `DOTNET_WATCH_RESTART_ON_RUDE_EDIT=true` vào `ENV` của stage `dev` (1 dòng). Tạm thời: `docker compose restart api` (hoặc `app-smoke -Set restartapi`).
- **Trạng thái**: ✅ đã sửa — commit 7a01903

### F-024 — Người dùng MỚI không bao giờ check-in được lần đầu (409 ALREADY_COMPLETED)
- **Phát hiện khi làm**: TASK-13 bước 6.3, trên code TRƯỚC refactor (2026-09-24)
- **File**: `Infrastructure/Services/CheckinService.cs` (bước 6–8) + `GamificationService` (`GetOrCreateProfileAsync`, `UnlockDigitalStampAsync`)
- **Mức độ**: 🔴 CRITICAL — tính năng chính (check-in) hỏng với mọi user chưa có `user_gamification_profiles`
- **Mô tả**: `AwardXpAsync` → `GetOrCreateProfileAsync` truy vấn DB không thấy profile ⇒ tạo profile #1 (chỉ Add, chưa save). Ngay sau đó `UnlockDigitalStampAsync` lại truy vấn DB (EF query không thấy entity mới Add) ⇒ tạo profile #2 cùng `user_id`. `SaveChangesAsync` ⇒ `23505 duplicate key … idx_user_gamification_profiles_user_id` ⇒ khối catch "duplicate/unique" (vốn để chặn double-XP) biến nó thành 409 "Mỗi địa điểm chỉ được nhận thưởng một lần". Bước 8 (`IncrementCheckins`) cũng hỏng vì cùng lý do. Log: 2 lệnh `INSERT INTO user_gamification_profiles` trong cùng một save.
- **Đề xuất sửa (nhỏ, trong adapter)**: `GamificationProfileRepository.GetByUserIdAsync` / `GetByUserIdWithStampsAsync` kiểm tra `_db.UserGamificationProfiles.Local` (entity đang theo dõi) trước khi truy vấn DB; `CheckinService` bước 8 cũng dùng repository thay vì query thẳng. Kèm test: traveler mới check-in lần đầu ⇒ 200, XP = BaseCheckinXp, checkinsCount = 1, stampsUnlocked = 1; lần hai ⇒ 409 NO_XP_AVAILABLE.
- **Trạng thái**: ✅ đã xử lý ở TASK-14b — commit af5a4e0 (tra `Local` trước khi query; test `GamificationPersistenceTests`)

### F-025 — Check-in của user ĐÃ có profile trả 500 (UPDATE thay vì INSERT)
- **Phát hiện khi làm**: TASK-14 bước 6.3, xác nhận trên code trước TASK-13 (2026-09-24)
- **File**: model EF của `UserStamp`, `XpTransaction` (và có thể `UserBadge`) trong `ApplicationDbContext`; Domain tạo `Id = Guid.NewGuid()` ngay trong `Create()`
- **Mức độ**: 🔴 CRITICAL
- **Mô tả**: `profile.AddXp()` thêm `XpTransaction`, `profile.Stamps.Add(stamp)` thêm `UserStamp` vào collection của profile đang được theo dõi. Khoá Guid mặc định là "sinh khi Add"; entity con đã có sẵn Id nên khi DetectChanges gặp qua navigation, EF coi là bản ghi cũ ⇒ `UPDATE user_stamps …`, `UPDATE xp_transactions …` ⇒ 0 dòng ⇒ `DbUpdateConcurrencyException` ⇒ 500. 10 request song song đều 500.
- **Đề xuất**: `e.Property(x => x.Id).ValueGeneratedNever()` cho các entity con tự sinh Guid (UserStamp, XpTransaction, UserBadge, …) ⇒ EF đánh dấu Added. Sinh migration (dự kiến rỗng về SQL).
- **Trạng thái**: ✅ đã xử lý ở TASK-14b — commit af5a4e0 (`ValueGeneratedNever` cho Id của UserStamp/XpTransaction/UserBadge). Lưu ý: sau khi sửa F-026 mà KHÔNG có dòng này, tem mới sẽ bị EF coi là Unchanged và **mất im lặng** (không lỗi) — test bắt được.

### F-026 — `user_stamps.user_id` lưu Id của PROFILE, còn code tra theo Id của TRAVELER
- **Phát hiện khi làm**: TASK-14 (2026-09-24)
- **File**: `ApplicationDbContext` (`HasMany(x => x.Stamps).WithOne(s => s.Profile).HasForeignKey(s => s.UserId)` ⇒ FK tới `user_gamification_profiles.id`); nơi tra theo traveler id: `GamificationProfileRepository.GetStampAsync/GetStampsInRegionAsync`, `GamificationController` (4 truy vấn: claim-doll, status bonus map, all-checkpoints `isVisited`, nearby), `AuthController.MigrateAnonymousDataAsync` (còn GÁN `UserId = travelerId` ⇒ vi phạm FK)
- **Mức độ**: 🔴 CRITICAL
- **Bằng chứng DB dev**: 11/11 tem có `user_id` = profile.id, 0/11 = traveler.id. `xp_transactions` cũng FK tới profile.id.
- **Hệ quả**: không bao giờ tìm thấy tem cũ theo traveler ⇒ "đã ghé" luôn false, thưởng doll hồi tố không bao giờ chạy, lần ghé lại được coi là lần đầu (chỉ index unique chặn), chuyển dữ liệu ẩn danh → tài khoản hỏng.
- **Đề xuất (A — khuyên dùng)**: đổi quan hệ sang khoá thay thế `HasPrincipalKey(p => p.UserId)` để `user_stamps.user_id` / `xp_transactions.user_id` = traveler id, khớp với mọi chỗ code đang giả định; migration đổi FK + chuyển dữ liệu (map profile.id → profile.user_id). **(B)**: giữ FK tới profile.id, sửa mọi truy vấn để join qua profile — nhiều chỗ sửa hơn, dễ sót.
- **Trạng thái**: ✅ đã xử lý ở TASK-14b theo phương án A (người dùng chọn) — commit af5a4e0, migration `20260924102726_GamificationChildrenReferenceTravelerId` (đổi FK sang `user_gamification_profiles.user_id` + chuyển dữ liệu 2 chiều). `MigrateAnonymousDataAsync` giờ chạy thật ⇒ bổ sung tạo profile đích nếu thiếu + tăng `stamps_unlocked`.

### F-027 — Hai bộ DTO trùng tên trong Application
- **Phát hiện khi làm**: TASK-14 (2026-09-24)
- **File**: `Application/DTOs/**` và `Application/Interfaces/Services/*.cs` cùng định nghĩa `XpAwardResult`, `StampUnlockResult`, `GamificationStatus`, `GamificationCheckinResult`, `TokenValidationResult`, …
- **Mức độ**: 🟡 MEDIUM — `using` cả hai namespace là CS0104; dễ dùng nhầm bản không được interface dùng.
- **Đề xuất**: xoá bản trùng (giữ một nơi), TASK dọn dẹp riêng.
- **Trạng thái**: 🆕

### F-028 — Test `CreateVersion7_ProducesTimeOrderedGuids` trong TASK-15 có logic Sleep sai
- **Phát hiện khi làm**: TASK-15 (2026-09-26)
- **File**: `backend/Domain.Tests/Entities/UuidV7Tests.cs`
- **Mức độ**: 🟡 MEDIUM (lỗi kế hoạch TASK)
- **Mô tả**: Test trong TASK-15 mục 6.2 dùng `if (i % 50 == 0) Thread.Sleep(2)` — chỉ sleep mỗi 50 lần lặp. UUIDv7 có timestamp 48 bit ms + 74 bit random bên trong. Trong cùng 1 ms, các GUID có cùng timestamp → random bits chi phối sort order, không theo creation order → test fail với `Assert.Equal(ids, sorted)`.
- **Đã xử lý**: sửa `if (i % 50 == 0) Thread.Sleep(2)` → `if (i > 0) Thread.Sleep(1)` để mỗi GUID có timestamp ms riêng → 3/3 test pass.
- **Trạng thái**: ✅ đã xử lý — đề xuất cập nhật TASK-15 mục 6.2 để tránh copy lại

### F-029 — 6 test HanoiKnowledgeServiceTests mới thêm (sau baseline) cần DB đang không chạy
- **Phát hiện khi làm**: TASK-15 (2026-09-26)
- **File**: `backend/Application.Tests/Services/HanoiKnowledgeServiceTests.cs`
- **Mức độ**: 🟡 MEDIUM (môi trường, không phải regression code)
- **Mô tả**: Sau baseline (Application.Tests 18 test), 17 test mới được thêm (nay 35). Trong đó 6 test HanoiKnowledge fail vì `Npgsql.NpgsqlConnector.ConnectAsync` không kết nối được PostgreSQL — Docker Desktop không chạy. Không liên quan đến thay đổi code TASK-15.
- **Cần làm thủ công**: `docker compose up -d db`, chờ container healthy, rerun test. Cũng cần áp schema mới (`text` thay vì `varchar`) — đó là việc của TASK-16.
- **Trạng thái**: ✅ đã xử lý ở TASK-17 (commit a71cfeb) — test dùng container Testcontainers riêng, không cần DB dev

### F-030 — DB hiện có 3,621 traveler đã đăng ký + 18 checkin + 5 doll claimed; không thể squash migration
- **Phát hiện khi làm**: TASK-16 Bước 3.0 safety check (2026-09-26)
- **Mức độ**: 🔴 CRITICAL — chặn TASK-16
- **Mô tả**:
  - `SELECT count(*) FROM travelers WHERE NOT "IsAnonymous"` → **3,621**
  - `SELECT count(*) FROM checkin_records` → **18**
  - `SELECT count(*) FROM doll_tokens WHERE "UserId" IS NOT NULL` → **5**
- **Vấn đề**: TASK-16 Bước 3.0 nói rõ "nếu có bất kỳ dữ liệu người dùng thật → DỪNG". Seeder chỉ tạo 1 traveler (dev). 3,621 user là con số lớn bất thường.
- **Có thể từ**:
  1. `loadtest.js` ở root repo (sinh nhiều user qua API để stress test)
  2. Test thủ công nhiều phiên của team dev
  3. Dữ liệu staging từ một môi trường ngoài dev
- **Hệ quả nếu cứ làm TASK-16**: `docker compose down -v` xoá sạch volume → mất 3,621 user + 18 checkin + 5 doll claim.
- **Đề xuất**:
  - (a) Xác nhận nguồn gốc dữ liệu. Nếu từ `loadtest.js` hoặc test thủ công → xoá được, tiếp tục TASK-16.
  - (b) Nếu dữ liệu thật → KHÔNG được squash. Phương án thay thế: dùng `dotnet ef migrations add RegenerateSchema` rồi xoá thủ công, không `docker compose down -v`. Hoặc dừng TASK-16 cho tới khi có data retention plan.
- **Trạng thái**: 👀 đã báo người dùng

### F-031 — Testcontainers 4.1.0 kéo theo SSH.NET 2024.1.0 có lỗ hổng HIGH (NU1903)
- **Phát hiện khi làm**: TASK-17 (2026-09-27)
- **File**: `backend/Application.Tests/Application.Tests.csproj`, `backend/WebApi.IntegrationTests/WebApi.IntegrationTests.csproj` (từ TASK-19; warning 5 → 9) — phụ thuộc bắc cầu qua Testcontainers → Docker.DotNet
- **Mức độ**: 🟢 LOW — chỉ nằm trong project test, không vào bản build WebApi; build tăng 1 → 5 warning (2 advisory × restore/build)
- **Đề xuất**: nâng Testcontainers.PostgreSql lên bản mới (TASK ghim 4.1.0 nên cần người dùng duyệt) hoặc thêm PackageReference trực tiếp SSH.NET bản đã vá.
- **Trạng thái**: ✅ đã xử lý — ghim trực tiếp `SSH.NET` 2026.0.0 (bản đầu tiên không còn advisory; 2025.1.0 trở xuống vẫn dính, 2025.2.0 không tồn tại) ở 2 project test. Testcontainers vẫn chạy (86/86); build về 1 warning (MSB3277 có từ trước).

### F-032 — Đăng ký email/mật khẩu TỰ ĐÁNH DẤU đã xác minh (bypass còn sót)
- **Phát hiện khi làm**: TASK-19 (2026-09-27)
- **File**: `backend/Domain/Entities/PassportAccount.cs` dòng ~59 — `IsEmailVerified = true, // Tạm thời bypass xác thực email để test`
- **Mức độ**: 🟠 HIGH (trước khi deploy thật)
- **Mô tả**: Mọi tài khoản email/mật khẩu được coi là đã xác minh ngay khi tạo ⇒ ai cũng đăng ký được bằng email của người khác; email xác minh vẫn được gửi nhưng link luôn trả 400 "Invalid or expired verification token" (vì `VerifyEmail` từ chối tài khoản đã xác minh) — người dùng thật sẽ thấy lỗi.
- **Đề xuất**: bỏ dòng bypass (mặc định `false`), hoặc bật có điều kiện qua cấu hình chỉ cho môi trường dev. Integration test đã viết sẵn nhánh xác minh thật, sẽ tự chạy khi bỏ bypass.
- **Trạng thái**: ✅ đã xử lý (người dùng: "xử lý hết") — bỏ bypass; integration test `Login_IsRejected_UntilEmailIsVerified` + luồng verify thật trong `RegisterVerifiedAsync`. Tài khoản cũ trong DB giữ nguyên trạng thái; dev@vitale.vn seed bằng SQL, đã xác minh sẵn.

### F-033 — Tài khoản dev (mật khẩu công khai) được seed ở CẢ production
- **Phát hiện khi làm**: F-032 (2026-09-27)
- **File**: `backend/Infrastructure/Persistence/DatabaseSeeder.cs` — `SeedDevUserAsync` gọi vô điều kiện ("Tạm thời seed tài khoản dev@vitale.vn ở cả môi trường thật để bạn test"); tham số `isDevelopment` không được dùng
- **Mức độ**: 🔴 CRITICAL khi deploy — email + mật khẩu `DevPass123!` nằm trong repo PUBLIC ⇒ ai cũng đăng nhập được tài khoản này trên bản production
- **Đề xuất**: chỉ gọi `SeedDevUserAsync` khi `isDevelopment`; trên production xoá hoặc đổi mật khẩu tài khoản đã seed.
- **Trạng thái**: 🗑️ giữ có chủ đích — người dùng xác nhận dùng để DEMO (2026-09-27), yêu cầu tài khoản phải có sẵn búp bê. Đã khoá yêu cầu bằng `DemoAccountTests` + probe `app-smoke demo` (đăng nhập 200, ownedDolls=1). Nhắc lại: mật khẩu công khai ⇒ cân nhắc đổi mật khẩu khi hết giai đoạn demo.

### F-034 — Mật khẩu 73–128 byte vẫn bị BCrypt cắt âm thầm
- **Phát hiện khi làm**: TASK-21 (2026-09-27)
- **File**: `backend/WebApi/Validators/PasswordRules.cs` (`MaxLength = 128` ký tự), `JwtAuthService.HashPassword` (BCrypt)
- **Mức độ**: 🟢 LOW
- **Mô tả**: TASK-21 cho rằng giới hạn 128 ký tự ngăn việc bị cắt, nhưng BCrypt chỉ dùng 72 byte đầu ⇒ mọi mật khẩu dài hơn 72 byte UTF-8 (≈ 72 ký tự ASCII, ít hơn nhiều với chữ Việt có dấu 2–3 byte) vẫn bị cắt; phần sau vị trí 72 không có tác dụng. Test `BCrypt_IgnoresBytesAfter72` chứng minh. Không nguy hiểm ngay (72 byte đầu vẫn đủ mạnh) nhưng trái kỳ vọng người dùng.
- **Đề xuất**: (a) chặn theo **byte** ≤ 72 (đơn giản, nhưng passphrase tiếng Việt dài sẽ bị từ chối), hoặc (b) băm trước bằng SHA-256/HMAC rồi mới BCrypt (`BCrypt.EnhancedHashPassword`) — cần migrate hash cũ khi người dùng đăng nhập lại.
- **Trạng thái**: ✅ đã xử lý (người dùng: "mã hoá kiểu nào chuẩn thì làm") — chuyển sang **Argon2id** (OWASP: m=19 MiB, t=2, p=1, định dạng PHC) qua `PasswordHasher`; hash BCrypt cũ vẫn đăng nhập được và tự nâng cấp ở lần đăng nhập thành công (tài khoản người dùng + admin). DB dev: dev@vitale.vn đã thành `$argon2id$`.

### F-035 — Mọi QR búp bê tạo TRƯỚC TASK-22 được ký bằng secret CÔNG KHAI
- **Phát hiện khi làm**: TASK-22 (2026-09-27)
- **Mô tả**: `appsettings.json` (repo public) đứng trước biến môi trường ⇒ ở MỌI môi trường (dev và bản deploy), token đều được ký bằng `CHANGE-ME-IN-PRODUCTION-…`. Sau TASK-22 app dùng `DOLL_TOKEN_HMAC_SECRET` thật ⇒ các token cũ sẽ báo "signature is invalid". Token cũ vốn giả mạo được (secret công khai) nên KHÔNG nên hỗ trợ "legacy secret".
- **Việc cần làm**: dev — sinh lại token qua trang admin. Bản deploy — kiểm tra `SELECT count(*) FROM doll_tokens;`; nếu đã in QR thật thì phải in lại. Đặt `DOLL_TOKEN_HMAC_SECRET` (≥ 32 ký tự ngẫu nhiên) trên server TRƯỚC khi deploy, nếu không app sẽ không khởi động (đúng thiết kế fail-closed).
- **Trạng thái**: ✅ người dùng đã đổi `DOLL_TOKEN_HMAC_SECRET` (2026-09-27); app khởi động OK với secret mới. DB dev chỉ có token `VID-DEV` của tài khoản demo (không qua HMAC) ⇒ không QR nào hỏng. Nhớ đặt biến này trên server trước khi deploy.

### F-036 — `npm run lint` hỏng (next lint đã bị gỡ ở Next 16) + 86 lỗi eslint tồn đọng
- **Phát hiện khi làm**: TASK-23 (2026-09-27)
- **File**: `frontend/package.json` script `lint`; toàn bộ `frontend/src`
- **Mức độ**: 🟡 MEDIUM
- **Mô tả**: `next lint` không còn trong Next 16 ⇒ lệnh lint báo "Invalid project directory …\lint" và KHÔNG kiểm tra gì. Sau khi sửa script thành `eslint`: 163 vấn đề (86 lỗi, 77 cảnh báo) — `any`, import thừa, setState trong effect, `<img>`… đều có từ trước, không thuộc dòng do các TASK sửa.
- **Đã làm**: script `lint` → `eslint` (commit riêng). Chưa sửa 86 lỗi — nên là một TASK dọn dẹp riêng (một số như "setState trong effect" cần xem lại logic, không sửa máy móc được).
- **Trạng thái**: ✅ đã xử lý — 86 → **0 lỗi** eslint (75 cảnh báo còn lại: biến thừa, `<img>`, exhaustive-deps — không chặn). 49 `any` → kiểu thật (lộ ra 2 chỗ lệch kiểu, đã sửa); 3 lỗi thật: stale closure listener `map-modal-checkin` (PassportView), hydration mismatch nút Google (Date.now lúc render), `mapEmbedUrl` là state dẫn xuất; 24 `set-state-in-effect` hợp lệ (fetch khi mount / đọc dữ liệu chỉ có trên trình duyệt) được tắt TẠI CHỖ kèm lý do — luật vẫn bật cho code mới.

### F-037 — Thiếu cấu hình R2 ⇒ TOÀN BỘ trang admin trả 500 (kể cả đăng nhập)
- **Phát hiện khi làm**: F-034 (2026-09-27)
- **File**: `backend/Infrastructure/Services/R2StorageService.cs` (constructor tạo `BasicAWSCredentials` với key rỗng ⇒ ném lỗi), `AdminController` inject `IStorageService`
- **Mức độ**: 🟡 MEDIUM
- **Mô tả**: môi trường không có `CLOUDFLARE_R2_ACCESS_KEY/SECRET_KEY` (CI, máy dev mới, server quên cấu hình) ⇒ không tạo được AdminController ⇒ `/api/v1/admin/login` và mọi endpoint admin đều 500.
- **Đề xuất**: tạo S3 client lười (lần upload đầu) và trả lỗi rõ ràng "R2 chưa cấu hình" chỉ ở endpoint upload. Test hiện đặt giá trị giả trong `ViTaleApiFactory`.
- **Trạng thái**: 👀 đã báo người dùng

### F-038 — Admin mặc định `admin` / `123456` seed ở mọi môi trường (repo công khai)
- **Phát hiện khi làm**: F-034 (2026-09-27)
- **File**: `backend/Infrastructure/Persistence/DatabaseSeeder.cs` — `SeedAdminUserAsync` (chạy khi bảng admin_users rỗng, không phân biệt môi trường)
- **Mức độ**: 🔴 CRITICAL khi deploy — ai đọc repo cũng đăng nhập được trang quản trị (tạo token búp bê, sửa sản phẩm…)
- **Đề xuất**: chỉ seed ở Development; production lấy username/mật khẩu admin từ biến môi trường (ví dụ `ADMIN_INITIAL_PASSWORD`, bắt buộc ≥ chính sách mật khẩu), hoặc đổi mật khẩu ngay sau lần deploy đầu.
- **Trạng thái**: 👀 đã báo người dùng — cần quyết định

### F-039 — Tự làm mới phiên (auto-refresh) KHÔNG BAO GIỜ chạy ⇒ khách bị đăng xuất sau 15 phút
- **Phát hiện khi làm**: kiểm tra lại TASK-00…11 bằng chạy thật (2026-09-28)
- **Hiện tượng**: cookie `vitale_jwt` hết hạn cùng access token (15 phút) ⇒ trình duyệt tự xoá cookie. Khi đó `GET /auth/profile`
  KHÔNG trả 401 mà trả **200 hồ sơ khách** (`isRegistered:false, fullName:"Khách"`, dựa vào `vitale_session`).
  `lib/api.ts` + `AuthContext.tsx` chỉ gọi `/auth/refresh` khi gặp 401 ⇒ không bao giờ refresh ⇒ người dùng thấy mình bị đăng xuất
  dù `vitale_refresh_token` (30 ngày) còn hạn. Đã tái hiện bằng Playwright: xoá `vitale_jwt` → 0 request refresh, màn Profile mất email.
- **File**: `frontend/src/context/AuthContext.tsx` (`refreshProfile`), `backend/WebApi/Controllers/AuthController.cs` (`GetProfile`, dòng ~603–624)
- **Mức độ**: 🟠 HIGH — TASK-07 mục 6 bước 5 không đạt trong thực tế.
- **Đề xuất (chọn 1)**: (a) frontend: nếu profile trả `isRegistered:false` thì gọi `refreshSession()` đúng 1 lần rồi đọc lại profile
  (refresh không có cookie ⇒ 401 vô hại); (b) backend: trả header/field cho biết "có refresh token" để frontend chỉ refresh khi cần.
  Khuyến nghị (a) — ít đụng chạm, dùng lại `refreshInFlight`.
- **Trạng thái**: 👀 đã báo người dùng — chờ quyết định

### F-040 — Biến OAuth rỗng làm MỌI request trả 500 (kể cả /health)
- **Phát hiện khi làm**: kiểm tra TASK-11 bằng `docker compose up` (2026-09-28)
- **Hiện tượng**: `docker-compose.yml` truyền `OAUTH_GOOGLE_CLIENT_ID: ${OAUTH_GOOGLE_CLIENT_ID}` ⇒ thiếu trong `.env` thì container nhận chuỗi RỖNG.
  `Program.cs` dòng ~390/405 dùng `?? "dummy"` — không bắt chuỗi rỗng ⇒ `OAuthOptions.Validate()` ném `ClientId cannot be empty`
  ở request đầu tiên ⇒ `/health` và mọi API trả 500, healthcheck container báo unhealthy.
- **Mức độ**: 🟡 MEDIUM (máy chủ dự án có đủ key nên chưa lộ; máy mới / người mới clone sẽ gặp ngay)
- **Đề xuất**: dùng `string.IsNullOrWhiteSpace(x) ? "dummy" : x` (hoặc chỉ `AddGoogle/AddFacebook` khi có key). Áp dụng cho cả 4 biến OAuth.
- **Trạng thái**: 👀 đã báo người dùng — chờ quyết định

### F-041 — Lệnh kiểm chứng TASK-10 `docker run --rm vitale-api:verify id` không in uid
- **Hiện tượng**: image có `ENTRYPOINT ["dotnet","WebApi.dll"]` ⇒ `id` bị coi là tham số, app khởi động và dừng vì thiếu env.
  Lệnh đúng: `docker run --rm --entrypoint id vitale-api:verify` (kết quả thật: `uid=1001(appuser)` ✅).
- **Mức độ**: 🟢 LOW (chỉ tài liệu)
- **Trạng thái**: ghi nhận

### F-042 — Plan 1 (Freemium chat quota + premium subscription) review findings, deferred to Plan 2/3
- **Phát hiện khi làm**: Final code review của Plan 1 (post-20-task implementation review, fresh subagent).
- **Date**: 2026-10-07
- **Mức độ**: 🟠 tổng hợp — 4 impact nhỏ, không chặn mục tiêu ban đầu (freemium quota + premium state machine đã chạy được).

**F-042a — `QuotaService.ConsumeAsync` không retry `DbUpdateConcurrencyException`** 🟠 Important
- File: `backend/Application/Services/QuotaService.cs:80-89`
- Issue: 2 concurrent `ConsumeAsync` calls (e.g. 5 browser tabs at 49/50) → 1 throws `DbUpdateConcurrencyException` → quota không increment + response 500. Spec yêu cầu "retry 1 lần với fresh read".
- Fix: wrap read–increment–save in retry loop (max 3) catching `DbUpdateConcurrencyException`, re-fetch via `GetOrCreateAsync` between attempts.
- Trạng thái: 🆕 (defer to Plan 2 hoặc follow-up)

**F-042b — Migration thiếu `CHECK (daily_count >= 0)` + partial indexes `WHERE status='active'`** 🟡 Medium
- File: `backend/Infrastructure/Migrations/20261007011015_AddChatQuotaAndSubscription.cs`
- Issue: spec lines 137, 184–191 yêu cầu CHECK constraint và 2 partial indexes; chỉ có 2 non-partial indexes. Defensive invariant + partial index sẽ giúp background expiration sweep ở scale lớn.
- Fix: thêm CHECK constraint trong migration sau (không sửa migration đã tạo — DB có thể đã apply).
- Trạng thái: 🆕 (defer)

**F-042c — SSE `done` event hardcode `isPremium`/`isRegistered`/`isAnonymous` = false** 🟠 Important (UI bug)
- File: `frontend/src/context/ChatContext.tsx:255-266`
- Issue: SSE payload chỉ có `{used, limit, remaining, windowResetsAt}`. Frontend set 3 boolean fields về false. Sau câu đầu tiên:
  - Premium user mất badge "Premium"
  - Anonymous user exhausted quota vẫn thấy button "Nâng cấp Premium" (server nói `isPremiumEligible: false`)
- Fix (option a): extend backend `done` payload với full QuotaStatus fields.
- Fix (option b): trong ChatContext, sau SSE done event với quota delta, gọi `getQuotaStatus()` để fetch full state. Cách (b) đơn giản hơn — dùng lại hook `useQuotaStatus()`.
- Trạng thái: 🆕 (defer)

**F-042d — `QuotaService.CheckAsync` dùng heuristic `UpdatedAt == now` để detect window reset** 🟡 Medium (code smell)
- File: `backend/Application/Services/QuotaService.cs:77`
- Issue: heuristic fragile, future task có thể touch `UpdatedAt` mà không reset → save bị miss. Cũng save thừa khi row vừa tạo.
- Fix: `EnsureWindow` return `bool` thay vì để caller detect.
- Trạng thái: 🆕 (defer)
