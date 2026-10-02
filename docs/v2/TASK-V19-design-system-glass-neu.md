# TASK-V19 — Design system "kính mờ + nổi khối mềm" (glassmorphism + neumorphism) cho trang khách

| Mục | Giá trị |
|---|---|
| Giai đoạn | 4 |
| Phụ thuộc | V02 |
| Effort | M |
| Xử lý | D9, N-20 |

## 1. Mục tiêu (kiểm được)
1. Có bộ token + class tiện ích + component UI dùng chung cho phong cách D9, đặt ở MỘT chỗ (`globals.css` + `components/ui/`).
2. Giữ nguyên nền (`AppBackground`), bảng màu, font Fraunces/Nunito/Dancing Script — chỉ thêm "chất liệu" bề mặt.
3. Đạt tương phản: chữ ≥ 4.5:1, viền ô nhập/nút phụ ≥ 3:1 (WCAG 1.4.11), có phương án khi không hỗ trợ `backdrop-filter` và khi bật giảm trong suốt.
4. `DESIGN-BRIEF.md` cập nhật quyết định D9 (thay điều cấm glassmorphism).
5. Trang mẫu `/?screen=…` CHƯA đổi ở task này (V20–V23 áp dụng) — trừ trang 404/lỗi của V02 đổi sang class mới làm ví dụ.

## 2. Phạm vi file
SỬA: `frontend/src/app/globals.css` (thêm khối "V19 SURFACES" ở CUỐI file, không sửa khối cũ), `docs/redesign/DESIGN-BRIEF.md` (mục 2 + thêm mục 11),
`frontend/src/components/ui/Button.tsx` (thêm biến thể, KHÔNG đổi API cũ), `frontend/src/app/not-found.tsx`, `frontend/src/app/error.tsx`
TẠO: `frontend/src/components/ui/GlassCard.tsx`, `NeuInput.tsx` (gồm `NeuInput`, `NeuTextarea`, `NeuSelect`), `Field.tsx` (label + hint + lỗi), `SegmentedControl.tsx`, `Chip.tsx`,
`frontend/src/components/ui/__tests__/surfaces.test.tsx`, `docs/v2/V19-STYLE-GUIDE.md`
Trang xem thử (dev): `frontend/src/app/style-guide/page.tsx` — chỉ render khi `process.env.NODE_ENV !== 'production'` (production ⇒ `notFound()`).

## 3. Token & class (dán vào cuối `globals.css`)
```css
/* ── V19 SURFACES — glass + neumorphism (D9) ───────────────────────────── */
:root {
  --glass-bg: rgba(255, 255, 255, 0.58);
  --glass-bg-strong: rgba(255, 255, 255, 0.78);
  --glass-border: rgba(255, 255, 255, 0.72);
  --glass-shadow: 0 10px 40px -16px rgba(184, 58, 114, 0.22), 0 2px 8px -4px rgba(43, 39, 35, 0.08);
  --glass-blur: 18px;
  --neu-surface: #F7F1EA;
  --neu-light: rgba(255, 255, 255, 0.95);
  --neu-dark: rgba(166, 128, 110, 0.32);
  --neu-edge: #8C7772;          /* viền ô nhập: 3.75:1 trên --neu-surface (≥ 3:1) */
  --focus-ring: 0 0 0 3px rgba(184, 58, 114, 0.35);
}
.glass {
  background: var(--glass-bg);
  -webkit-backdrop-filter: blur(var(--glass-blur)) saturate(140%);
  backdrop-filter: blur(var(--glass-blur)) saturate(140%);
  border: 1px solid var(--glass-border);
  box-shadow: var(--glass-shadow), inset 0 1px 0 rgba(255, 255, 255, 0.65);
  border-radius: 24px;
}
.glass-strong { background: var(--glass-bg-strong); }
.glass-tint-pink { background: linear-gradient(160deg, rgba(252, 232, 239, 0.75), rgba(255, 255, 255, 0.55)); }
.neu-raised {
  background: var(--neu-surface);
  box-shadow: 6px 6px 14px var(--neu-dark), -6px -6px 14px var(--neu-light);
  border: 1px solid rgba(255, 255, 255, 0.6);
}
.neu-raised:hover { box-shadow: 8px 8px 18px var(--neu-dark), -8px -8px 18px var(--neu-light); }
.neu-pressed, .neu-raised:active, .neu-raised[aria-pressed="true"], .neu-raised[aria-checked="true"] {
  box-shadow: inset 4px 4px 10px var(--neu-dark), inset -4px -4px 10px var(--neu-light);
}
.neu-inset {
  background: var(--neu-surface);
  box-shadow: inset 3px 3px 8px var(--neu-dark), inset -3px -3px 8px var(--neu-light);
  border: 1px solid var(--neu-edge);
}
.neu-inset:focus-within, .neu-inset:focus { outline: none; box-shadow: inset 3px 3px 8px var(--neu-dark), inset -3px -3px 8px var(--neu-light), var(--focus-ring); }
.neu-inset[aria-invalid="true"] { border-color: var(--color-do-son); }
/* Dự phòng: không có backdrop-filter hoặc người dùng muốn giảm trong suốt */
@supports not ((backdrop-filter: blur(1px)) or (-webkit-backdrop-filter: blur(1px))) {
  .glass { background: rgba(255, 251, 247, 0.96); }
}
@media (prefers-reduced-transparency: reduce) {
  .glass, .glass-strong, .glass-tint-pink { background: #FFFBF7; backdrop-filter: none; -webkit-backdrop-filter: none; }
}
@media (prefers-contrast: more) {
  .glass { border-color: var(--neu-edge); }
  .neu-raised { border-color: var(--neu-edge); }
}
```
Quy tắc dùng (ghi vào `V19-STYLE-GUIDE.md` và DESIGN-BRIEF mục 11):
| Thành phần | Chất liệu |
|---|---|
| Khối nội dung lớn, thẻ, form, modal, header khi cuộn, bottom sheet | `.glass` (modal/header: `.glass-strong`) |
| Nút CHÍNH (hành động quan trọng nhất mỗi màn) | Nền đặc `bg-hong-sen text-white` + bóng mềm `shadow-[0_8px_20px_-8px_rgba(184,58,114,0.55)]` — KHÔNG neumorphism (cần tương phản) |
| Nút phụ, chip, segmented, toggle, nút icon | `.neu-raised` (đang chọn ⇒ `aria-pressed`/`aria-checked` ⇒ lõm) |
| Ô nhập, textarea, select | `.neu-inset` |
| Chữ trên kính | `text-muc` tiêu đề/nội dung, `text-chu-phu` phụ. Không đặt chữ trên kính trực tiếp lên ảnh nhiều chi tiết (thêm lớp `.glass-strong`) |
| Bo góc | kính 24 px, nút 999 px, ô nhập 16 px, chip 999 px |
| Tối đa | 2 lớp kính chồng nhau; không lồng `.neu-raised` trong `.neu-raised` |

