/**
 * Giá VND — DESIGN-BRIEF mục 9: luôn qua Intl.NumberFormat, luôn đơn vị ₫.
 *   EN: "850,000 ₫"   VI: "850.000 ₫"   (không dùng "850k")
 *
 * Giá trong DB là chuỗi tự do ("₫850,000", "850k VND", "850.000 ₫", "Contact"...),
 * nên parseVnd() chuyển về số trước; không đọc được ⇒ null (UI hiện "Ask us").
 */

const SUFFIX_MULTIPLIER: Record<string, number> = {
  k: 1_000,
  nghìn: 1_000,
  ngàn: 1_000,
  tr: 1_000_000,
  triệu: 1_000_000,
  m: 1_000_000,
};

export function parseVnd(input: string | number | null | undefined): number | null {
  if (input === null || input === undefined) return null;
  if (typeof input === 'number') return Number.isFinite(input) && input >= 0 ? Math.round(input) : null;

  const str = input.normalize('NFC').trim().toLowerCase();
  if (!str) return null;

  // "850k", "1,5tr", "2 triệu" — số (có thể có phần thập phân) + hậu tố
  const withSuffix = /(\d+(?:[.,]\d+)?)\s*(k|nghìn|ngàn|tr|triệu|m)(?![a-z])/u.exec(str);
  if (withSuffix) {
    const value = parseFloat(withSuffix[1].replace(',', '.'));
    return Number.isFinite(value) ? Math.round(value * SUFFIX_MULTIPLIER[withSuffix[2]]) : null;
  }

  // "₫850,000" · "850.000 ₫" · "850000 VND" — dấu , . và khoảng trắng là phân cách hàng nghìn
  const digits = str.replace(/[^\d]/g, '');
  if (!digits) return null;
  const value = parseInt(digits, 10);
  return Number.isFinite(value) ? value : null;
}

export type PriceLocale = 'en' | 'vi';

export function formatVnd(amount: number, locale: PriceLocale | string = 'en'): string {
  const intlLocale = locale === 'vi' ? 'vi-VN' : 'en-US';
  const number = new Intl.NumberFormat(intlLocale, { maximumFractionDigits: 0 }).format(Math.round(amount));
  return `${number} ₫`;
}

/** Tiện ích: chuỗi giá bất kỳ → chuỗi hiển thị, hoặc null nếu không có giá. */
export function displayVnd(input: string | number | null | undefined, locale: PriceLocale | string = 'en'): string | null {
  const amount = parseVnd(input);
  return amount === null ? null : formatVnd(amount, locale);
}
