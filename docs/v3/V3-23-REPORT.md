# V3-23 — Kiểm tra tổng đợt 3 (2026-10-10)

Môi trường: máy dev; backend chạy local (`AI_PROVIDER=mock` — không gọi MiniMax, `STAFF_SECRET_KEY` tạm cho tiến trình vì `.env` local thiếu, xem V3-025); DB = `vitale_db` local. **Không đụng production.**

| # | Mục | Kết quả | Bằng chứng |
|---|---|---|---|
| 1 | `verify.ps1` + không test nào biến mất | ✅ PASS | BE 562/562 (V3-00: 365), jest 391/391 (V3-00: 326), tsc 0, build 0 lỗi. Test bị xoá từ V3-00: `e2e/passport-map.spec.ts` (V3-13, thay bằng `passport-book.spec.ts`), `vnMapData.test.ts` (V3-11, thay bằng `placeLabelLayout` test + `destinations-map.spec.ts`) — đều xoá cùng tính năng cũ, có ghi PROGRESS |
| 2 | Toàn bộ e2e | ✅ PASS | `npx playwright test --project=chromium`: **58/58** (4 spec cần backend thật — `anonymous`, `chat-stability`, `showcase` — chạy lại khi bật backend local: 8/8). Chỉ chạy Chromium; Firefox/WebKit/mobile project chưa chạy. `chat-stability` thỉnh thoảng lỗi `Unable to capture screenshot` ở lần chạy đầu khi Playwright tự bật dev server (biên dịch nguội) — chạy lại PASS, ghi vào V3-020 |
| 3 | Hợp đồng QR `/scan#t=` | ✅ PASS (mức code) · ⏳ quét thật | `git diff <V3-00>..HEAD` **không đổi một dòng** nào ở `TokenService.cs`, `DollTokenSecret.cs`, `ITokenService.cs`, `QrUrls.cs`, `app/scan/page.tsx`, `lib/pendingClaim.ts`; e2e `scan-claim` PASS; integration test kiểm `qrUrl` kết thúc bằng `/scan#t=<token>`. **Chưa quét mã lô 01 thật**: DB local không có lô 01 và mã được ký bằng secret production — chủ dự án quét 1 mã chưa dùng sau khi nhập lô (V3-002) |
| 4 | Điều hướng, F5, không tải lại model | ✅ PASS | e2e `routing.spec.ts` (F5 từng URL không 404, đổi trang không tải lại model 3D, đổi ngôn ngữ giữ màn), `header.spec.ts` |
| 5 | Chat E3 | ✅ PASS | khách: 3 chip demo không gọi API (`chat-guest.spec.ts`); 5 lượt/ngày, lượt thứ 6 ⇒ 403 (`ChatLimitsTests`); chủ búp bê = 50 lượt/ngày theo quyết định 2026-10-07 (thay "không giới hạn" ở E3 — `00-DECISIONS.md`); 15 câu injection (`ChatPromptInjectionTests`, 15 ca) |
| 6 | Check-in ⇒ dấu son, "Dấu đầu tiên" | ✅ PASS | **test mới** `CheckinStampFlowTests`: đứng xa 5 km ⇒ 404 `OUT_OF_RANGE`; đứng tại điểm ⇒ 200 và `gamification/status.stamps` có dấu; check-in lại ⇒ 409. Thành tựu `firstStamp` tính từ `stamps` (test `achievements`); hiển thị dấu son: `passport-book.spec.ts`. Không kiểm tay bằng DevTools Sensors (DB dev không có điểm đến published) |
| 7 | Song ngữ | ✅ PASS | `i18n.spec.ts` PASS; `grep "AI Passport\|Hộ chiếu AI"` trong `src/` + `public/` rỗng |
| 8 | A11y Lighthouse mobile ≥ 95 | ✅ PASS (sau sửa) | lần 1: `/en` 95*, `/en/discover` 90, `/en/dolls` 94, `/en/passport` 94, `/en/contact` 94. Sau sửa: **100 / 100 / 100 / 100 / 100** (+ `/vi` 100). Đo bằng Lighthouse 12 (npx, không thêm vào package) trên bản `npm run build` tĩnh |
| 9 | Bảo mật | ✅ PASS | bundle `out/`: không có `DevPass123`, `PROXY_SECRET`, `JWT_SECRET`, `MINIMAX_API_KEY`, `DOLL_TOKEN_HMAC`… (`sk-` chỉ khớp tên class CSS `task-`/`mask-`). Rà endpoint mới từ V3-00: mọi route `/admin/*` có `[Authorize(Policy=Manager/Admin)]` (+ `RequirePasswordChanged`); `/internal/health` kiểm secret (so sánh thời gian cố định); `/events`, `/requests`, đăng ký/quên mật khẩu có rate limit (V3-22); `quota/greeting` chỉ gọi LLM khi đã đăng nhập **và** hết lượt; `subscription/*`, `me/requests` chỉ đọc dữ liệu của chính người gọi. Phát hiện mới: V3-025 (secret cũ trong `.env` máy dev) |
| 10 | FINDINGS | ✅ | mọi mục V3-0xx có ✅ hoặc 👀 kèm việc tiếp theo; mới: V3-025 (🆕, việc tay chủ dự án) |

