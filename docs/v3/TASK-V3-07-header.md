# TASK-V3-07 — Header chuẩn, responsive, EN/VI không vỡ + đổi tên "Hộ chiếu số"

| Mục | Giá trị |
|---|---|
| Giai đoạn | 1 |
| Phụ thuộc | V3-06 |
| Effort | M |
| Xử lý | E2, FINDINGS V3-009 |
| Skill | `design-system`, `frontend-a11y`, `react-patterns` |

## 1. Mục tiêu (kiểm được)
1. Ở mọi chiều rộng 320–1920 px × EN/VI × đã/chưa đăng nhập: header **không xuống dòng, không tràn ngang**, không nhảy layout khi đổi ngôn ngữ.
2. Menu: **Nàng Tấm · Khám phá · Búp bê · Hộ chiếu số · Liên hệ** / **Nang Tam · Discover · Dolls · Digital Passport · Contact**.
3. Không còn chữ "AI Passport"/"Hộ chiếu AI" ở bất kỳ đâu phía khách.

## 2. Hiện trạng
- `components/site/SiteHeader.tsx` (316 dòng): nav `hidden lg:block` (≥1024 px mới hiện), chữ `text-[13px] uppercase tracking-[0.12em]` ⇒ "AI PASSPORT"/"HỘ CHIẾU AI" dài đẩy nút ngôn ngữ + tài khoản; khoảng 1024–1280 px dễ chật nhất. Có menu mobile + `AccountMenu`, `LanguageSwitch`.
- Nav item `locked` theo `registered` cho passport/assistant (V3-06/E1: Trợ lý mở cho mọi người ⇒ bỏ khoá Trợ lý).
- Chuỗi "AI Passport" ở `lib/locales/en.ts` (≥ 11 chỗ), `vi.ts` tương ứng (FINDINGS V3-009).

## 3. Phạm vi file
`src/components/site/SiteHeader.tsx`, `AccountMenu.tsx`, `LanguageSwitch.tsx`, TẠO `src/hooks/useNavOverflow.ts`, `src/lib/locales/en.ts`, `vi.ts`, test `src/components/site/__tests__/SiteHeader.test.tsx` (TẠO nếu chưa có), TẠO `e2e/header.spec.ts`.

## 4. Các bước
1. **Đổi tên**: mọi chuỗi "AI Passport" ⇒ "Digital Passport"; "Hộ chiếu AI" ⇒ "Hộ chiếu số"; các câu khác có chữ "AI" phía khách ⇒ viết lại không dùng "AI" (ghi danh sách trong báo cáo). Nhãn nav mới theo mục 1.2 (`nav.guide` = "Nang Tam"/"Nàng Tấm", `nav.home` = "Discover"/"Khám phá").
2. **Bố cục**: `grid-template-columns: auto 1fr auto`; nav ở giữa `justify-self:center`; item `white-space:nowrap`; cỡ chữ `clamp(12px, 0.7rem + 0.25vw, 14px)`, giảm `tracking` còn `0.08em`.
3. **Tự chuyển menu thu gọn theo độ dài chữ thật**: `useNavOverflow(ref)` dùng `ResizeObserver` so `scrollWidth > clientWidth` (thêm 8 px dự phòng) ⇒ ẩn nav, hiện nút menu. Chạy lại khi đổi ngôn ngữ và khi font tải xong (`document.fonts.ready`). Không đổi breakpoint cứng `lg` nữa (giữ làm fallback CSS khi JS chưa chạy).
4. `LanguageSwitch`: 2 ô cố định bề rộng bằng nhau ⇒ không co giãn.
5. Nút tài khoản: tên người dùng cắt `max-width: 14ch` + `text-overflow: ellipsis`; dưới 1280 px chỉ hiện avatar.
6. Chiều cao header cố định (64 px desktop / 56 px mobile), `scroll-padding-top` bằng chiều cao, tôn trọng `env(safe-area-inset-top)`.
7. Menu mobile: đóng khi đổi trang / Esc / bấm nền; khoá cuộn trang; focus trap (giữ hành vi đang có, sửa nếu thiếu).

## 5. Test
- `e2e/header.spec.ts`: lặp 320, 375, 768, 1024, 1152, 1280, 1440, 1920 × `/en/`, `/vi/` ⇒ `document.documentElement.scrollWidth <= innerWidth`; chiều cao header không đổi giữa EN/VI; chụp ảnh vào `test-results/header/`.
- Unit: không còn chuỗi "AI Passport", "Hộ chiếu AI" trong `dict`.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `grep -rnE "AI Passport\|Hộ chiếu AI\|AI PASSPORT" frontend/src` | rỗng |
| `npm test`, `npx playwright test e2e/header.spec.ts` | PASS |
| `STYLE-CHECKLIST.md` | tick đủ trong báo cáo |

## 7. Commit
`feat(header): V3-07 header không vỡ EN/VI, đổi tên Hộ chiếu số`
