# FINDINGS — v4 (agent ghi khi phát hiện vấn đề NGOÀI phạm vi task đang làm; KHÔNG tự sửa)

## Mẫu
```markdown
### V4-NNN — <tiêu đề ngắn>
- **Phát hiện khi làm**: TASK-V4-xx
- **File / dòng**: path/to/file:123
- **Mức độ**: 🔴 / 🟠 / 🟡 / 🟢
- **Mô tả**: <chuyện gì sai, bằng chứng (lệnh + output)>
- **Vì sao không sửa ngay**: <ngoài phạm vi / cần quyết định>
- **Đề xuất**: <nên làm gì>
- **Trạng thái**: 🆕 mới / 👀 đã báo / ✅ đã xử lý ở TASK-V4-xx / 🗑️ bỏ qua
```

Riêng thanh toán: mỗi chỗ **[SANDBOX]** trong `10-THANH-TOAN-PREMIUM.md` sau khi thử thật ghi 1 mục ở đây (vị trí thật của trường, mã lỗi thật).

## Danh sách

### V4-001 — Cổng thử nghiệm thanh toán cần địa chỉ công khai
- **Phát hiện khi làm**: lập kế hoạch (15/10)
- **File / dòng**: `docs/v4/TASK-V4-14…`, `TASK-V4-15…`
- **Mức độ**: 🟡
- **Mô tả**: webhook PayPal sandbox và SePay Test mode chỉ gửi tới URL công khai ⇒ muốn thử trọn luồng phải chạy trên production. Đề xuất biến `PAYMENTS_TEST_EMAILS` (G1) để chỉ chủ dự án thấy nút mua trong lúc thử.
- **Vì sao không sửa ngay**: cần chủ dự án duyệt G1.
- **Đề xuất**: duyệt G1; nếu không, chọn cách khác (vd 1 Cloud Run service thử riêng).
- **Trạng thái**: ✅ đã xử lý (20/10): dùng G1 (`PAYMENTS_TEST_EMAILS`) để thử sandbox + live trên production; gỡ biến khi mở bán (rev `vitale-api-00028-75f`).

### V4-002 — Xoá `nangtam.glb` và `new-bg-texture.svg` cũ sau 30 ngày
- **Phát hiện khi làm**: lập kế hoạch V4-12
- **File / dòng**: `frontend/public/models/nangtam.glb`, `frontend/public/images/new-bg-texture.svg`
- **Mức độ**: 🟢
- **Mô tả**: V4-12 giữ 2 file cũ để người đang có trang cũ trong bộ nhớ đệm không lỗi.
- **Đề xuất**: ≥ 30 ngày sau khi V4-12 lên production, 1 commit nhỏ xoá 2 file.
- **Trạng thái**: ⏳ chờ ngày: V4-12 lên production 17/10 ⇒ xoá từ **16/11/2026** (lệnh «xoá file cũ V4-002»).

### V4-003 — `/auth/link-account` không tồn tại; trang `auth/facebook/callback` là code chết
- **Phát hiện khi làm**: TASK-V4-02
- **File / dòng**: `frontend/src/app/auth/facebook/callback/page.tsx:39`, `frontend/src/lib/api.ts:84`, `backend/WebApi/Program.cs:332` (chỉ còn luật rate limit)
- **Mức độ**: 🟢
- **Mô tả**: `grep -rn "link-account" backend --include=*.cs` chỉ ra dòng rate limit — không controller nào có route này. Nút Facebook dùng `/auth/login/Facebook` (luồng server), nên trang `auth/facebook/callback` (luồng implicit, gọi `authApi.linkAccount`) không ai tới. `01-CONTRACTS` mục B và V4-24 (L1) vẫn nhắc `/auth/link-account`.
- **Vì sao không sửa ngay**: ngoài phạm vi V4-02.
- **Đề xuất**: V4-24 xoá trang `auth/facebook/callback`, `authApi.linkAccount`, dòng rate limit; bỏ `/auth/link-account` khỏi L1.
- **Trạng thái**: ✅ đã xử lý ở TASK-V4-24 (phần L1: xoá trang, `authApi.linkAccount`, luật rate limit)

