# R02 — Thành phần dùng chung — Báo cáo

Ngày: 2026-09-27 · Người làm: Claude (Cowork)

## File mới
| File | Nội dung |
|---|---|
| `src/components/ui/Button.tsx` | `Button` (`variant: 'primary' \| 'secondary'`, `fullWidth`) + `buttonClasses()` cho `<a>`/Link. Bo viên thuốc, cao ≥ 44px, primary hover đậm hơn 8% (`color-mix`). Không tự thêm "→". |
| `src/components/ui/HeritageStamp.tsx` | Con dấu: `label`, `size`, `collected`, `animate`, `animateOnHover`, `tone: 'onLight' \| 'onDark'`, `ariaLabel`. Viền đôi, chữ chạy vòng bằng `<textPath>` (nhãn ngắn được lặp lại cho kín vòng), tâm là sao 14 cánh trống đồng, mực loang nhẹ (`feTurbulence` + `feDisplacementMap`). Góc xoay −8..+8° lấy từ hash của `label`, không dùng `Math.random`. Chưa sưu tầm: mờ 0.25, nét đứt. |
| `src/components/ui/BrocadeBand.tsx` | Dải thổ cẩm dệt theo lưới 11×17 ô (quy tắc vòng Manhattan của brief mục 6). `palette: brand/hmong/thai/ede/kinh`, `cell` (px), id pattern duy nhất qua `useId`, `aria-hidden`. |
| `src/components/ui/DongSonDrum.tsx` + `dongSonGeometry.ts` | Mặt trống đồng: sao 14 cánh, 7 vòng tròn, vòng chấm, vòng vạch, 20 vòng tròn tiếp tuyến có chấm, 10 chim Lạc. Props `size`, `opacity`, `className` (màu qua `currentColor`, vd `text-giay-do`). |
| `src/components/ui/SectionTitle.tsx` | h2 + dòng tiếng Việt viết tay (`lang="vi"`, class `.script-vi`) + mô tả. Có `onDark` (chữ giấy dó, dòng script vàng nghệ). |
| `src/components/ui/ProductCard.tsx` | Ảnh 4:5 dùng `next/image`, bo 4px; con dấu dân tộc ở góc trên phải (nếu có `ethnicity`); dải thổ cẩm ở đáy ảnh (nếu có `brocade`); tên bằng font tiêu đề; dòng "Dân tộc · Vùng"; giá qua `formatVnd` (không có giá ⇒ `noPriceLabel`); tối đa 1 tag. Viền 1px `cham-nhat/30`, không đổ bóng, hover chỉ gạch chân tên. Có `onSelect` ⇒ cả thẻ bấm được bằng một nút phủ toàn thẻ (dùng được bằng bàn phím). `testIds` giữ `data-testid` cho e2e. |
| `src/components/ui/svgId.ts` | `toSvgId` (làm sạch `useId` để dùng trong `url(#…)`) + `stableHash`. |
| `src/components/site/SiteHeader.tsx` | Header mới (xem dưới). |
| `src/components/site/AccountMenu.tsx` | Nút tài khoản + menu thả xuống (Hồ sơ · Quét QR búp bê · Đăng xuất). Đóng khi bấm ra ngoài hoặc Esc. |
| `src/components/site/LanguageSwitch.tsx` | Nút `EN` / `VI`, `aria-pressed`, vùng bấm 44px. |
| `src/components/site/SiteFooter.tsx` | Footer mới (xem dưới). |
| `src/lib/formatVnd.ts` | `parseVnd` (đọc "₫850,000", "850k VND", "850.000 ₫", "1,5tr"…), `formatVnd(amount, locale)` → EN `850,000 ₫` / VI `850.000 ₫`, `displayVnd`. |
| `src/lib/imageHosts.ts` | Danh sách host ảnh dùng chung cho `next.config.ts` và `canOptimizeImage()`. Ảnh từ host lạ ⇒ `unoptimized`, không lỗi. |
| `src/lib/__tests__/formatVnd.test.ts` | 20 test. |

