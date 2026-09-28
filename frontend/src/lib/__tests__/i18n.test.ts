import { dict } from '../i18n';

type Tree = { [k: string]: string | Tree };

function flatten(obj: Tree, prefix = ''): Record<string, string> {
  const out: Record<string, string> = {};
  for (const [k, v] of Object.entries(obj)) {
    const key = prefix ? `${prefix}.${k}` : k;
    if (typeof v === 'string') out[key] = v;
    else Object.assign(out, flatten(v, key));
  }
  return out;
}

const vi = flatten(dict.vi as unknown as Tree);
const en = flatten(dict.en as unknown as Tree);
const VI_CHARS = /[ăâđêôơưàáảãạằắẳẵặầấẩẫậèéẻẽẹềếểễệìíỉĩịòóỏõọồốổỗộờớởỡợùúủũụừứửữựỳýỷỹỵ]/i;

// Chuỗi tiếng Anh ĐƯỢC PHÉP chứa chữ Việt: tên riêng, dòng tiếng Việt viết tay, placeholder [CẦN XÁC NHẬN].
// Khoá kết thúc bằng scriptVi/ScriptVi: dòng tiếng Việt trang trí, cố ý giữ nguyên ở cả hai ngôn ngữ (vd journey.heroScriptVi).
// D10-P09: ngoài trang chủ, dòng viết tay `*.scriptLine` dùng CÙNG ngôn ngữ (không còn được chứa chữ Việt ở bản EN).
const EN_ALLOW_VI = [/^home\.[\w.]*scriptVi$/, /[sS]criptVi$/, /^site\.switchTo/];
// Khoá cố ý để trống cho tới khi chủ dự án xác nhận (component ẩn khối khi rỗng).
const ALLOW_EMPTY = [/^site\.footer\.address$/, /^site\.footer\.hours$/, /^contactPage\.phone$/, /^contactPage\.address$/];
const EN_ALLOW_VI_VALUE = [/CẦN XÁC NHẬN/, /(^|\s)dó(\s|$)/, /H'Mông|Ê Đê|Thái|Kinh|Tày|Hà Nội|Sa Pa|Hồ Gươm|Tháp Rùa|Hoàn Kiếm|Văn Miếu|phở|Tết|áo dài|Nàng Tấm|Quan họ|áo tứ thân|nón quai thao|nón lá|yếm/i];

describe('i18n dictionaries', () => {
  it('vi and en have exactly the same keys', () => {
    expect(Object.keys(en).sort()).toEqual(Object.keys(vi).sort());
  });

  it('no empty translations', () => {
    for (const [k, v] of [...Object.entries(vi), ...Object.entries(en)]) {
      if (ALLOW_EMPTY.some((r) => r.test(k))) continue;
      expect({ key: k, empty: v.trim() === '' }).toEqual({ key: k, empty: false });
    }
  });

  it('English strings contain no Vietnamese words (except proper names / script lines)', () => {
    const offenders = Object.entries(en).filter(
      ([k, v]) =>
        VI_CHARS.test(v) &&
        !EN_ALLOW_VI.some((r) => r.test(k)) &&
        !EN_ALLOW_VI_VALUE.some((r) => r.test(v)),
    );
    expect(offenders).toEqual([]);
  });

  it('uses the brand name "ViTale" consistently', () => {
    const bad = Object.entries({ ...vi, ...en }).filter(([, v]) => /\bVITALE\b|\bVitale\b/.test(v));
    expect(bad).toEqual([]);
  });
});