## 4. Component
- `GlassCard({ as='section', strong?, tint?: 'none'|'pink', padding?: 'sm'|'md'|'lg', className, children })` ⇒ class `glass` (+ `glass-strong` / `glass-tint-pink`), padding 16/24/32 px.
- `Button`: thêm `variant: 'primary' | 'neu' | 'ghost'` (giữ biến thể cũ làm mặc định — đọc file để biết tên). `neu` = `neu-raised rounded-full px-5 h-11 text-muc font-semibold`. Mọi biến thể: `min-h-[44px]`, `focus-visible:shadow-[var(--focus-ring)]`, `disabled:opacity-60 disabled:cursor-not-allowed`.
- `NeuInput` (forwardRef, nhận mọi prop của input) ⇒ `neu-inset rounded-2xl h-12 px-4 w-full text-muc placeholder:text-chu-phu/70`; `NeuTextarea` min-h 140; `NeuSelect` có mũi tên SVG.
- `Field({ label, hint?, error?, required?, children })` — tạo `id` bằng `useId()`, nối `htmlFor`, `aria-describedby` (hint + error), `aria-invalid` khi có error, dấu `*` có `aria-hidden` + chữ "(bắt buộc)" ẩn cho trình đọc màn hình (lấy từ i18n `ui.required`).
- `SegmentedControl({ options: {value,label,icon?}[], value, onChange, ariaLabel })` — `role="radiogroup"`, phím mũi tên, mỗi nút `.neu-raised` + `aria-checked`.
- `Chip({ selected?, onClick?, children })` — `.neu-raised rounded-full px-4 h-9 text-sm`.

## 5. DESIGN-BRIEF
Mục 2: thay câu "KHÔNG phải: … glassmorphism …" thành "KHÔNG phải: bóng bẩy công nghệ, neon, 'luxury' vàng ánh kim, landing page SaaS. Kính mờ và nổi khối mềm được dùng theo quy tắc mục 11 (quyết định D9, 2026-10-02)."
Thêm mục 11 "Chất liệu bề mặt (D9)" = bảng ở mục 3 + đoạn CSS token + quy tắc tương phản/dự phòng.

## 6. Test
`surfaces.test.tsx`: `Field` gắn đúng `htmlFor`/`id`, có `aria-invalid` + `aria-describedby` chứa id lỗi khi có `error`; `SegmentedControl` ←/→ đổi lựa chọn và gọi `onChange`; `Button variant="neu"` có class `neu-raised`.
Kiểm tương phản bằng script (chạy, dán kết quả vào báo cáo):
```bash
node -e "const L=h=>{const c=[0,2,4].map(i=>parseInt(h.slice(i+1,i+3),16)/255).map(v=>v<=0.03928?v/12.92:((v+0.055)/1.055)**2.4);return 0.2126*c[0]+0.7152*c[1]+0.0722*c[2]};const C=(a,b)=>{const[x,y]=[L(a),L(b)].sort((p,q)=>q-p);return((x+0.05)/(y+0.05)).toFixed(2)};for(const [f,b] of [['#2B2723','#F7F1EA'],['#6B5A58','#F7F1EA'],['#B83A72','#F7F1EA'],['#8C7772','#F7F1EA'],['#FFFFFF','#B83A72']])console.log(f,b,C(f,b))"
```
Mong đợi: 13.21, 5.80, 4.82, 3.75, 5.40 (xấp xỉ).

## 7. Kiểm chứng
| Thao tác | Mong đợi |
|---|---|
| `npx tsc --noEmit && npm run lint && npm test -- surfaces && npm run build` | PASS |
| `npm run dev` → `/style-guide` | thấy đủ: GlassCard 3 kiểu, 3 biến thể nút, ô nhập thường/lỗi/disabled, segmented, chip, trên nền site thật |
| Chrome DevTools → Rendering → "prefers-reduced-transparency: reduce" | kính thành nền kem đặc, chữ vẫn đọc rõ |
| Firefox (ESR cũ không blur) hoặc tắt `backdrop-filter` trong DevTools | nền kính đặc 96% |
| Tab bàn phím qua mọi phần tử ở `/style-guide` | vòng focus hồng thấy rõ |

## 8. Commit
`feat(ui): V19 design system kính mờ + nổi khối mềm (token, class, component), cập nhật DESIGN-BRIEF`