### V4-004 — Thông báo hết lượt ghi cứng "50 câu" cho chủ búp bê, mặc định thật là 30
- **Phát hiện khi làm**: TASK-V4-04
- **File / dòng**: `frontend/src/lib/locales/vi.ts:843` (`scanBody`), câu tương ứng ở `en.ts`; chú thích `QuotaExhaustedModal.tsx:19`, `Canvas.tsx:204` còn ghi "5 câu"
- **Mức độ**: 🟡
- **Mô tả**: `CHAT_PREMIUM_DAILY_LIMIT` mặc định 30 (`ChatQuotaService.cs`), nhưng modal hết lượt hứa "Mỗi búp bê ViTale mở 50 câu mỗi ngày". V4-04 đổi tài khoản thường thành 3 câu (chủ dự án chốt 15/10) — chú thích FE vẫn ghi 5.
- **Vì sao không sửa ngay**: ngoài phạm vi V4-04; số Premium nên lấy từ API (`premiumDailyLimit`, D14 ở V4-15/V4-18).
- **Đề xuất**: V4-18 thay số cứng bằng `{premiumLimit}` từ API; sửa 2 chú thích.
- **Trạng thái**: ✅ đã xử lý ở `21aab88` (16/10): `/chat/quota` trả `premiumLimit`; câu dùng `{premiumLimit}`; thiếu số (backend cũ lúc deploy) ⇒ câu chung; sửa 2 chú thích.

### V4-005 — Playwright WebKit / Mobile Safari: click trên màn Nàng Tấm treo 15 giây
- **Phát hiện khi làm**: TASK-V4-05
- **File / dòng**: `frontend/e2e/chat-guest.spec.ts` (mọi test có `click` trên `/vi`)
- **Mức độ**: 🟡
- **Mô tả**: `npx playwright test e2e/chat-guest.spec.ts --workers=1`: chromium, firefox, Mobile Chrome PASS; webkit + Mobile Safari fail ở `locator.click` ("element is visible, enabled and stable" rồi timeout) — kể cả test chip demo cũ. Chạy lại test chip trên code HEAD (trước V4-05) cũng fail y hệt ⇒ có từ trước. Nghi do khung 3D (WebGL) chạy liên tục làm WebKit không xác nhận được cú click. Chạy song song 5 trình duyệt còn bị `page.goto` timeout (dev server biên dịch chậm).
- **Vì sao không sửa ngay**: ngoài phạm vi; không phải lỗi của luồng câu chờ.
- **Đề xuất**: thử `click({ force: true })` / tắt animation 3D khi `navigator.webdriver`; chạy E2E với `--workers=1` hoặc tăng timeout `goto`. Thử tay trên iPhone Safari thật (mục 6 của V4-05) vẫn bắt buộc.
- **Trạng thái**: ✅ đã xử lý (20/10) — 3 nguyên nhân:
  1. WebKit headless trên Windows dựng 3D bằng GL phần mềm ⇒ `requestAnimationFrame` rất chậm ⇒ bước chờ "stable" của `click` không xong (trang trống thì click bình thường). Spec dùng `force` **chỉ với WebKit** (nút đã được kiểm hiện/bật ngay trước).
  2. **Lỗi thật trên Safari (iPhone/Mac):** Safari chỉ cho phát tiếng trên phần tử audio đã `play()` trong một cú chạm; giọng đọc tạo `new Audio()` mỗi câu sau khi stream/TTS về ⇒ bị chặn hết ⇒ không có giọng, chữ hiện ngay. Sửa `lib/tts.ts`: dùng chung 1 phần tử, mở khoá bằng đoạn im lặng ở cú chạm/phím đầu tiên. Test `tts.test.ts` + e2e WebKit (chữ chạy theo giọng) PASS.
  3. Gõ ngay khi trang vừa tải (trước khi quota khách về) ⇒ ô nhập bị dựng lại, Enter rơi vào ô trống. Test đợi chip demo hiện (như test 1) rồi mới gõ.
  - `chat-guest.spec.ts` × 5 trình duyệt (chromium, firefox, webkit, Mobile Chrome, Mobile Safari): 15/15 PASS. Vẫn nên thử tay 1 lần trên iPhone thật (giọng đọc).