\* lần đo đầu `/en/` là trang liệt kê thư mục của server tĩnh — đo lại đúng `/en`.

## Sửa nhỏ trong task này

| File | Sửa | Lý do |
|---|---|---|
| `app/layout.tsx` | bỏ `maximumScale: 1` | cho phóng to (WCAG 1.4.4, Lighthouse `meta-viewport`) — **chủ dự án thử chụm 2 ngón trên trang Nàng Tấm trên điện thoại sau deploy** |
| `journey/JourneySections.tsx` | ghi nguồn ảnh `text-nau-go/80` → `text-nau-go` | tương phản 4,0:1 < 4,5:1 |
| `AvatarRenderer.tsx` | `role="group"` cho khung có `aria-label` | `aria-label` trên `div` không role (không dùng `img` vì bên trong có nút "Thử lại") |
| `Chat/ChatHistoryDrawer.tsx`, `admin/Drawer.tsx` | `<aside role="dialog">` → `<div role="dialog">` | `aside` không được mang role `dialog` |
| `Chat/GuestDemo.tsx`, `Chat/CompanionChatOverlay.tsx`, `Chat/CompanionPanel.tsx` (+ test, `e2e/chat-guest.spec.ts`) | V3-024: 1 bộ chip mỗi trạng thái; khung chat neo trên cột chip + ô nhập | 2 hàng chip chồng nhau (cả khách lẫn thành viên) |
| `WebApi.IntegrationTests/CheckinStampFlowTests.cs` | test mới | chưa có test nào cho luồng check-in ⇒ dấu |

Ảnh (scratchpad của phiên): `guest-chips.png` (1280), `guest-chips-375.png` (mobile).

## Việc chủ dự án làm tay

1. Deploy BE (migration `CheckpointSlug`, `AnalyticsEvents`, `HealthSnapshots`) + FE.
2. Nhập lô 01 qua `/admin/qr` (V3-002) rồi quét 1 mã chưa dùng ⇒ phải mở Nàng Tấm, URL vẫn `/scan#t=`.
3. Thu hồi + xoá secret cũ trong `.env` máy dev; thêm `STAFF_SECRET_KEY` dev (V3-025).
4. Chọn hướng cho ZIP QR (V3-019); chạy `scripts/audit-locations.sql` trên production trước khi đồng bộ 34 tỉnh (V3-023).
5. Thử phóng to bằng 2 ngón trên điện thoại ở trang Nàng Tấm (thay đổi `maximumScale`).
6. (tuỳ chọn) đồng ý chạy `loadtest/smoke.js` lên production (V3-22).
