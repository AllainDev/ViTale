# TASK-V3-15 — Đồng bộ UI: Búp bê, Hồ sơ, màn chờ, màn khoá — "bớt AI"

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 |
| Phụ thuộc | V3-14 |
| Effort | H — 4 commit (mỗi màn 1 commit), dừng gửi ảnh sau mỗi màn |
| Xử lý | E11 |
| Skill | `design-system`, `frontend-a11y`, `react-patterns` (+ `frontend-design` nếu có) |

## 1. Mục tiêu (kiểm được)
4 màn dùng cùng token/component (`components/ui/*`, `globals.css`) và tick đủ `STYLE-CHECKLIST.md`; không tràn ngang ở 320 px; Lighthouse Accessibility ≥ 95 từng màn.

## 2. Hiện trạng (agent mở từng file, ghi lệch so với checklist vào báo cáo TRƯỚC khi sửa)
| Màn | File chính |
|---|---|
| Búp bê | `components/dolls/DollsScreen.tsx`, `DollList.tsx`, `DollCard.tsx`, `FeaturedDoll.tsx`, `DollDetail.tsx`, `DollGallery.tsx`, `DollFacts.tsx`, `DollOutfit.tsx`, `HowSheTalks.tsx`, `GiftBand.tsx` |
| Hồ sơ (thông tin cá nhân) | `components/auth/ProfileScreen.tsx` (+ `AuthScreen.tsx` cho đồng bộ) |
| Màn chờ | `components/site/BrandLoader.tsx`, `SceneFallback.tsx`, `app/loading.tsx`, `components/LoadingSpinner.tsx` |
| Màn khoá | `components/Chat/GuestLockOverlay.tsx`, `GuestQuotaBanner.tsx`, phần khoá trong `Canvas.tsx` (icon `Bot` từ lucide — bỏ) |

## 3. Yêu cầu từng màn
**Búp bê**: búp bê nổi bật to, các búp bê khác nhỏ hơn (không lưới thẻ đều); một búp bê = một sản phẩm kèm phụ kiện (không phải biến thể để chọn); nút "Liên hệ mua" ⇒ `/{lang}/contact?type=order&doll=<slug>` (form điền sẵn — kiểm `contactAutoFill.ts`); `UnlockGuide` (V3-14) dưới búp bê.
**Hồ sơ**: 2 cột desktop / 1 cột mobile: thẻ hồ sơ (avatar, tên, email, ngôn ngữ) · "Búp bê của tôi" (ảnh nhỏ + "Gặp trong 3D") · lối tắt Hộ chiếu số · bảo mật (đổi mật khẩu, phiên đăng nhập) · "Phiếu yêu cầu của tôi" + trạng thái. Ô nhập `NeuInput`, nhãn trên ô, lỗi dưới ô, nút Lưu chỉ bật khi có thay đổi. Xoá tài khoản: hộp xác nhận gõ "XÓA"/"DELETE".
**Màn chờ**: thay vòng quay chung chung bằng nét vẽ nón quai thao/bóng Nàng Tấm tự vẽ (`stroke-dashoffset`) + **tiến độ tải model thật** (từ loader của three/drei, `useProgress`) + một câu văn hoá ngắn đổi mỗi 4 s (song ngữ theo trang). Danh sách/chi tiết dùng skeleton thay vì quay toàn trang. Quá 20 s ⇒ thông báo + nút thử lại.
**Màn khoá**: nền mờ kính, ổ khoá nét mảnh, tiêu đề nói rõ lý do theo `mode` (V3-08): khách ⇒ "Đăng nhập để trò chuyện"; hết 5 câu ⇒ "Quét mã QR trên thẻ câu chuyện để trò chuyện không giới hạn"; kèm `UnlockGuide compact`. Giọng ấm, không chữ đỏ cảnh báo.

## 4. Phạm vi file
Các file ở bảng mục 2 + `lib/locales/en.ts`, `vi.ts` + test trong `__tests__` tương ứng. Không tạo component nền mới nếu `components/ui/*` đã có cái tương đương.

## 5. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| build + test | PASS |
| Lighthouse (Chrome DevTools, mobile) từng màn | Accessibility ≥ 95 |
| Ảnh trước/sau 4 màn × 375/1280 × EN/VI trong báo cáo | có |

## 6. Commit (4 lần)
`style(dolls): V3-15 …` · `style(profile): V3-15 …` · `style(loading): V3-15 …` · `style(lock): V3-15 …`