### V4-006 — Cột `travelers."IsAnonymous"` không theo quy ước snake_case
- **Phát hiện khi làm**: TASK-V4-06
- **File / dòng**: `backend/Infrastructure/Persistence/ApplicationDbContext.cs` (khối `travelers`, thiếu `HasColumnName` cho `IsAnonymous`)
- **Mức độ**: 🟢
- **Mô tả**: `information_schema.columns` của `travelers`: `id, anonymous_id, linked_account_id, preferences, "IsAnonymous", created_at, active_doll_id`. Plan (V4-02 bước 1c, V4-06 bước 5) viết `is_anonymous` ⇒ SQL thô lỗi `42703`. V4-06 dùng `t."IsAnonymous"`; V4-02 dùng EF `ExecuteUpdate` nên không bị.
- **Vì sao không sửa ngay**: đổi tên cột cần migration (đụng production).
- **Đề xuất**: gộp vào 1 task có migration sau này (`HasColumnName("is_anonymous")` + `RenameColumn`), sửa mọi SQL thô cùng lúc; hoặc giữ nguyên và sửa plan.
- **Trạng thái**: 🗑️ bỏ qua (20/10): chỉ là tên cột, không lỗi chức năng. Đổi tên trên production làm mọi bản Cloud Run cũ (đường lùi khi sự cố) hỏng ngay vì còn đọc `"IsAnonymous"`, và có vài giây bản cũ lỗi trong lúc chuyển bản. Giữ nguyên; L-015 đã bắt buộc đối chiếu tên cột thật trước khi viết SQL thô.

### V4-007 — Model Nàng Tấm trên production có thể tải từ R2, không phải `/models/...`
- **Phát hiện khi làm**: TASK-V4-12
- **File / dòng**: `frontend/src/lib/defaultModel.ts`, `docs/v3/PROGRESS.md:460` (V3-05 hướng dẫn đặt `NEXT_PUBLIC_DEFAULT_MODEL_URL` = URL R2), `backend/Infrastructure/Persistence/DatabaseSeeder.cs:243`
- **Mức độ**: 🟡
- **Mô tả**: agent không đọc được biến build thật. Nếu `NEXT_PUBLIC_DEFAULT_MODEL_URL` (hoặc model của búp bê trong DB) trỏ R2 thì đổi dự phòng `/models/nangtam.v2.glb` không có tác dụng trên production.
- **Vì sao không sửa ngay**: cần thao tác ở admin / Cloudflare (chủ dự án).
- **Đề xuất**: mở vitale.com.vn → F12 → Network → lọc `glb`. Nếu URL là R2: admin → Model 3D → upload `frontend/public/models/nangtam.v2.glb` → gắn búp bê Nàng Tấm → đổi `NEXT_PUBLIC_DEFAULT_MODEL_URL` sang URL R2 mới (tên file mới, vì cache 30 ngày) → deploy lại FE.
- **Trạng thái**: ✅ đã kiểm (20/10): bundle JS đang chạy trên vitale.com.vn (build `fae7152`) chỉ chứa `/models/nangtam.v2.glb` ⇒ model mặc định (khách, tài khoản chưa có búp bê) đúng bản mới. Model của búp bê đã quét QR lấy từ Model 3D trong admin — đổi ở đó nếu muốn bản mới cho chủ búp bê.

