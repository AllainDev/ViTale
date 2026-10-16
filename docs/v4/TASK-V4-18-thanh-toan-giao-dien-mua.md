# TASK-V4-18 — Thanh toán P5: màn `premium` (mua PayPal / QR), quay về từ PayPal, nút nâng cấp, thẻ bản online

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 (Thanh toán) |
| Phụ thuộc | V4-17 (API đủ), V4-03 (bộ thông báo lỗi), V4-05 (ChatContext đã sửa) |
| Effort | H |
| Xử lý | `10-THANH-TOAN-PREMIUM.md` P5 |
| Skill | `react-patterns`, `react-testing`, `frontend-a11y`, `e2e-testing` |

**Đặc tả gốc**: `10-THANH-TOAN-PREMIUM.md` mục 1 (D4–D6), 2, 3 (dòng `routes.ts` — **bản 3**), 6, 7.5, 8.2, 8.4, 11.2. Hiệu ứng chúc mừng mới là V4-19 — ở task này dùng tạm `UnlockCelebration` hiện có.

## 1. Mục tiêu (kiểm được)
1. `/{lang}/premium` là **màn của site khách** (`ActiveScreen = 'premium'`), song ngữ EN/VI đầy đủ, không trộn ngôn ngữ.
2. Nội dung theo `GET /payments/offer`:
   - `enabled = false` (hoặc API lỗi/404) ⇒ "Premium sẽ sớm có mặt" + link Liên hệ; **không** có nút mua.
   - `reason = LOGIN_REQUIRED` ⇒ nút "Đăng nhập để mua" (`returnTo` = `/{lang}/premium`).
   - `EMAIL_UNVERIFIED` ⇒ hướng dẫn + nút "Gửi lại email xác minh" (dùng lại hàm của V4-03).
   - `OWNS_DOLL` ⇒ "Bạn đã có búp bê — Premium vĩnh viễn", không nút mua.
   - Đủ điều kiện ⇒ lợi ích (số câu/ngày lấy từ API, không viết cứng), 2 giá, **ô đồng ý 11.2** (chưa tick ⇒ 2 nút mua bị khoá), nút **PayPal 4.99 USD** và **Chuyển khoản QR 100.000 đ**; có `premiumUntil` ⇒ dòng "Premium đến <ngày> — mua thêm để cộng 30 ngày".
3. PayPal: bấm ⇒ `POST /payments/paypal/orders` ⇒ `window.location.assign(approveUrl)`. Quay về `?return=CODE` ⇒ đúng 7.5. `?cancelled=CODE` ⇒ gọi cancel, báo "Bạn đã huỷ thanh toán".
4. QR: bấm ⇒ `POST /payments/vietqr/orders` ⇒ hiện đúng 8.2 bước 4 + dòng người nhận 8.4; URL thành `?qr=CODE` (tải lại vẫn thấy QR); hỏi trạng thái mỗi 3 giây khi tab hiện, dừng khi `paid` / hết 30 phút; nút "Tôi đã chuyển khoản — kiểm tra lại" (+5 phút).
5. `paid` ⇒ hiệu ứng (tạm `UnlockCelebration`) ⇒ `POST seen` ⇒ nút "Trò chuyện với Nàng Tấm".
6. Khách trả xong rồi đóng tab ⇒ lần sau mở site khi đã đăng nhập: `GET /payments/orders/unseen` ⇒ chiếu hiệu ứng 1 lần ⇒ `POST seen`.
7. Nút "Upgrade to Premium" (hết lượt / khách bị khoá) ⇒ `/{lang}/premium` khi `offer.enabled`, ngược lại giữ như cũ (trang Liên hệ).
8. "Búp bê của tôi" (ProfileScreen) theo D6: `onlinePass.active` ⇒ thẻ Nàng Tấm "Bản online · còn N ngày"; `expired` ⇒ thẻ mờ "Hết hạn — Gia hạn" (link `/{lang}/premium`).

