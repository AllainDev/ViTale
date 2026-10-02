# TASK-V24 — Song ngữ EN/VI toàn diện cho phần khách + test chặn chữ cứng

| Mục | Giá trị |
|---|---|
| Giai đoạn | 4 |
| Phụ thuộc | V23; **TASK-P10 (`docs/redesign/dolls/TASK-P10-diem-den-song-ngu.md`) phải xong TRƯỚC** — chạy P10 như một task riêng theo đúng file đó (commit riêng của P10), rồi mới làm V24 |
| Effort | M |
| Xử lý | Yêu cầu user #3; Dolls F7 (qua P10); N-18 |

## 1. Mục tiêu (kiểm được)
1. Test tự động chặn chữ hiển thị viết cứng trong component khách (JSX text, `placeholder`, `aria-label`, `alt`, `title`) — chạy trong `npm test`, đỏ khi có vi phạm.
2. Không còn vi phạm nào trong `src/components/**` và `src/app/**` (trừ `admin`, test, file dữ liệu được miễn).
3. Ngày giờ, số, tiền định dạng bằng MỘT helper theo ngôn ngữ.
4. Email gửi khách (xác minh, đặt lại mật khẩu, chào mừng, xác nhận phiếu V13) theo ngôn ngữ khách chọn lúc đăng ký/gửi phiếu.
5. Tiêu đề tab từng màn theo ngôn ngữ; `<html lang>` đúng (đã có — kiểm lại).
6. `I18N-GLOSSARY.md` cập nhật (Nàng Tấm thay Mai; thuật ngữ mới).

## 2. Phạm vi file
TẠO
- `frontend/src/lib/__tests__/noHardcodedText.test.ts`
- `frontend/src/lib/formatters.ts` (+ `__tests__/formatters.test.ts`)
- `backend/Infrastructure/Templates/Emails/Verification.en.html`, `Verification.vi.html`, `PasswordReset.en.html`, `PasswordReset.vi.html`, `Welcome.en.html`, `Welcome.vi.html` (tách từ 3 file cũ; xoá file cũ không đuôi ngôn ngữ)
SỬA
- Mọi component khách bị test 3.1 bắt lỗi (chỉ thay chữ cứng bằng `t.*`, thêm key vào `vi.ts`/`en.ts`)
- `frontend/src/lib/locales/vi.ts`, `en.ts`, `frontend/src/lib/useDocumentTitle.ts` (nếu cần), `frontend/src/components/Canvas.tsx` (tiêu đề tab theo màn)
- `backend/Application/Interfaces/Services/IEmailService.cs`, `backend/Infrastructure/Services/SmtpEmailService.cs` (+ tham số `string language`), `backend/WebApi/Controllers/AuthController.cs` (register nhận `language` tuỳ chọn `en|vi`, lưu vào `traveler.Preferences.preferredLanguage`; forgot/resend đọc ngôn ngữ đã lưu, mặc định `en`), DTO `RegisterRequest` (+ `Language`), validator (chỉ nhận `en`/`vi`), fake email trong test
- `frontend/src/components/account/AuthScreen.tsx` (gửi `language` khi đăng ký), các trang `/auth/forgot-password` (gửi `language`)
- `docs/redesign/I18N-GLOSSARY.md`

## 3. Các bước