### V4-008 — Có giới hạn số thư "Quên mật khẩu" theo địa chỉ nhận không?
- **Phát hiện khi làm**: TASK-V4-13
- **File / dòng**: `backend/WebApi/Controllers/AuthController.cs` (`ForgotPassword`)
- **Mức độ**: 🟢
- **Mô tả**: V4-13 chỉ đếm đăng ký / gửi lại xác minh / xác nhận phiếu. `forgot-password` gửi tới tài khoản đã có (không chứa chữ người nhập), giới hạn IP 5 lần/10 phút — đổi IP vẫn gửi được nhiều thư đặt lại mật khẩu tới 1 địa chỉ.
- **Vì sao không sửa ngay**: plan ghi rõ "không đếm"; cần chủ dự án quyết.
- **Đề xuất**: nếu muốn, thêm `throttle.TryAcquireAsync(account.Email)` trước `GeneratePasswordResetToken()` (1 dòng, cùng cách `ResendVerification`).
- **Trạng thái**: ✅ đã xử lý (20/10): `ForgotPassword` đếm chung `EmailRecipientThrottle` (3 thư/địa chỉ/24 giờ); hết lượt ⇒ trả như đã gửi, giữ token cũ. Test `EmailThrottleTests.ForgotPassword_FourTimes_SendsThree_BlockedKeepsToken`.

### V4-009 — PayPal: các chỗ [SANDBOX] chưa kiểm thật
- **Phát hiện khi làm**: TASK-V4-15
- **File / dòng**: `backend/Infrastructure/Services/Payments/PayPalModels.cs` (`PayPalOrderView.Parse`), `PaymentService.FindOrderForCaptureAsync`, `PaymentService.HandlePayPalEventAsync`
- **Mức độ**: 🟡
- **Mô tả**: code theo đặc tả + dự phòng, test bằng PayPal giả. Chưa kiểm trên sandbox: (1) `custom_id` nằm ở capture hay purchase unit; (2) webhook `PAYMENT.CAPTURE.COMPLETED` có `custom_id` không (thiếu ⇒ khớp qua id capture / `supplementary_data.related_ids.order_id`); (3) `PAYMENT.CAPTURE.REFUNDED` tìm đơn qua link `rel=up` tới capture; (4) `PAYMENT.CAPTURE.REVERSED` — `resource.id` là id capture hay id khác; (5) tên trường lỗi khi capture 409/422 (code không dựa vào, luôn GET lại order).
- **Vì sao không sửa ngay**: cần tài khoản sandbox + webhook công khai (chủ dự án, V4-15 mục 7).
- **Đề xuất**: chạy 4 kịch bản sandbox ở V4-15 mục 7, gửi `event_type` + `payload` (đã che email) ⇒ agent chốt từng chỗ.
- **Trạng thái**: 🟡 một phần (sandbox 20/10, rev `00024`–`00026`): (1) capture trả về ⇒ đơn paid đúng tiền (`VTLKRXZ38WF`, `VTLE9BUD8KV`); (2) đóng tab sau khi duyệt ⇒ đơn paid chỉ nhờ webhook (`VTLUMBUSHX9`); (3) Refund ở dashboard sandbox ⇒ webhook REFUNDED khớp đúng đơn, đơn ⇒ `refunded`. PayPal gửi trùng 1 webhook ⇒ chặn trùng đúng (log EF 23505 là lỗi đã bắt). Còn chưa kiểm thật: (4) REVERSED, (5) lỗi capture 409/422, (6) dispute — khó dựng trên sandbox, đã có test giả lập; xem lại khi gặp ca thật.
- **Bổ sung (V4-17)**: (6) `CUSTOMER.DISPUTE.CREATED` — mã giao dịch đọc ở `resource.disputed_transactions[0].seller_transaction_id` (dự phòng `dispute_id`).