## 2. Hiện trạng (đã xác minh 15/10)
- `frontend/src/types.ts:34` `ActiveScreen = "home" | "collections" | "passport" | "assistant" | "contact" | "auth" | "profile"`.
- `frontend/src/lib/routes.ts` `SCREEN_PATH` (nguồn duy nhất URL), `screenFromPath` (không nhận route con ⇒ không dùng `/premium/return`), `pathFor`, `safeReturnTo`.
- Mẫu trang màn: `frontend/src/app/[lang]/contact/page.tsx` (`generateMetadata` ⇒ `screenMetadata(params, 'contact')`, `Page` trả `null`); `CanvasWrapper` ở layout render theo URL; `Canvas.tsx` render từng màn (`activeScreen === "contact" && <ContactScreen />`, dòng ~216).
- SEO: `lib/seo.ts` `screenSeo`, `PUBLIC_SCREENS` (sitemap), chuỗi `seo` trong `lib/locales/{en,vi}.ts` (~dòng 477; độ dài kiểm ở `lib/__tests__/seo.test.ts`).
- `components/Chat/GuestLockOverlay.tsx:24` `onUpgrade={() => window.location.assign(pathFor(language, 'contact'))}`; `QuotaExhaustedModal` nhận `onUpgrade` (chỉ `GuestLockOverlay` dùng).
- "Búp bê của tôi": `components/auth/ProfileScreen.tsx`, API `lib/api.ts:213` `mine: () => request<{ activeDollId; dolls }>('/me/dolls')`.
- `components/dolls/UnlockCelebration.tsx` (đang dùng ở `app/scan/ScanClient.tsx`).
- Không có `framer-motion`; có `gsap`.

## 3. Phạm vi file
`types.ts`, `lib/routes.ts` (+ test routes), TẠO `app/[lang]/premium/page.tsx`, `Canvas.tsx`, `lib/seo.ts` (chỉ `screenSeo` biết màn mới — **không** thêm vào `PUBLIC_SCREENS`, V4-22 thêm khi bật thật), TẠO `components/premium/PremiumScreen.tsx`, `PremiumPayPalReturn.tsx`, `PremiumQrPanel.tsx`, `usePaymentCelebration.ts` (+ test), TẠO `lib/payments.ts` (gọi API), `lib/api.ts` (kiểu `mine` có `onlinePass`), `GuestLockOverlay.tsx`, `ProfileScreen.tsx`, `lib/locales/en.ts`, `vi.ts` (mục mới `premium`, `seo.premium`), test Jest + 1 e2e; `docs/v4/PROGRESS.md`.

## 4. Các bước
1. **Màn mới**: `ActiveScreen` thêm `"premium"`; `SCREEN_PATH.premium = 'premium'`; `app/[lang]/premium/page.tsx` chép mẫu `contact/page.tsx` (`screenMetadata(params, 'premium')`); `Canvas.tsx` thêm `{activeScreen === "premium" && <PremiumScreen />}` cạnh `contact`. Chạy `grep -rn "Record<ActiveScreen" frontend/src` ⇒ bổ sung khoá `premium` ở mọi bảng (TypeScript sẽ báo).
2. **`lib/payments.ts`**: `getOffer()`, `createPayPalOrder(consent, lang)`, `capturePayPal(code)`, `cancelPayPal(code)`, `createQrOrder(consent, lang)`, `getOrder(code)`, `getUnseen()` (204 ⇒ null), `markSeen(code)` — dùng `API_BASE_URL`, `credentials: 'include'`, lỗi ném đối tượng có `status` + `data` để `authErrorMessage` (V4-03) dịch; thêm vào bảng mã của V4-03: `PAYMENT_NOT_ELIGIBLE`, `PAYMENT_CONSENT_REQUIRED`, `PAYMENT_PROVIDER_ERROR` ("PayPal is busy, please try again in a few minutes." / "PayPal đang bận, vui lòng thử lại sau vài phút."), `PAYMENT_ORDER_NOT_FOUND`.
3. **`PremiumScreen`**: đọc query 1 lần khi mount (`return`, `cancelled`, `qr`) ⇒ hiện `PremiumPayPalReturn` / thông báo huỷ / `PremiumQrPanel`; không có ⇒ màn chọn (mục 1.2). Ô đồng ý: `<input type="checkbox">` + `<label>` nguyên văn 11.2; nút khoá khi chưa tick; nút cao ≥ 44 px; trạng thái đang gửi khoá nút (chống bấm 2 lần). Số câu/ngày: `offer.premiumDailyLimit` (V4-15) — không viết cứng số.
4. **`PremiumPayPalReturn`** (7.5): `capturePayPal` ⇒ `paid` ⇒ hiệu ứng; `pending` ⇒ "Đang xác nhận thanh toán…" + `getOrder` mỗi 3 giây tối đa 2 phút ⇒ hết giờ: "PayPal đang xử lý, bạn sẽ nhận email khi xong"; `failed`/`cancelled` ⇒ thông báo + nút "Thử lại" (về màn chọn). Xong ⇒ `history.replaceState` về `/{lang}/premium`.
5. **`PremiumQrPanel`** (8.2 bước 4 + 8.4): ảnh `<img src={qrImageUrl} alt="…">` (kích thước cố định, không vỡ bố cục mobile 360 px), nút sao chép số TK và nội dung (`navigator.clipboard.writeText`, báo "Đã chép"), nội dung `VTL…` in đậm, dòng "Giữ nguyên nội dung chuyển khoản", "Người nhận: {accountName} (tài khoản nhận thanh toán của ViTale)", đồng hồ đếm ngược tới `expiresAt`. Hỏi `getOrder` 3 giây/lần khi `!document.hidden` (nghe `visibilitychange`), dừng khi `paid` hoặc hết giờ ⇒ nút "Tôi đã chuyển khoản — kiểm tra lại" (hỏi thêm 5 phút) + dòng "Nếu đã trừ tiền mà chưa mở khoá sau 30 phút, gửi phiếu Hỗ trợ tài khoản kèm mã {code}" (link Liên hệ). Dọn mọi `setInterval`/listener khi unmount.
6. **`usePaymentCelebration`** gắn trong `Canvas`: khi có `user` (đăng nhập) và chưa kiểm trong phiên (`sessionStorage` `vitale:unseenChecked`, bọc try/catch) ⇒ `getUnseen()` ⇒ có ⇒ hiện hiệu ứng ⇒ `markSeen`. Lỗi/404 ⇒ im lặng.
7. **Nút nâng cấp**: `GuestLockOverlay` ⇒ lấy `offer` (cache trong module 5 phút) ⇒ `enabled` ⇒ `pathFor(language, 'premium')`, ngược lại `'contact'` như cũ.
8. **ProfileScreen** thẻ bản online theo mục 1.8; `N = ceil((expiresAt − now)/1 ngày)`; ngày hiển thị theo giờ VN, định dạng theo ngôn ngữ trang.
9. Chuỗi EN/VI: mọi chữ hiển thị nằm trong `lib/locales` (mục `premium`), có `seo.premium` (tiêu đề ≤ 60, mô tả ≤ 155 ký tự).

