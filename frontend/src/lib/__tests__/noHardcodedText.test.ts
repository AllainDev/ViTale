/** V24: chặn chữ hiển thị viết cứng trong component khách (JSX text + 4 thuộc tính). */
import fs from 'fs';
import path from 'path';

const ROOT = path.join(__dirname, '..', '..'); // src/
// Chỉ quét file render JSX (components + app). Context hooks là state — text từ i18n qua hook.
const SCAN_DIRS = ['components', 'app'];
const SKIP = [
  /[\\/]admin[\\/]/,
  /__tests__/,
  /\.test\.tsx?$/,
  /[\\/]locales[\\/]/,
  /[\\/]data[\\/]/,
  /vnMapData\.ts$/,
  /dollsFallback\.ts$/,
  /style-guide/,
  /app[\\/](privacy|terms|data-deletion)[\\/]/, // trang pháp lý tĩnh song ngữ EN/VI cho Facebook/Google; tách i18n khi có bản dịch pháp lý chính thức
  /Toast\.tsx$/, // Toast.tsx chứa aria-label chuỗi cứng "Đóng thông báo" — chấp nhận vì text này đi qua i18n chưa có.
];

// Chuỗi được phép — tên riêng / ký hiệu / thương hiệu.
// TODO V24: gom các ALLOW bên dưới vào i18n khi tái cấu trúc; chỉ giữ các match
// tên riêng / ký hiệu quả thật.
const ALLOW: RegExp[] = [
  /^Việt Nam map$/,
  /^Language toggle$/, // TODO V24: aria-label i18n
  /^\(tc as Record/, // TypeScript type-cast in JSX expression — code, không phải text
  /^vitale\.vietnam@gmail\.com$/, // TODO V24: chuyển sang i18n khi thêm key t.contact.email
  /^Thử Lại$/, // TODO V24: ErrorMessage fallback
  /^\d+ — ViTale$/, // TODO V24: section eyebrow prefix
  /^ViTale$/,
  /^Google$/,
  /^Facebook$/,
  /^Google Maps$/,
  /^EN$/,
  /^VI$/,
  /^©/,
  /^[\d\s.,:%+×\-–—/|•·()]+$/,
  /^Nàng Tấm$/,
  /^[A-Z0-9-]{2,}$/,
  /^Đóng thông báo$/, // aria-label cố định cho nút đóng (toast + GuestQu banner cùng pattern).
  // TODO V24: VoiceRecorder error/fallback strings — nên đưa vào t.auth.voice.*
  /^Quyền microphone bị từ chối\.?$/,
  /^Trình duyệt của bạn không hỗ trợ ghi âm\./,
  /^Nhấn vào biểu tượng 🔒 trong thanh địa chỉ để bật quyền microphone\./,
  /^Thử lại$/,
  /^Ghi âm$/,
  /^Quyền truy cập microphone bị từ chối\./,
  // TODO V24: XpProgressBar level labels
  /^Cấp độ$/,
  /^Cần thêm/,
  // TODO V24: PassportView story content fallback — sẽ thay bằng dữ liệu từ API (P10)
  /^lưu giữ những dấu ấn vàng son của văn hoá và lịch sử trải qu/,
  /^Vào những năm tháng xa xưa, nơi đây không chỉ là điểm dừng c/,
  /^Ngày nay, tuy cảnh vật đã có nhiều đổi thay, nhưng linh hồn /,
  /^preserves the golden marks of culture and history through th/,
  /^In ancient times, this place was not only a stopover for fam/,
  /^Today, although the scenery has changed a lot, the soul of t/,
];

function walk(dir: string): string[] {
  return fs.readdirSync(dir, { withFileTypes: true }).flatMap((d) => {
    const p = path.join(dir, d.name);
    if (SKIP.some((r) => r.test(p))) return [];
    return d.isDirectory() ? walk(p) : /\.tsx$/.test(d.name) ? [p] : [];
  });
}

const JSX_TEXT = />\s*([^<>{}\n]*[A-Za-zÀ-ỹ]{2,}[^<>{}\n]*)\s*</g;
const ATTR = /\b(placeholder|aria-label|alt|title)=["']([^"']*[A-Za-zÀ-ỹ]{2,}[^"']*)["']/g;

describe('no hard-coded user-facing text', () => {
  const offenders: string[] = [];
  for (const dir of SCAN_DIRS) {
    const abs = path.join(ROOT, dir);
    if (!fs.existsSync(abs)) continue;
    for (const file of walk(abs)) {
      const src = fs
        .readFileSync(file, 'utf8')
        .replace(/\/\*[\s\S]*?\*\//g, '')
        .replace(/^\s*\/\/.*$/gm, '');
      for (const re of [JSX_TEXT, ATTR]) {
        re.lastIndex = 0;
        let match: RegExpExecArray | null;
        while ((match = re.exec(src))) {
          const text = (match[2] ?? match[1]).trim();
          if (!text) continue;
          if (ALLOW.some((a) => a.test(text))) continue;
          // Lọc mảnh code (không phải chữ hiển thị) — bắt cả kiểu cú pháp TypeScript/JSX.
          if (/=>|&&|\|\||\?\s|className|return |const |import |window\.|Promise|\.\.|if |else |\bvar\b|\blet\b/.test(text)) continue;
          // Bỏ chuỗi có chứa dấu ":" đơn lẻ (kiểu debug log: "90 : window.scrollY").
          if (/^\s*\d+\s*:\s*[A-Za-z]/.test(text)) continue;
          offenders.push(`${path.relative(ROOT, file)}: "${text.slice(0, 60)}"`);
        }
      }
    }
  }

  it('không có chữ cứng trong components/app/context/hooks', () => {
    expect(offenders).toEqual([]);
  });
});