### V4-010 — Playwright chạy song song trên `next dev` nguội: 500 "Unexpected end of JSON input" ngẫu nhiên
- **Phát hiện khi làm**: TASK-V4-18
- **File / dòng**: `frontend/playwright.config.ts` (`fullyParallel: true`, `webServer: npm run dev`)
- **Mức độ**: 🟢
- **Mô tả**: khi nhiều worker cùng mở trang lần đầu, `next dev` (Turbopack) đôi khi trả 500 `SyntaxError: Unexpected end of JSON input at JSON.parse` cho trang đó ⇒ test của trang đó fail. Có cả trên code gốc (chạy `chat-lock.spec.ts` + `i18n.spec.ts` khi cất tạm thay đổi V4-18: 1–3 lỗi mỗi lượt). `premium.spec.ts` chạy `--workers=1`: 3/3 PASS.
- **Vì sao không sửa ngay**: ngoài phạm vi task (cấu hình test chung).
- **Đề xuất**: chạy e2e trên bản build (`next build` + phục vụ thư mục `out`) thay cho `next dev`, hoặc `workers: 1` khi dùng dev server.
- **Trạng thái**: ✅ đã xử lý (16/10, cùng commit V4-012): `playwright.config.ts` 1 worker khi tự dựng dev server (song song chỉ khi có `PLAYWRIGHT_BASE_URL`); `e2e/global-setup.ts` mở trước `/vi`, `/vi/discover`, `/vi/login`, `/en`, `/en/login` ⇒ test đầu không gánh thời gian biên dịch. Chạy từ `.next` trống: `anonymous` + `chat-lock` 7/7.

### V4-011 — Tên loại phiếu "Hỗ trợ tài khoản" tiếng Anh không thống nhất: form "Account help", thư "Account support"
- **Phát hiện khi làm**: TASK-V4-21
- **File / dòng**: `backend/Infrastructure/Services/SmtpEmailService.cs:101` (`["AccountSupport"] = ("Account support", …)`); `frontend/src/lib/locales/en.ts` (`accountSupport: "Account help"`, `requestType.AccountSupport`)
- **Mức độ**: 🟢
- **Mô tả**: khách tiếng Anh chọn loại phiếu "Account help" trên trang Liên hệ, nhưng thư xác nhận phiếu gọi là "Account support". Các chữ của V4-21 (điều khoản, thư biên nhận, câu trợ giúp màn QR) đã theo đúng chữ trên form ("Account help").
- **Vì sao không sửa ngay**: thư xác nhận phiếu ngoài phạm vi task.
- **Đề xuất**: đổi nhãn tiếng Anh trong `SmtpEmailService` thành "Account help" (1 dòng) hoặc ngược lại đổi form — chọn 1 tên.
- **Trạng thái**: ✅ đã xử lý ở `37c8df7` (16/10): thư dùng "Account help". Còn khác chữ (chưa đổi — chủ dự án chọn tên): `ProductQuestion` — form "Ask about a doll" / "Hỏi về sản phẩm", trang Hồ sơ "Doll question" / "Hỏi về búp bê", thư "Product question" / "Hỏi về sản phẩm"; `Order` — form "Order a doll" / "Đặt mua búp bê", Hồ sơ "Order" / "Đặt mua", thư "Order" / "Đặt hàng". ✅ 20/10: lấy chữ trên form làm chuẩn cho Hồ sơ, thư và trang admin: "Order a doll" / "Đặt mua búp bê", "Ask about a doll" / "Hỏi về sản phẩm".