## File sửa
| File | Thay đổi |
|---|---|
| `src/components/Canvas.tsx` | Header inline (~225 dòng) → `<SiteHeader>`, footer inline → `<SiteFooter>`. Bỏ state `profileMenuOpen` và icon import không dùng. **Logic đăng nhập / đổi ngôn ngữ / QR / đăng xuất giữ nguyên**, chỉ chuyển thành callback. 1435 → 1224 dòng. |
| `src/lib/i18n.ts` | Thêm nhóm `site.*` (nav, menu, footer) cho cả VI và EN. `brandName` "VITALE" → "ViTale". |
| `src/app/globals.css` | Thêm 2 màu brief mục 6 nêu đích danh: `--color-do-son-sang #E48A73` (con dấu trên nền chàm), `--color-xanh-la #3F6B45` (viền thổ cẩm). Thêm keyframes `stamp-press` (xuất hiện) và `stamp-rebound` (hover). |
| `next.config.ts` | `remotePatterns` lấy từ `imageHosts.ts`, thêm `lh3.googleusercontent.com` và `images.unsplash.com` (ảnh tạm hiện có). |

## Header
- **Desktop (≥ 1024px):** nền `giay-do` đặc, logo "ViTale" (Fraunces, chàm), menu **Búp bê/Dolls · Hộ chiếu AI · Hướng dẫn viên 3D/3D Guide · Liên hệ** (giữ `?screen=` cũ), nút EN/VI, nút Đăng nhập dạng secondary, hoặc menu tài khoản khi đã đăng nhập. Mục đang mở có `aria-current="page"` và gạch chân. Mục cần đăng nhập có biểu tượng khoá kèm chữ cho trình đọc màn hình.
- **Mobile:** nút hamburger mở tấm phủ toàn màn hình nền giấy dó (`role="dialog"`). Khi mở: focus vào nút đóng, khoá cuộn trang. Esc đóng tấm phủ và trả focus về nút hamburger. Tấm phủ gồm menu chữ lớn, EN/VI, rồi Đăng nhập hoặc Hồ sơ / Quét QR / Đăng xuất.
- Bỏ mục "Trang chủ" trên menu (brief không có); bấm logo để về trang chủ.

## Footer
Nền chàm, dải thổ cẩm `brand` ở mép trên, trống đồng mờ 9% ở góc phải dưới. Gồm 3 cột: logo + dòng viết tay "Hành trình văn hoá Việt" + câu sứ mệnh; các link (Về chúng tôi / Chính sách bảo mật / Điều khoản / Liên hệ); "Ghé cửa hàng ở Hà Nội" + địa chỉ, giờ mở cửa `[CẦN XÁC NHẬN]` + © năm tự động. Ba link đầu chưa có trang riêng nên vẫn chỉ hiện thông báo như cũ. Footer vẫn ẩn ở màn Trợ lý 3D như trước.

## Về việc tách Canvas.tsx (quyết định D5)
R02 mới tách header và footer. Các màn hình sẽ tách thành component riêng **đúng task redesign màn đó**: Trang chủ ở R03, Bộ sưu tập + chi tiết ở R04, Liên hệ / Đăng nhập / Hồ sơ / Hộ chiếu / Trợ lý 3D ở R05. Làm vậy để mỗi commit chỉ động vào một màn, dễ xem lại và không gây lỗi dây chuyền. Cơ chế `?screen=` giữ nguyên.

## `[CẦN XÁC NHẬN]` đã chèn
- `site.footer.address`: địa chỉ cửa hàng (VI + EN)
- `site.footer.hours`: giờ mở cửa (VI + EN)
- Bảng màu thổ cẩm theo dân tộc là **cách điệu**, chưa được xác nhận đúng hoa văn thật (ghi chú trong `BrocadeBand.tsx`).

## Kiểm tra
| Hạng mục | Kết quả |
|---|---|
| `tsc --noEmit` | 0 lỗi |
| `npm run lint` | 0 error, **63 warning** (R01: 74; bớt vì xoá import/state thừa). Các file mới: 0 warning. |
| `npm test` (jest) | **23 suite, 143 test pass** (có 20 test mới của `formatVnd`) |
| `npm run build` | PASS (font thật nạp giả lập như R01) |
| Console / hydration | Không có lỗi hydration. Chỉ có lỗi mạng vì môi trường kiểm tra không có API/ảnh ngoài. |
| Cuộn ngang 375 / 1280px (Trang chủ, Bộ sưu tập, Liên hệ) | Không có |
| Mobile: mở menu → focus vào "Đóng menu" → Esc → menu đóng, focus về "Mở menu" | ✅ |
| Mobile: bấm EN trong menu → bấm "Dolls" | Tới `?screen=collections`, `localStorage.vitale_language = en` ✅ |
| Desktop: bấm Liên hệ / Đăng nhập | `?screen=contact` / `?screen=auth` ✅ |
| Focus bàn phím trên menu | Viền chàm 2px thấy rõ ✅ |
| Con dấu, thổ cẩm 5 bảng màu, trống đồng, SectionTitle, ProductCard | Dựng trên một trang xem thử tạm (không commit), ảnh chụp đạt ✅ |

