# TASK-V4-19 — Thanh toán P6: hiệu ứng mở khoá & chúc mừng mới (dùng chung QR + mua online) — có bước duyệt

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 (Thanh toán) |
| Phụ thuộc | V4-18 |
| Effort | M |
| Xử lý | `10-THANH-TOAN-PREMIUM.md` P6, quyết định D7 |
| Skill | `design-system` (+ `frontend-design` nếu máy có), `react-patterns`, `frontend-a11y`, `react-testing` |

## 1. Mục tiêu (kiểm được)
1. **Bước 1 (DỪNG chờ duyệt)**: bản xem thử chạy được + video ngắn cho chủ dự án duyệt **trước** khi thay vào site.
2. Sau duyệt: 1 thành phần `UnlockCelebration` mới dùng ở 3 chỗ: quét QR (`ScanClient`), quay về PayPal / QR `paid` (V4-18), hiệu ứng `unseen` (V4-18).
3. ≤ 4 giây; chạm/bấm/phím `Esc` để bỏ qua (nhảy tới khung cuối); `prefers-reduced-motion` ⇒ hiện thẳng khung cuối, không chuyển động; không thêm thư viện mới (dùng CSS keyframes hoặc `gsap` đã có).
4. Đọc được bằng trình đọc màn hình: vùng `role="status"` `aria-live="polite"` đọc "Chúc mừng! …"; nút "Trò chuyện với Nàng Tấm" nhận focus khi hiệu ứng xong.

## 2. Hiện trạng (đã xác minh)
- `frontend/src/components/dolls/UnlockCelebration.tsx`: ảnh bìa tròn 160 px + `HeritageStamp` (`components/ui/HeritageStamp.tsx`, `animate` scale 1.15 → 1, 200 ms), props `{ doll: OwnedDoll; language; caption }`. Dùng ở `app/scan/ScanClient.tsx:116` (kèm nút "meetNow" ở ngoài).
- Ảnh Nàng Tấm sẵn có: `public/images/dolls/nang-tam/nang-tam-trong-hop.webp` (ảnh bìa sản phẩm trong seeder), `nang-tam-non-quai-thao.webp`, …
- Bảng màu, font: `app/globals.css` (biến màu `hong-phan`, `muc`, `chu-phu`…, font `font-heading`); đã có nhiều khối `@media (prefers-reduced-motion: reduce)`.
- `package.json`: có `gsap` + `@gsap/react`; **không** có `framer-motion`.

## 3. Phạm vi file
Bước 1 (**không commit gì**): tạo tạm `frontend/src/app/dev-celebration/page.tsx` + bản nháp thành phần, chạy bằng `npm run dev`, quay video vào thư mục ngoài repo (gửi cho chủ dự án). Xoá trang tạm trước khi làm bước 2.
Bước 2: `components/dolls/UnlockCelebration.tsx` (viết lại), `app/scan/ScanClient.tsx`, các chỗ V4-18 gọi hiệu ứng, `app/globals.css` (keyframes nếu dùng CSS), `lib/locales/en.ts`, `vi.ts`, test.

## 4. Các bước
### Bước 1 — bản xem thử (DỪNG chờ duyệt)
1. Kịch bản (≈ 3,5 giây): (0–0,6 s) nền mờ dần + thẻ Nàng Tấm (ảnh `nang-tam-trong-hop.webp`, khung bo góc, viền giấy dó) trượt lên; (0,6–1,2 s) con dấu "đã mở khoá" (dùng lại `HeritageStamp`) đóng xuống thẻ, rung nhẹ; (1,2–3,0 s) cánh hoa sen / mảnh giấy dó rơi nhẹ (12–18 mảnh, CSS, không canvas); (1,4 s) chữ "Chúc mừng!" / "Congratulations!" + dòng phụ; (3,0 s) nút "Trò chuyện với Nàng Tấm" / "Chat with Nàng Tấm" hiện.
2. Dòng phụ: QR ⇒ "Búp bê của bạn đã được mở khoá" / "Your doll is unlocked"; QR đã sở hữu từ trước ⇒ dùng chuỗi `t.scan.alreadyOwned` hiện có; online ⇒ "Premium đến {ngày}" / "Premium until {date}" (ngày theo giờ VN, định dạng theo ngôn ngữ).
3. Trang dev hiện 4 nút: QR mới · QR đã có · Online · Bật/tắt giả lập giảm chuyển động.
4. Quay video (Playwright `recordVideo`, khung 390×844 và 1440×900) 4 trường hợp; ghi lại cả lúc bấm bỏ qua.
5. Gửi báo cáo + video, **DỪNG**. Chủ dự án sửa ý ⇒ làm lại bước 1.

### Bước 2 — thay vào site (sau khi duyệt)
6. Props mới: `{ variant: 'qr' | 'qr-owned' | 'online'; language: 'en' | 'vi'; imageUrl?: string | null; name: string; premiumUntil?: string; onContinue: () => void }` — QR truyền ảnh/tên búp bê từ `OwnedDoll`; online truyền ảnh mặc định `/images/dolls/nang-tam/nang-tam-trong-hop.webp` và tên "Nàng Tấm".
7. `ScanClient`: thay khối hiện tại bằng hiệu ứng mới; nút "meetNow" cũ chuyển thành `onContinue` (giữ `goToAssistant(doll.productId)`).
8. V4-18: thay `UnlockCelebration` tạm bằng bản mới, `onContinue` ⇒ về màn Nàng Tấm (`pathFor(lang, 'assistant')`).
9. Kiểm `git status`: không còn `app/dev-celebration/`.

## 5. Test
- Jest: `variant` ⇒ đúng dòng phụ EN/VI; `matchMedia('(prefers-reduced-motion: reduce)')` = true ⇒ nút "Trò chuyện" có ngay; bấm bỏ qua / `Esc` ⇒ nút hiện ngay; nút gọi `onContinue`; có vùng `role="status"`.
- Test `ScanClient` hiện có PASS (sửa selector nếu đổi chữ — không đổi hành vi).
- Playwright hiện có cho quét QR (nếu có) PASS.

## 6. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `npm test -- UnlockCelebration ScanClient` | PASS |
| `scripts/verify.ps1` | PASS |
| Tay iPhone Safari: quét mã KIỂM THỬ | Hiệu ứng mượt, không giật, chạm bỏ qua được |

## 7. Việc chủ dự án làm tay
Duyệt video bước 1 (trả lời "duyệt" hoặc góp ý cụ thể). Deploy FE sau bước 2.

## 8. Commit
Bước 1 không commit (chỉ báo cáo). Bước 2: `feat(ui): V4-19 hiệu ứng mở khoá & chúc mừng mới cho quét QR và mua Premium`