### V4-012 — 7 test Playwright (chromium) fail từ trước V4: 2 test lỗi thời, 5 cần backend thật
- **Phát hiện khi làm**: TASK-V4-28
- **File / dòng**: `frontend/e2e/anonymous.spec.ts:14`, `frontend/e2e/chat-lock.spec.ts:13`, `chat-stability.spec.ts:5`, `destinations-map.spec.ts:37`, `passport-book.spec.ts:29`, `passport-book.spec.ts:57`, `showcase.spec.ts:7`
- **Mức độ**: 🟡
- **Mô tả**: `npx playwright test --project=chromium --workers=1` (lượt chạy lại) ⇒ 7 fail. Hai test dùng mock API, chạy trên frontend **trước V4** (`34e50b3`) cũng fail: `chat-lock:13` chờ dòng "Đăng nhập để trò chuyện" — chuỗi `loginToChat` không còn được dùng từ `ed42794` (12/10, khách chat thật 3 câu) ⇒ test lỗi thời; `anonymous:14` sau logout `sessionStorage['vitale:serverQuota']` vẫn là `{"mode":"owner",…}` (mock `/chat/quota` trả lại sau khi `Canvas` xoá) — cần xem là lỗi thật (cache quota sống lại sau logout) hay test. 5 test còn lại gọi backend thật (chat, bản đồ, hộ chiếu đăng nhập, sản phẩm) — máy kiểm không chạy backend.
- **Vì sao không sửa ngay**: V4-28 không sửa code; có từ trước V4.
- **Đề xuất**: cập nhật `chat-lock:13` theo giao diện khách hiện tại; điều tra `anonymous:14` (logout ⇒ ChatContext tải lại quota của phiên cũ?); cho 5 test còn lại chạy với backend thử hoặc mock để Playwright xanh làm cổng thật.
- **Trạng thái**: 🟡 một phần (16/10):
  - ✅ `chat-lock:13` viết lại theo giao diện khách hiện tại (ô nhập có khoá "Vui lòng đăng nhập…", nút gửi ⇒ `/vi/login?returnTo=`); test 2 thêm kiểm số câu từ API (V4-004).
  - ✅ `anonymous:14` không phải lỗi app: trang sau đăng xuất luôn lấy lại quota (ChatContext) mà mock cũ luôn trả "đã đăng nhập" + mode `owner` (không tồn tại). Mock giờ giống máy chủ thật (sau `/auth/logout` trả trạng thái khách); test kiểm cache quota chỉ được rỗng hoặc là quota KHÁCH — quota của tài khoản cũ không còn.
  - Cả bộ chromium (không backend): 55 PASS / 5 FAIL (đúng 5 test cần backend). Chạy 5 test đó với backend local (Development, DB dev đã áp 6 migration): `showcase` ×2, `passport-book:57`, `passport-book:77` PASS; còn 3 FAIL: `chat-stability:5` (selector `text=3D GUIDE` không bấm được), `destinations-map:37` (không có tooltip "1"), `passport-book:29` (`0/34` thay `1/34`). Chạy 3 test này trên frontend **trước V4** (`34e50b3`) với cùng backend ⇒ fail y hệt ⇒ **có từ trước V4**; test cũ không còn khớp giao diện / luồng dữ liệu trang (chưa điều tra sâu — đợt sau).
  - ✅ 20/10 xử lý nốt: `passport-book:29` thiếu mock `/gamification/all-checkpoints` (hộ chiếu đăng nhập lấy mọi điểm check-in từ đây) + popup tỉnh giờ liệt kê điểm dạng nút; `destinations-map:37` giữa tỉnh HN có ghim/nhãn đè lên ⇒ đổi `hover` sang `focus` (cùng `onEnter`); `chat-stability.spec.ts` là smoke test tự ghi "không commit" (cần backend + tài khoản dev thật) ⇒ xoá. Chạy không backend: `destinations-map` + `passport-book` + `header` 12/12 PASS.

### V4-013 — Đăng xuất không xoá mã phiên chat đang mở; "Đăng xuất mọi thiết bị" không xoá dữ liệu cục bộ
- **Phát hiện khi làm**: kiểm log production sau deploy V4 (17/10)
- **File / dòng**: `frontend/src/components/Canvas.tsx` (`onLogout`), `frontend/src/components/auth/ProfileScreen.tsx` (`onLogoutAll`), `frontend/src/context/ChatContext.tsx:176` (`vitale_chat_session_id`)
- **Mức độ**: 🟢
- **Mô tả**: log Cloud Run `vitale-api-00016-6ks` có 2 lượt `GET /api/v1/chat/sessions/{id}/messages` ⇒ 403 lúc chủ dự án thử tay (đăng xuất / đổi tài khoản). Đăng xuất chỉ xoá danh sách lịch sử `vitale_chat_sessions_v1`, còn `vitale_chat_session_id` ⇒ lần tải trang sau `ChatContext` nạp lại phiên của người trước ⇒ backend chặn (kiểm chủ phiên) ⇒ FE bỏ qua; gửi câu mới thì backend tạo phiên mới (`GetOrCreateSessionAsync`) ⇒ khách không thấy lỗi. Nút "Đăng xuất mọi thiết bị" (`ProfileScreen`) gọi thẳng `logout()` ⇒ không xoá dữ liệu cục bộ nào (lịch sử chat, mã QR chờ, cache quota, câu chờ) — trái V3-09 (máy dùng chung). Có từ trước V4.
- **Vì sao không sửa ngay**: — (nhỏ, sửa luôn)
- **Đề xuất**: 1 hàm dùng chung cho mọi nút đăng xuất.
- **Trạng thái**: ✅ đã xử lý (17/10, commit `98c41c0`): TẠO `lib/localAccountData.ts` `clearLocalAccountData()` (thêm `vitale_chat_session_id`) + test; `Canvas` `onLogout` và `ProfileScreen` `onLogoutAll` gọi hàm này. Hết phiên (401) không gọi — giữ lịch sử chat của chính người dùng. Lên web cùng lần push kế tiếp (Phần 3 của hướng dẫn deploy).

