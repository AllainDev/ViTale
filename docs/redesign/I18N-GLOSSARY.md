# ViTale — Quy ước & thuật ngữ song ngữ EN / VI

Cập nhật: 2026-09-27. Áp dụng cho mọi màn khách (không gồm `/admin`).

## Cách làm
- Mọi chữ khách nhìn thấy (nội dung, nút, placeholder, `aria-label`, `alt`, thông báo lỗi, toast, tiêu đề tab) nằm trong
  `frontend/src/lib/locales/vi.ts` và `en.ts`. **Không viết cứng chữ trong component**, không dùng `language === 'vi' ? … : …`.
- `vi.ts` định nghĩa cấu trúc key; `en.ts` có kiểu `Messages` ⇒ TypeScript báo lỗi nếu thiếu/thừa key.
- Dùng trong component: `const t = getTranslation(language)` rồi `t.home.viewAll`; ở chỗ chỉ có biến string: `tr(language).chat.send`.
- Chuỗi có biến: viết `{ten}` trong bản dịch và gọi `format(t.toasts.dollCollected, { name })`. Không ghép câu bằng `+`.
- Test `src/lib/__tests__/i18n.test.ts` kiểm: hai bản đủ key như nhau, không có chuỗi rỗng, bản EN không lẫn tiếng Việt
  (trừ tên riêng / dòng viết tay / `[CẦN XÁC NHẬN]`), tên thương hiệu viết đúng "ViTale".
- Ngôn ngữ mặc định cho khách mới: **tiếng Anh** (`DEFAULT_LANGUAGE`). Lựa chọn EN/VI được nhớ (`localStorage.vitale_language`),
  `<html lang>` đổi theo. Khung chat dùng chung ngôn ngữ với site (không còn khoá `vitale_chat_lang` riêng).
- Metadata (tiêu đề tab, mô tả chia sẻ): tiếng Anh, `og:locale = en_US`, `alternateLocale = vi_VN`.

## Văn phong
- **EN:** sentence case ("Send message", không "Send Message"), câu ngắn, cụ thể. Dấu ba chấm dùng `…`.
  Không dùng: "Awakened by algorithms", "seamlessly", "bespoke", "curated" lặp lại, "Michelin".
- **VI:** viết hoa chữ đầu câu và tên riêng; "hoá/khoá/huỷ" (dấu đặt trên nguyên âm chính), xưng "bạn" – "mình/chúng mình".
- Tên riêng giữ dấu tiếng Việt ở cả hai bản: **H'Mông, Ê Đê, Thái, Kinh, Hoàn Kiếm, phở**. Tên thành phố dùng tên tiếng Anh quen thuộc
  trong bản EN: Hanoi, Ho Chi Minh City, Da Nang.
- Giá: `formatVnd` — EN `850,000 ₫`, VI `850.000 ₫`. Không "850k".

## Thuật ngữ
| Tiếng Việt | English | Ghi chú |
|---|---|---|
| ViTale | ViTale | Luôn viết đúng hoa/thường như vậy (không "VITALE") |
| Búp bê | Doll(s) | Mục menu: "Búp bê" / "Dolls" |
| Bộ sưu tập | Collection | |
| Hộ chiếu AI | AI Passport | Tên tính năng — viết hoa "AI Passport" |
| Hướng dẫn viên 3D | 3D Guide | Trước đây lẫn "Trợ lý 3D", "3D Assistant" |
| Mai | Mai | Tên nhân vật hướng dẫn viên. Bỏ "Nàng Mai", "Tô Nữ" |
| Con dấu | Stamp | |
| Check-in | Check in (động từ) / check-in (danh từ) | |
| Cấp độ / Lên cấp | Level / Level up | |
| Huy hiệu | Badge | |
| Thành tựu | Achievements | |
| Thưởng búp bê | Doll bonus | |
| Quét QR búp bê | Scan doll QR | |
| Đăng nhập / Đăng ký / Đăng xuất | Sign in / Sign up / Log out | Không dùng "Login", "Register" |
| Hồ sơ của tôi | My profile | |
| Liên hệ | Contact | |
| Trang chủ | Home | |
| Hỏi giá / Liên hệ (khi không có giá) | Ask us | |

## Chưa song ngữ được (cần backend / dữ liệu)
- Tên và mô tả sản phẩm từ API: DB chỉ có 1 trường `Name`, 1 `Description` ⇒ hiện nguyên văn ở cả hai ngôn ngữ.
  Danh mục tĩnh dự phòng (`data.ts`) đã có `vietnameseTitle`, `descVi`, `badgeVi`.
- Thông báo lỗi trả về từ server (tiếng Anh) — bản VI dịch các lỗi đăng nhập/đăng ký đã biết (`translateAuthError`), lỗi khác hiện nguyên văn.
- Tên địa điểm check-in, nội dung câu chuyện từ API.
- Câu trả lời của Mai: theo ngôn ngữ đang chọn (gửi kèm `language` lên API).

## Mã chết (không hiển thị, chưa dịch)
`Chat/GlassChatPanel`, `MessageBubble`, `PersonaIndicator`, `VoiceInput`, `LanguageToggle`, `SuggestionChips`, `ThemeToggle`,
`VoiceRecorder`, `lib/audioUploader`, `LoadingSpinner`, `ErrorMessage`, `XpProgressBar`, thư mục `src/dictionaries/` — không được
màn nào dùng. Đề xuất xoá ở R07.