### 3.1 Test chặn chữ cứng (`noHardcodedText.test.ts`)
```ts
import fs from 'fs';
import path from 'path';

const ROOT = path.join(__dirname, '..', '..');                 // src/
const SCAN_DIRS = ['components', 'app', 'context', 'hooks'];
const SKIP = [/[\\/]admin[\\/]/, /__tests__/, /\.test\.tsx?$/, /[\\/]locales[\\/]/, /[\\/]data[\\/]/, /vnMapData\.ts$/, /dollsFallback\.ts$/, /style-guide/];
// Chuỗi được phép (tên riêng / ký hiệu / thương hiệu)
const ALLOW = [/^ViTale$/, /^Google$/, /^Facebook$/, /^EN$/, /^VI$/, /^©/, /^[\d\s.,:%+×\-–—/|•·()]+$/, /^Nàng Tấm$/, /^[A-Z0-9-]{2,}$/];

function walk(dir: string): string[] {
  return fs.readdirSync(dir, { withFileTypes: true }).flatMap((d) => {
    const p = path.join(dir, d.name);
    if (SKIP.some((r) => r.test(p))) return [];
    return d.isDirectory() ? walk(p) : /\.tsx$/.test(d.name) ? [p] : [];
  });
}
const JSX_TEXT = />\s*([^<>{}\n]*[A-Za-zÀ-ỹ]{2,}[^<>{}\n]*)\s*</g;
const ATTR = /\b(placeholder|aria-label|alt|title)=["']([^"']*[A-Za-zÀ-ỹ]{2,}[^"']*)["']/g;

test('no hard-coded user-facing text in customer components', () => {
  const offenders: string[] = [];
  for (const dir of SCAN_DIRS) {
    const abs = path.join(ROOT, dir);
    if (!fs.existsSync(abs)) continue;
    for (const file of walk(abs)) {
      const src = fs.readFileSync(file, 'utf8').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '');
      for (const re of [JSX_TEXT, ATTR]) {
        re.lastIndex = 0;
        let m: RegExpExecArray | null;
        while ((m = re.exec(src))) {
          const text = (m[2] ?? m[1]).trim();
          if (!text || ALLOW.some((a) => a.test(text))) continue;
          if (/=>|&&|\?\s|className|return|const |import /.test(text)) continue; // mảnh code, không phải chữ
          offenders.push(`${path.relative(ROOT, file)}: "${text.slice(0, 60)}"`);
        }
      }
    }
  }
  expect(offenders).toEqual([]);
});
```
Chạy lần đầu sẽ đỏ với danh sách — sửa từng mục bằng `t.*`. Mục nào thật sự là tên riêng/ký hiệu ⇒ thêm vào `ALLOW` kèm comment lý do (KHÔNG thêm regex bắt quá rộng). Nếu regex bắt nhầm code (false positive) ⇒ tinh chỉnh bộ lọc "mảnh code", ghi vào báo cáo.

### 3.2 `formatters.ts`
```ts
export type Lang = 'en' | 'vi';
const LOCALE: Record<Lang, string> = { en: 'en-GB', vi: 'vi-VN' };
const TZ = 'Asia/Ho_Chi_Minh';
export const formatDate = (d: string | Date, lang: Lang) => new Intl.DateTimeFormat(LOCALE[lang], { day: 'numeric', month: 'long', year: 'numeric', timeZone: TZ }).format(new Date(d));
export const formatDateTime = (d: string | Date, lang: Lang) => new Intl.DateTimeFormat(LOCALE[lang], { dateStyle: 'medium', timeStyle: 'short', timeZone: TZ }).format(new Date(d));
export const formatNumber = (n: number, lang: Lang) => new Intl.NumberFormat(LOCALE[lang]).format(n);
export const formatRelative = (d: string | Date, lang: Lang, now = Date.now()) => { /* Intl.RelativeTimeFormat: giây/phút/giờ/ngày */ };
```
Giữ `formatVnd` hiện có (đã đúng quy tắc giá). Thay mọi `toLocaleDateString(...)`/`toLocaleString(...)` trong component khách bằng helper (grep).
Test: `formatDate('2026-10-02T17:30:00Z','vi')` = "3 tháng 10, 2026" (sang ngày theo giờ VN — kiểm chuỗi thật trên Node của máy và ghi vào test); EN chứa "October"; `formatNumber(1234567,'vi')` = "1.234.567", `'en'` = "1,234,567".