## Việc để task sau
- Trang chủ / Bộ sưu tập chưa dùng `ProductCard` và `SectionTitle`: làm ở R03 / R04.
- Màu `brandTheme` (#0f3a2c, #c9a76d) vẫn còn trong nội dung các màn hình: thay dần ở R03–R05.
- Toast thông báo vẫn giữ kiểu cũ (emerald): đổi ở R05.

---

## R02b — Đổi bảng màu theo bao bì (2026-09-27, quyết định D6)
Chủ dự án thấy màu chàm "xanh xao, không ấm" và gửi thư mục Drive bao bì (hộp quà "Nàng Tấm" màu ngọc bích, nét vàng, hoa sen hồng; nhân vật áo tứ thân mận, nón vàng). Đã so 6 phương án (chàm, đất nung, rêu, cà phê, hộp quà, áo tứ thân); chủ dự án chọn **D1 — Hộp quà**.

| Token mới | Hex | Thay cho |
|---|---|---|
| `ngoc` | `#3F6466` | `cham` (màu chủ đạo) |
| `ngoc-nhat` | `#85A2A5` | `cham-nhat` |
| `man` / `man-sang` | `#B1255C` / `#F0A3C3` | `do-son` / `do-son-sang` (con dấu, lỗi) |
| `vang-nghe` | `#E4C35A` | (giữ tên, đổi màu theo nón/nét vàng) |
| `nau-canh-gian` | `#6E5418` | (giữ tên, ngả vàng đồng) |
| `muc` | `#2B2723` | (giữ tên) |
| `giay-do-dam` | `#E6E0D2` | (giữ tên) |
| `sen` | `#D6B4AB` | mới — trang trí |

`cham`, `do-son`, `xanh-la` vẫn còn nhưng CHỈ là màu sợi trong bảng thổ cẩm dân tộc. Nền trang không đổi.
Đã cập nhật: `globals.css`, mọi component `ui/` + `site/`, `themeColor` + manifest `#3F6466`, `DESIGN-BRIEF.md` mục 3/4/5/6/10, tên token trong TASK-R03…R07.
`CanvasWrapper` `DEFAULT_THEME` tạm trỏ sang `var(--color-ngoc)` / `var(--color-nau-canh-gian)` để các màn chưa redesign cũng hết màu xanh rêu cũ (R03–R05 sẽ bỏ `brandTheme`).
Tương phản (nền thật): `ngoc` ≥ 5.2:1, `man` ≥ 5.1:1, `nau-canh-gian` ≥ 5.7:1, chữ trên nút `ngoc` 5.9:1.
Kiểm tra: tsc 0 lỗi · lint 0 error / 63 warning · jest 143/143 · build PASS · menu mobile, đổi ngôn ngữ, điều hướng vẫn chạy.

---

## R02c — Màu chủ đạo vàng đất + trả lại mục Trang chủ (2026-09-27, quyết định D7 thay D6)
- Chủ dự án muốn màu chủ đạo "hơi vàng đất như cũ", footer đổi màu. Token mới: `vang-dat #C9A76D` (nền nút chính, gạch chân menu, viền), `vang-dat-dam #7D5F26` (logo, tiêu đề, link, nút viền, focus), `nau-dat #4A371A` (footer, khối đậm), con dấu/lỗi quay lại `do-son`. Ngọc bích (D6) bỏ. Bảng đầy đủ trong DESIGN-BRIEF mục 3.
- Nút chính: nền vàng đất, chữ mực (6.5:1). Footer: nền nâu đất, dòng viết tay vàng đất.
- Menu có lại **Trang chủ / Home** (đầu danh sách) — trước đó chỉ bấm logo nên khó thấy.
- `themeColor`/manifest `#7D5F26`; `CanvasWrapper` tạm dùng `vang-dat-dam` / `vang-dat` cho các màn chưa redesign.
