# TASK-V23 — Các màn còn lại theo phong cách D9: header/footer, Búp bê, Trợ lý 3D, modal check-in, thành tựu, thông báo, loading

| Mục | Giá trị |
|---|---|
| Giai đoạn | 4 |
| Phụ thuộc | V19, V12 (V20, V21 xong trước càng tốt để thống nhất) |
| Effort | H (nhiều file, mỗi file thay đổi nhỏ — làm theo checklist) |
| Xử lý | Yêu cầu user #2; Dolls F4 |

## 1. Nguyên tắc chung (áp cho MỌI file trong task)
| Hạng mục | Quy tắc |
|---|---|
| Font | Tiêu đề h1–h3 `font-heading` (Fraunces, `font-variation-settings: 'SOFT' 100`) như trang chủ; nội dung/nút/form `font-body` (Nunito); dòng viết tay chỉ dùng `SectionTitle` có sẵn |
| Cỡ chữ | Theo thang DESIGN-BRIEF mục 4 (h1 44→74, h2 32→50, h3 22→28, body 16→18). Không dùng `text-xs` cho nội dung chính (chỉ cho chú thích phụ) |
| Màu | Chỉ token (`text-muc`, `text-chu-phu`, `bg-hong-sen`, `hong-nhat`, `vang-non`…). Xoá `stone-*`, `amber-*`, `emerald-*`, `teal-*`, `orange-*`, hex rời rạc trong file được sửa. Không gradient trang trí mới |
| Chất liệu | Bảng mục 3 của V19 (khối = `.glass`, nút chính đặc, nút phụ/chip = `.neu-raised`, ô nhập = `.neu-inset`) |
| Chuyển động | Dùng class có sẵn (`.rise-in`, `data-reveal`, `.card-lift`, `.btn-motion`); tôn trọng `prefers-reduced-motion` |
| Chữ | Mọi chữ qua i18n — không chữ cứng |
| `brandTheme` | Bỏ khỏi mọi component được sửa; cuối task nếu chỉ còn `CanvasWrapper`/`Canvas` truyền cho nhau mà không ai đọc ⇒ xoá hẳn `DEFAULT_THEME`, prop, kiểu `BrandTheme` |

