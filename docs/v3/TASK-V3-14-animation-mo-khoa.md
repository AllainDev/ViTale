# TASK-V3-14 — Animation hướng dẫn mở khoá búp bê (đặt dưới búp bê)

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 |
| Phụ thuộc | V3-07 |
| Effort | M |
| Skill | `design-system`, `frontend-a11y` |

## 1. Mục tiêu (kiểm được)
Người mua hiểu trong ~8 giây: **mua hộp → mở hộp lấy thẻ câu chuyện → quét mã QR trên thẻ → Nàng Tấm hiện trong 3D**.
1. Khối `UnlockGuide` dưới búp bê ở trang chi tiết búp bê (`/{lang}/dolls?doll=…`) và trang danh sách; bản thu gọn (`compact`) dùng ở màn khoá chat (V3-15).
2. 4 cảnh vẽ nét (SVG line-art theo token màu, nét 1.5 px, không gradient): (1) nắp hộp mở; (2) thẻ trượt lên, lật mặt sau có QR; (3) điện thoại tiến tới, vạch quét chạy lên xuống, khung QR nháy; (4) màn hình điện thoại hiện bóng Nàng Tấm + ổ khoá bật mở. Lặp ~8 s/vòng.
3. Dưới hình: 4 bước có số + chữ ngắn, bước đang chạy đậm hơn; bấm 1 bước ⇒ nhảy tới cảnh đó và tạm dừng. Câu đúng thực tế: "Mã QR nằm trên thẻ câu chuyện trong hộp quà" / "The QR code is on the story card inside the gift box" (KHÔNG phải trên váy).
4. Nút dưới cùng: "Quét mã ngay" / "Scan now" ⇒ mở máy quét đang có (`QRScanner`); chưa đăng nhập ⇒ đăng nhập trước, giữ ý định.
5. Chỉ chạy khi trong khung nhìn (`IntersectionObserver`), dừng khi tab ẩn; giảm chuyển động ⇒ 4 hình tĩnh xếp hàng.

## 2. Hiện trạng
- Trang búp bê: `components/dolls/DollDetail.tsx`, `DollInTheBox.tsx` (ảnh "trong hộp" + checklist phụ kiện), `UnlockCelebration.tsx`, `StickyAskBar.tsx`.
- Ảnh thật có sẵn: `public/images/dolls/nang-tam/nang-tam-trong-hop.webp`; ảnh thiệp: `Claude outputs/thiep-nang-tam-EN-VI.png` (tham khảo hình dáng thẻ, KHÔNG copy vào repo).
- GSAP có sẵn (`journey/motion.ts`). Máy quét: `components/QRScanner.tsx` + `?scan=1` trên màn Trợ lý.

## 3. Phạm vi file
TẠO `components/dolls/UnlockGuide.tsx`, `components/dolls/unlockGuideScenes.tsx` (SVG), test `components/dolls/__tests__/UnlockGuide.test.tsx`. SỬA `DollDetail.tsx`, `DollsScreen.tsx` hoặc `DollList.tsx` (chỗ đặt), `lib/locales/en.ts`, `vi.ts`.

## 4. Các bước
1. Vẽ 4 cảnh SVG inline (viewBox chung 320×240), các phần chuyển động có `data-part` để GSAP chọn.
2. Một `gsap.timeline({ repeat: -1 })` cho 4 cảnh; `onUpdate` cập nhật bước đang chạy; bấm bước ⇒ `timeline.seek(label).pause()`; nút phát lại.
3. `role="img"` + `aria-label` mô tả 4 bước; chữ các bước là text thật.
4. Không Lottie, không video, không thư viện mới.

## 5. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| build + test | PASS |
| DevTools Performance khi đang chạy | chỉ composite/paint nhỏ, không layout liên tục |
| Bật "Reduce motion" | 4 hình tĩnh |
| `STYLE-CHECKLIST.md` | tick đủ |

## 6. Commit
`feat(dolls): V3-14 animation hướng dẫn mở khoá búp bê`
