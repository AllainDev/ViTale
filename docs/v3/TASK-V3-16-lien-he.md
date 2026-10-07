# TASK-V3-16 — Liên hệ: thêm Facebook/TikTok, rà form

| Mục | Giá trị |
|---|---|
| Giai đoạn | 3 |
| Phụ thuộc | V3-07 |
| Effort | L |
| Xử lý | E7 |
| Skill | `frontend-a11y`, `react-testing` |

## 1. Mục tiêu (kiểm được)
1. `lib/contactInfo.ts` là nguồn duy nhất, có thêm `CONTACT_FACEBOOK_URL`, `CONTACT_TIKTOK_URL` (giá trị ở E7). Trang Liên hệ + footer hiện icon Facebook, TikTok (SVG đơn sắc theo token, `aria-label`, `target="_blank" rel="noopener noreferrer"`). Không có link ⇒ không hiện icon.
2. Mobile: hàng nút lớn (Gọi · Email · Facebook · TikTok) ở đầu trang, form bên dưới. Desktop: 2 cột (thông tin trái, form phải trong `GlassCard`).
3. Form (đã có từ V14/V30) được rà lại: lỗi hiện dưới từng ô + focus vào ô lỗi đầu tiên; nút Gửi khoá khi đang gửi (chống gửi 2 lần); gửi lỗi ⇒ giữ nguyên nội dung đã nhập; thành công ⇒ mã phiếu `VT-XXXXXX`. SĐT nhận số quốc tế (khách nước ngoài).

## 2. Hiện trạng
`lib/contactInfo.ts` (email, phone); `components/contact/ContactScreen.tsx`, `contactForm.ts`; `components/contactAutoFill.ts`; `components/site/SiteFooter.tsx`; e2e `contact-request.spec.ts`.
lucide-react bản đang dùng có thể không có icon thương hiệu ⇒ dùng SVG path chính thức đơn sắc, đặt trong `components/ui/SocialIcons.tsx`.

## 3. Phạm vi file
`lib/contactInfo.ts`, `components/contact/ContactScreen.tsx`, `contactForm.ts` (nếu cần), `components/site/SiteFooter.tsx`, TẠO `components/ui/SocialIcons.tsx`, `lib/locales/en.ts`, `vi.ts`, test liên quan.

## 4. Kiểm chứng
| Lệnh | Mong đợi |
|---|---|
| `grep -rn "facebook.com/profile.php" frontend/src` | chỉ trong `contactInfo.ts` |
| build + test + `npx playwright test e2e/contact-request.spec.ts` | PASS |

## 5. Commit
`feat(contact): V3-16 Facebook/TikTok + rà form liên hệ`