### V4-014 — Chế độ thử thanh toán (`PAYMENTS_TEST_EMAILS`) vẫn hiện nút mua cho khách chưa đăng nhập
- **Phát hiện khi làm**: chuẩn bị Phần 4 hướng dẫn deploy (bật sandbox, 20/10)
- **File / dòng**: `backend/Infrastructure/Services/Payments/PaymentService.cs` `CheckEligibilityAsync`
- **Mức độ**: 🟡
- **Mô tả**: khách chưa đăng nhập ⇒ `reason = LOGIN_REQUIRED` được trả **trước** khi kiểm danh sách email thử ⇒ `GET /payments/offer` trả `enabled: true` ⇒ trang Premium hiện "Đăng nhập để mua", nút "Nâng cấp" ở màn hết lượt (`GuestLockOverlay`) dẫn sang trang Premium thay vì Liên hệ. Khách đăng nhập xong (không thuộc danh sách) lại thấy "Sắp ra mắt" ⇒ lộ tính năng chưa bán và gây khó hiểu — trái G1 ("chỉ chủ dự án thấy nút mua trong lúc thử").
- **Vì sao không sửa ngay**: — (nhỏ, sửa luôn trước khi bật sandbox)
- **Đề xuất**: đang thử ⇒ khách chưa đăng nhập cũng nhận `DISABLED`.
- **Trạng thái**: ✅ đã xử lý (20/10, commit `691ec12`): thêm 1 điều kiện trong `CheckEligibilityAsync` + kiểm trong `PaymentCoreTests.TestEmails_OnlyListedCanBuy`. Khi bỏ `PAYMENTS_TEST_EMAILS` (mở bán) hành vi như cũ.

### V4-015 — Hoàn tiền PayPal: không thu hồi được Premium; thu hồi gói giữa chuỗi cộng dồn không làm giảm hạn
- **Phát hiện khi làm**: chủ dự án thử sandbox (20/10): mua 3 đơn (hạn tới 18/01/2027), hoàn đơn 2 ở PayPal ⇒ hạn giữ nguyên
- **File / dòng**: `backend/Infrastructure/Services/Payments/PaymentService.cs` (`CancelSubscriptionAsync`, `MarkRefundedAsync`), `backend/WebApi/Controllers/Admin/AdminPaymentsController.cs` (`Refunded`, `Orders`), `frontend/src/app/admin/payments/page.tsx`, `frontend/src/components/admin/payments/PaymentActionDialog.tsx`
- **Mức độ**: 🔴
- **Mô tả**: (1) webhook `PAYMENT.CAPTURE.REFUNDED` chuyển đơn sang `refunded` và theo plan **không** tự thu hồi (Manager quyết, mục 7 P7) — nhưng nút "Đã hoàn tiền / Thu hồi Premium" chỉ có cho đơn `paid` và API trả 409 cho đơn `refunded` ⇒ đơn hoàn qua PayPal **không bao giờ** thu hồi được. (2) Mỗi đơn là 1 gói nối đuôi gói trước; huỷ gói ở giữa không dời các gói sau ⇒ gói cuối vẫn Active tới hạn cũ (Premium tính theo `ExpiresAt > now`) ⇒ thu hồi không có tác dụng — cả với chargeback `REVERSED`.
- **Vì sao không sửa ngay**: — (sửa luôn trước khi mở bán)
- **Đề xuất**: cho thu hồi đơn `refunded` còn gói; huỷ gói ⇒ dời sớm các gói phía sau đúng phần chưa dùng.
- **Trạng thái**: ✅ đã xử lý (20/10): `CancelSubscriptionAsync` dời các gói Active bắt đầu sau gói bị huỷ (`ShiftEarlier`); `MarkRefundedAsync` nhận đơn `refunded` khi `revokePremium` + gói còn hiệu lực; danh sách đơn trả `premiumActive` ⇒ nút "Thu hồi Premium" ở đơn đã hoàn. Test `AdminPaymentsTests.RevokeAfterPayPalRefund_MiddleOfStack_PullsLaterPremiumBack` + 2 test jest.

