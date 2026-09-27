# R06 — Chuẩn hoá song ngữ EN / VI — Báo cáo

Ngày: 2026-09-27 · Phạm vi: toàn bộ màn khách (không gồm `/admin`, theo quyết định của chủ dự án) · Quy ước: `I18N-GLOSSARY.md`.

## Đã làm
- **Cấu trúc mới:** `src/lib/locales/vi.ts` + `en.ts` (kiểu `Messages` ⇒ TypeScript bắt buộc đủ key). `lib/i18n.ts` còn `getTranslation`, `tr`, `format`, `DEFAULT_LANGUAGE = 'en'`.
- **Mặc định tiếng Anh** cho khách mới; lựa chọn EN/VI được nhớ; `<html lang>` đổi theo; metadata tiếng Anh (`og:locale en_US`, `alternateLocale vi_VN`).
- **Một nguồn ngôn ngữ:** khung chat dùng `LanguageContext` (bỏ khoá riêng `vitale_chat_lang`).
- **Chuyển ~150 chuỗi** viết cứng / `language === 'vi' ? … : …` vào locales: Canvas (trang chủ, bộ sưu tập, cổng Hộ chiếu/Hướng dẫn viên, liên hệ, hồ sơ, toast), PassportView, RegionPanel, AchievementsView (huy hiệu), CheckinResultModal, QRScanner, AvatarRenderer, khung chat (AvatarStage, ChatHistoryDrawer, CompanionChatOverlay, CompanionControls, CompanionInput, CompanionTopBar, TableRenderer, ChatContext), `loading.tsx`, `page.tsx`, `/auth/callback`, `/auth/facebook/callback`.
- **Thống nhất thuật ngữ:** Sign in / Sign up / Log out (bỏ Login/Register), 3D Guide / Hướng dẫn viên 3D (bỏ 3D Assistant / Trợ lý 3D), nhân vật là **Mai** (bỏ "Nàng Mai", "Nàng Tô Nữ"), ViTale (bỏ VITALE), sentence case cho EN, "hoá/khoá/huỷ" cho VI, dấu `…`.
- **Bỏ câu sáo rỗng:** "Awakened by algorithms", "Seamlessly…", "bespoke/Michelin".
- **Giá** ở trang chủ + bộ sưu tập qua `displayVnd` theo ngôn ngữ (EN `850,000 ₫`, VI `850.000 ₫`); không có giá ⇒ "Ask us / Liên hệ".
- **Dữ liệu tĩnh dự phòng** (`data.ts`): thêm `descVi`, `badgeVi`; nhãn "Featured" từ API dịch thành "Nổi bật".
- **Không bịa thông tin:** số điện thoại và địa chỉ giả ở trang Liên hệ ("+84 24 3824 0000", "123 Tranquil Lane") đổi thành `[CẦN XÁC NHẬN]`.
- **Test mới** `lib/__tests__/i18n.test.ts`: hai bản đủ key, không chuỗi rỗng, bản EN không lẫn tiếng Việt, tên ViTale đúng.
- e2e `showcase.spec.ts`: cập nhật tiêu đề trang Bộ sưu tập mới.

## Kiểm tra
| Hạng mục | Kết quả |
|---|---|
| tsc | 0 lỗi |
| lint | 0 error, 63 warning (không thêm mới) |
| jest | 24 suite / 147 test pass |
| build | PASS |
| Duyệt 6 màn (trang chủ, bộ sưu tập, liên hệ, đăng nhập, cổng Hộ chiếu, cổng Hướng dẫn viên) ở chế độ EN, VI và khách mới | EN: không còn câu tiếng Việt (trừ tên riêng, dòng viết tay, `[CẦN XÁC NHẬN]`); VI: toàn tiếng Việt; khách mới ⇒ EN; `<html lang>` đúng; không lỗi console |

## Còn lại (ngoài khả năng frontend)
Tên/mô tả sản phẩm, tên địa điểm check-in, nội dung câu chuyện và lỗi từ server chỉ có một ngôn ngữ trong DB — cần thêm trường song ngữ ở backend. Chi tiết trong `I18N-GLOSSARY.md`.
