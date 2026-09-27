# R01 — Design tokens, font — Báo cáo

Ngày: 2026-09-27 · Người làm: Claude (Cowork) · Chưa commit (chờ bạn xác nhận).

## File đã sửa
| File | Thay đổi |
|---|---|
| `frontend/src/app/layout.tsx` | Bỏ Inter + Noto Serif; tải **Fraunces** (variable, trục `SOFT`+`opsz`) → `--font-display`, **Nunito** (variable) → `--font-body`, **Dancing Script 600** → `--font-script`, đều `subsets: ['latin','vietnamese']`, `display: 'swap'`. Xoá `<link>` Google Fonts Noto Serif tải trùng + 4 thẻ `preconnect` thừa (next/font tự host font). `themeColor` `#ffffff` → `#1F3552`. Màu chữ `body` → `var(--color-muc)`. |
| `frontend/src/app/globals.css` | Thêm 8 token màu trong `@theme` (sinh biến `--color-*` trên `:root` + utility `bg-giay-do`, `text-cham`, `border-cham-nhat/30`...). Map font Tailwind. Thêm style gốc (body, h1–h3, `.script-vi`, `.prose-line`), focus ring toàn cục, reduced-motion toàn cục. Thay hex cứng của spinner, scrollbar, `--body-text`, màu chữ `body` bằng token. **Không đụng** khai báo background nào. |
| `frontend/src/app/loading.tsx` | 2 chỗ `font-family: 'Noto Serif'` → `var(--font-display)` (Noto Serif không còn được tải). |
| `frontend/public/manifest.json` | `theme_color` `#0a0b0f` → `#1F3552` (khớp `themeColor`). `background_color` (màn splash PWA) giữ nguyên. |

## Token (dùng đúng tên này ở R02–R07)
| Token | Hex | Utility ví dụ |
|---|---|---|
| `giay-do` | `#F5F3EF` (= nền body cũ, quyết định D2) | `bg-giay-do` |
| `giay-do-dam` | `#E2D5BA` | `bg-giay-do-dam` |
| `cham` | `#1F3552` | `bg-cham`, `text-cham` |
| `cham-nhat` | `#5F7898` | `border-cham-nhat/30` |
| `muc` | `#231E1A` | `text-muc` |
| `nau-canh-gian` | `#6A3B22` | `text-nau-canh-gian` |
| `do-son` | `#9E2B25` | `text-do-son` |
| `vang-nghe` | `#C68B2C` | `bg-vang-nghe` |

## Font — cách dùng
| Mục đích | CSS | Utility Tailwind |
|---|---|---|
| Tiêu đề (Fraunces SOFT 100) | `var(--font-display)` | `font-serif` hoặc `font-heading` |
| Nội dung / nút / form (Nunito) | `var(--font-body)` | `font-sans` (mặc định của body) |
| Dòng tiếng Việt viết tay | `var(--font-script)` | `font-hand`, hoặc class có sẵn **`.script-vi`** (đủ cỡ 24→40px, weight 600, màu `nau-canh-gian`) |

⚠️ Không có utility `font-display` / `font-body` / `font-script`. Lý do: nếu đặt tên utility trùng biến của next/font thì Tailwind sinh `--font-script: var(--font-script)` (biến tự tham chiếu vòng). Trên nền chàm thì dùng `.script-vi text-vang-nghe`.

`font-variation-settings: 'SOFT' 100, 'WONK' 0` áp cho `h1–h3`, `.font-serif`, `.font-heading`.

## Style gốc (`@layer base`, mọi utility Tailwind trên element vẫn thắng)
- `body`: Nunito, màu `muc`, cỡ 16→18px (`clamp`), line-height 1.65.
- `h1` 44→74px · `h2` 32→50px · `h3` 22→28px, Fraunces 600, line-height 1.1.
- **Màu `cham` cho h1–h3**, trừ 3 trường hợp: tiêu đề trong `.dark` (dark mode khung chat), trong phần tử có class `text-white` (header modal gradient của PassportView), trong bong bóng chat (`[data-testid^="bubble-"]`). Nếu không loại trừ, các tiêu đề này sẽ thành chữ chàm trên nền tối. Các chỗ đó sẽ làm lại ở R05.
- `:focus-visible` viền 2px `cham`, lệch 2px.
- `prefers-reduced-motion: reduce` tắt mọi animation/transition (blob nền vốn đã dừng sẵn khi bật chế độ này).