### V4-016 — Rà soát luồng thanh toán (20/10): 5 kẽ hở ca biên
- **Phát hiện khi làm**: chủ dự án yêu cầu "kiểm tra thật chắc toàn bộ luồng thanh toán, edge case, trường hợp lỗi" (20/10)
- **File / dòng**: `backend/Infrastructure/Services/Payments/PaymentService.cs`, `backend/WebApi/Controllers/Admin/AdminPaymentsController.cs` (`RefundQuote`), `frontend/src/components/premium/PremiumPayPalReturn.tsx`, `frontend/src/components/admin/auditLabels.ts`
- **Mức độ**: 🟡
- **Mô tả**:
  1. Khách bấm huỷ ở PayPal (đơn `cancelled`) rồi quay lại duyệt / webhook `CHECKOUT.ORDER.APPROVED` ⇒ server vẫn **capture (trừ tiền)** nhưng không cấp Premium (`cancelled` là trạng thái cuối, mục 4.3) và không báo ai.
  2. Capture `COMPLETED` nhưng sai số tiền / `custom_id` ⇒ chỉ ghi log, Manager không biết khách đã bị trừ tiền.
  3. SePay: trường `code` do SePay tự tách sai (vd dính mã tham chiếu) ⇒ "chưa khớp" dù nội dung chuyển khoản có đúng mã đơn.
  4. Chuyển thừa: thư Manager chỉ ghi số tiền, không nói cần hoàn phần thừa. Số hoàn đề xuất tính trên giá đơn, sai với đơn chuyển thiếu được kích hoạt tay.
  5. FE quay về từ PayPal: lỗi mạng / 5xx khi capture ⇒ báo "chưa thành công" + nút Thử lại ⇒ khách dễ mua lần 2 trong khi PayPal có thể đã trừ tiền.
  - Nhật ký thao tác thiếu nhãn tiếng Việt cho `payment.*`.
- **Trạng thái**: ✅ đã xử lý (20/10): (1) chỉ capture đơn `pending`/`expired`; webhook capture xong mà đơn đã huỷ/lỗi ⇒ thư Manager. (2) thư Manager "PayPal đã thu tiền nhưng không khớp đơn". (3) thử thêm mọi mã `VTL…` trong nội dung. (4) thư ghi "Chuyển thừa X đ — cần hoàn phần thừa"; số hoàn = min(đã trả, giá) theo ngày chưa dùng. (5) lỗi mạng / 5xx ⇒ hỏi lại trạng thái như `pending` (2 phút). Test: `PayPalPaymentTests.Capture_AfterCustomerCancelled_NotCharged`, `SepayPaymentTests.Webhook_SepayCodeWrong_CodeInContentWins`, `PaymentEmailTests.Overpaid_ManagerNoticeSaysRefundTheExtra`, `AdminPaymentsTests.RefundQuote_…` (thêm ca chuyển thiếu), jest `PremiumPayPalReturn`.
  - Còn để Manager xử lý tay (đã có thư báo): chuyển thiếu rồi chuyển bù số nhỏ (không cộng dồn 2 lần chuyển); 2 đơn khác nhau của cùng người trả cùng giây (ponytail trong `MarkPaidOnceAsync`).