## 2. Phạm vi & việc cụ thể từng file
| File | Việc |
|---|---|
| `components/site/SiteHeader.tsx` | Giữ header TRẮNG, gọn 64–72 px (sở thích đã chốt). Khi cuộn > 8 px: `glass-strong` + viền dưới `border-hong-phan/40` (thay nền trắng đặc). Nút ngôn ngữ, menu tài khoản: `neu-raised`. Menu mobile: tấm `glass-strong` toàn màn, mục ≥ 48 px |
| `components/site/AccountMenu.tsx`, `LanguageSwitch.tsx` | Dropdown `glass-strong rounded-2xl`; LanguageSwitch thành `SegmentedControl` EN \| VI (giữ API) |
| `components/site/SiteFooter.tsx` | Nền `hong-nhat` giữ; các cột trong `GlassCard` mảnh; link footer chưa có trang (đang toast) ⇒ GIỮ toast nhưng câu qua i18n |
| `components/dolls/DollCard.tsx`, `DollList.tsx`, `FeaturedDoll.tsx` | Thẻ = `glass` + `card-lift`; bộ lọc/chip = `Chip` (V19) |
| `components/dolls/DollDetail.tsx`, `DollFacts.tsx`, `DollOutfit.tsx`, `DollInTheBox.tsx`, `HowSheTalks.tsx`, `GiftBand.tsx` | Khối nội dung → `GlassCard`; giữ bố cục D10; `HowSheTalks` giữ nền đặc theo brief nhưng thẻ con dùng kính tối `rgba(255,255,255,0.08)` |
| `components/dolls/StickyAskBar.tsx` | `glass-strong` dính đáy, nút chính đặc |
| `components/dolls/Lightbox.tsx` | Nền `rgba(43,39,35,0.85)` giữ; nút điều hướng `neu-raised` tròn 48 px |
| `components/Chat/CompanionTopBar.tsx`, `CompanionInput.tsx`, `CompanionControls.tsx`, `ChatHistoryDrawer.tsx`, `SuggestionChips.tsx`, `MessageBubble.tsx`, `GlassChatPanel.tsx` | Dùng biến `--glass-*` thay giá trị rgba riêng; giữ 2 nền sáng/tối của chat (đã chốt) — chế độ tối dùng kính tối `rgba(20,21,42,0.55)` + viền `rgba(255,255,255,0.12)`; nút mic/chụp/chia sẻ `neu-raised` (sáng) / viền mờ (tối); gợi ý = `Chip` |
| `components/CheckinResultModal.tsx` | Modal `glass-strong rounded-3xl`; thành công: `HeritageStamp` đóng xuống (chuyển động đặc biệt), số XP đếm lên 600 ms, nút chính "Tiếp tục"; thất bại: icon + câu `userMessage` + nút "Thử lại" (khi lỗi tạm thời) |
| `components/AchievementsView.tsx`, `XpProgressBar.tsx` | Thẻ kính; thanh XP: rãnh `neu-inset` + phần đầy `bg-hong-sen` bo tròn; bỏ màu `amber/emerald` |
| `components/ui/Toast.tsx` (TẠO) + `Canvas.tsx` | Thay khối toast nội bộ của Canvas bằng component: `glass-strong` góc dưới giữa (mobile) / dưới phải (desktop), `role="status"` `aria-live="polite"`, tự ẩn 4 s, nút đóng; KHÔNG dùng emoji trong chuỗi (bỏ "✨ 📬 🎉" ở các lời gọi `triggerToast`) |
| `app/loading.tsx`, `components/site/BrandLoader.tsx` | Giới hạn ≤ 600 ms hiệu ứng (brief mục 8), màu token, chữ qua i18n (loading.tsx là server — dùng câu song ngữ cố định "ViTale" + spinner không chữ nếu không có ngôn ngữ) |
| `src/data.ts` | Xoá sản phẩm mẫu giả (`ALL_PRODUCTS` bùa chàm Sapa, hộp quà Sài Gòn, giá "210k VND") và mọi chỗ import còn sót; nếu `INITIAL_NODES` còn được dùng thì giữ phần đó |
| `components/ErrorMessage.tsx`, `LoadingSpinner.tsx` | Màu token; dùng ở đâu thì giữ API |
TẠO test: `components/ui/__tests__/Toast.test.tsx` (hiện, tự ẩn sau 4 s với fake timers, có `aria-live`).

## 3. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| `npx tsc --noEmit && npm run lint && npm test && npm run build` | PASS |
| `grep -rnE "(stone|amber|emerald|teal|orange)-[0-9]{2,3}" src/components src/app --include=*.tsx \| grep -v "src/app/admin\|components/admin" \| wc -l` | 0 (ghi số trước/sau vào báo cáo) |
| `grep -rn "brandTheme\|BrandTheme" src` | rỗng (hoặc giải thích chỗ còn lại) |
| `grep -rn "ALL_PRODUCTS\|210k" src` | rỗng |
| Duyệt mọi màn khách ở 375/768/1280, EN & VI, sáng & (chat) tối | đồng bộ font/màu/chất liệu với trang chủ; không cuộn ngang; focus thấy rõ; ảnh chụp màn hình từng màn đính kèm báo cáo |
| Lighthouse (Chrome DevTools, mobile) trang chủ, Búp bê, Hộ chiếu | Accessibility ≥ 90; ghi điểm Performance trước/sau (không được giảm > 5 điểm vì `backdrop-filter`) |

## 4. Commit
`style(web): V23 thống nhất phong cách kính mờ + nổi khối mềm cho header/footer, Búp bê, Trợ lý 3D, modal, thông báo; xoá dữ liệu mẫu giả`

## 5. Bẫy thường gặp
- `backdrop-filter` trên phần tử `position: fixed` lớn (header, chat) tốn GPU trên điện thoại yếu: chỉ áp lên vùng nhỏ (header, thanh nhập), KHÔNG áp lên vùng chiếm cả màn hình đang cuộn.
- Không đổi hành vi/logic (chỉ giao diện) — test cũ phải xanh mà không sửa assertion; chỉ được sửa selector nếu class đổi.