## Tương phản
Đã tính ở R00 mục 11 trên nền thật (`#FBF8F3`→`#EDE5D8`): các màu chữ `cham`, `muc`, `nau-canh-gian`, `do-son` đều ≥ 5.9:1. **Không phải chỉnh màu nào.**

## Kiểm tra
| Hạng mục | Kết quả |
|---|---|
| `npm run build` | PASS (19 trang). Build dùng file font thật của Fraunces/Nunito/Dancing Script (bản @fontsource, cùng file với Google Fonts) nạp qua `NEXT_FONT_GOOGLE_MOCKED_RESPONSES`, vì môi trường của mình bị chặn Google Fonts. Trên máy bạn, build sẽ tải từ Google như bình thường. |
| `npm run lint` | 0 error, 74 warning (R00 là 75; bớt 1 do đã xoá thẻ `<link>` font) |
| `tsc --noEmit` | 0 error |
| Nền trước/sau (ẩn nội dung, bật reduced-motion) | 375px: **trùng từng pixel**. 1280px: chỉ lệch 678 px, là chữ/chấm của nội dung lọt qua lớp ẩn, không phải nền. |
| Bố cục trước/sau (Trang chủ, Bộ sưu tập, Liên hệ, Đăng nhập ở 375 và 1280px) | Không vỡ layout, không cuộn ngang. Chỉ font đổi (chiều cao trang lệch 30–50px do metric font khác). |
| Dấu tiếng Việt "Ê Đê, H'Mông, Thổ cẩm, Đông Hồ, Hộ chiếu, ạ ặ ẫ ỡ ự ỹ" | Hiển thị đúng ở cả 3 font (có ảnh chụp). |
| Font tải thực tế | Fraunces 100–900, Nunito 200–1000, Dancing Script 600. `h1` có `"SOFT" 100, "WONK" 0`. |

## Nhận xét hiển thị (để các task sau xử lý, KHÔNG sửa ở R01)
- Các tiêu đề cũ đang dùng `font-black` (900). Fraunces 900 kết hợp SOFT 100 trông rất đậm và tròn ("Touch the heritage"). R02/R03 nên đưa về weight 600 như brief.
- Tiêu đề trang chủ/Bộ sưu tập vẫn màu xanh rêu `#0f3a2c` vì đang lấy từ `brandTheme` qua `style` inline. Sẽ đổi khi thay `brandTheme` bằng token ở R02.

## Màu / font hard-code còn lại (xử lý ở R02–R05)
| Nơi | Nội dung | Task |
|---|---|---|
| `CanvasWrapper.tsx:18-24` `DEFAULT_THEME` | `#0f3a2c`, `#c9a76d` (màu nút/logo/nav qua inline style) | R02 |
| `Canvas.tsx` | ~176 class màu mặc định (`bg-white`, `stone-*`, `amber-*`, `emerald-*`...), toast `emerald-900` | R02–R05 |
| `PassportView.tsx`, `AchievementsView.tsx`, `CheckinResultModal.tsx`, `RegionPanel.tsx`, `XpProgressBar.tsx`, `QRScanner.tsx` | hex + gradient (emerald/teal/amber) | R05 |
| `PassportView.tsx:305,315`, `RegionPanel.tsx:217` | `font-family: 'Noto Serif'` cứng. Noto Serif không còn được tải nên chỗ này tạm hiện bằng serif mặc định của máy | R05 |
| `Chat/*` | palette `mai-*`, `AnimatedBackground` (nền tối — xem Q3 trong R00) | R05 |
| `app/page.tsx:15-21` `SceneFallback` | `bg-[#f5f3ef]` (nền, giữ), `#c9a76d`, `#0f3a2c` | R05/R07 |
| `app/loading.tsx` | `#0f3a2c`, `#c9a76d`, `#6b6254`, gradient nền (giữ). Brief yêu cầu bỏ hoặc giới hạn ≤ 600ms | R07 |
| `app/auth/*` | ~60 class màu mặc định | R05 |
| `globals.css` | `.sync-indicator` (teal/cam/tím — không component nào dùng), khối "DARK THEME" cũ `--brand-gold...`, `.passport-map-container`, palette `--chat-*` | R05 / dọn ở R07 |
| `app/admin/*` | ~500 class | Ngoài phạm vi redesign khách |