### 3.3 Email theo ngôn ngữ
- `IEmailService`: thêm tham số `string language = "en"` vào 3 hàm cũ (cuối danh sách tham số).
- `SmtpEmailService`: đọc `Templates/Emails/{Name}.{lang}.html` (`lang` ∉ {en,vi} ⇒ `en`); tiêu đề email theo ngôn ngữ (bảng):
  Verification "Confirm your ViTale email" / "Xác minh email ViTale của bạn"; PasswordReset "Reset your ViTale password" / "Đặt lại mật khẩu ViTale"; Welcome "Welcome to ViTale" / "Chào mừng bạn đến với ViTale".
- Nội dung 6 template: viết lại song song cùng cấu trúc với bản hiện có (giữ placeholder `{{FullName}}`, `{{VerificationUrl}}`, `{{ResetUrl}}`, `{{FrontendUrl}}`), mỗi bản MỘT ngôn ngữ; giữ `HtmlEncode` cho tên.
- `AuthController.Register`: `language` (mặc định `en`) ⇒ lưu vào preferences của traveler liên kết (JSON có sẵn `preferredLanguage`) và truyền vào email. Forgot/resend: đọc `preferredLanguage` của traveler liên kết tài khoản (không có ⇒ `en`).
- Test backend: đăng ký với `language: "vi"` ⇒ fake email ghi nhận `language == "vi"`; `language: "fr"` ⇒ 400 `VALIDATION_ERROR`.

### 3.4 Tiêu đề tab theo màn
Thêm nhóm `titles` (home, dolls, passport, assistant, contact, auth, profile, scan, notFound) dạng "Hộ chiếu AI · ViTale" / "AI Passport · ViTale"; `Canvas` gọi `useDocumentTitle(t.titles[activeScreen])` (thay câu `siteTitle` chung; màn Búp bê vẫn tự đặt như P09).

### 3.5 Rà dữ liệu từ server hiển thị cho khách
Liệt kê (ghi bảng vào báo cáo) mọi trường text từ API mà khách thấy: sản phẩm (đã song ngữ D10), điểm check-in/chương truyện/voucher (P10), huy hiệu (`badges.name/description`), đối tác (`partners.name` là tên riêng — giữ). Trường nào còn một ngôn ngữ (vd badges) ⇒ ghi FINDINGS kèm đề xuất cột `*_vi` (KHÔNG làm migration trong task này).

### 3.6 Glossary
`I18N-GLOSSARY.md`: dòng "Mai" ⇒ "Nàng Tấm | Nàng Tấm | Tên nhân vật hướng dẫn viên 3D (mặc định); búp bê khác dùng tên của búp bê đó". Thêm thuật ngữ:
Mở khoá búp bê / Unlock your doll · Mã QR trên thiệp / QR code on the story card · Bộ sưu tập của tôi / My collection · Phiếu yêu cầu / Request · Mã yêu cầu / Request code ·
Đặt mua / Order · Hỏi về sản phẩm / Ask about a doll · Hỗ trợ tài khoản / Account help · Mã tra cứu / Reference (lỗi) · QĐ. Hoàng Sa / Hoang Sa Archipelago · QĐ. Trường Sa / Truong Sa Archipelago · Biển Đông / East Sea.

## 4. Kiểm chứng
| Lệnh / thao tác | Mong đợi |
|---|---|
| `cd frontend && npm test -- noHardcodedText i18n formatters` | PASS |
| `npx tsc --noEmit && npm run lint && npm run build` | PASS |
| backend build + test | PASS |
| Duyệt mọi màn khách ở EN rồi VI (khách mới ⇒ EN mặc định) | EN không chữ Việt ngoài tên riêng/dòng viết tay; VI không chữ Anh ngoài ViTale/Google/Facebook/tên riêng |
| Đăng ký bằng giao diện VI | email xác minh tiếng Việt |

## 5. Commit
`feat(i18n): V24 song ngữ toàn diện phần khách, test chặn chữ cứng, định dạng ngày/số theo ngôn ngữ, email theo ngôn ngữ`