## 5. Test
- Jest `PremiumScreen`: 5 nhánh mục 1.2 (mock `getOffer`); chưa tick ⇒ 2 nút `disabled`; tick ⇒ bấm PayPal gọi `createPayPalOrder(true, lang)` rồi `location.assign(approveUrl)` (mock); lỗi `PAYMENT_PROVIDER_ERROR` ⇒ câu thân thiện, không lộ chuỗi server.
- Jest `PremiumQrPanel` (fake timers): hỏi mỗi 3 giây; `document.hidden = true` ⇒ ngừng; `paid` ⇒ ngừng hẳn + gọi hiệu ứng; quá 30 phút ⇒ hiện nút kiểm tra lại.
- Jest `PremiumPayPalReturn`: `pending` ×N ⇒ sau 2 phút hiện câu "PayPal đang xử lý".
- Jest `routes`: `screenFromPath('/vi/premium')` ⇒ `premium`; `pathFor('en','premium')` ⇒ `/en/premium`.
- Jest `seo.test.ts` hiện có PASS (độ dài chuỗi mới).
- Playwright (mock API bằng `page.route`): khách đủ điều kiện tick ô ⇒ bấm QR ⇒ thấy nội dung `VTL…` ⇒ mock trả `paid` ⇒ thấy hiệu ứng ⇒ nút "Trò chuyện với Nàng Tấm".

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `npm test` | PASS |
| `npx playwright test` | PASS |
| `npm run build` | Có `out/en/premium.html`, `out/vi/premium.html` |
| `scripts/verify.ps1` | PASS |
| Tay mobile 360 px + PC: 5 nhánh mục 1.2 (dùng `PAYMENTS_TEST_EMAILS` khi sandbox) | Đúng chữ, đúng ngôn ngữ, không vỡ bố cục |

## 7. Việc chủ dự án làm tay
Deploy FE (khi `PAYMENTS_ENABLED=false` trang chỉ hiện "sẽ sớm có mặt" ⇒ an toàn). Thử sandbox cùng V4-15/16.

## 8. Commit
`feat(payments): V4-18 màn Premium (PayPal, chuyển khoản QR), quay về từ PayPal, nút nâng cấp, thẻ bản online`
