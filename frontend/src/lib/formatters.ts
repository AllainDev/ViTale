/** V24: formatters ngày/giờ/số/tương đối theo ngôn ngữ (Asia/Ho_Chi_Minh). */
export type Lang = 'en' | 'vi';
const LOCALE: Record<Lang, string> = { en: 'en-GB', vi: 'vi-VN' };
const TZ = 'Asia/Ho_Chi_Minh';

export function formatDate(d: string | Date | number, lang: Lang): string {
  return new Intl.DateTimeFormat(LOCALE[lang], {
    day: 'numeric', month: 'long', year: 'numeric', timeZone: TZ,
  }).format(new Date(d));
}

export function formatDateTime(d: string | Date | number, lang: Lang): string {
  return new Intl.DateTimeFormat(LOCALE[lang], {
    dateStyle: 'medium', timeStyle: 'short', timeZone: TZ,
  }).format(new Date(d));
}

export function formatNumber(n: number, lang: Lang): string {
  return new Intl.NumberFormat(LOCALE[lang]).format(n);
}

/** "5 phút trước" / "5 minutes ago" — Intl.RelativeTimeFormat, đơn vị lớn nhất ≤7 ngày. */
export function formatRelative(d: string | Date | number, lang: Lang, now: number = Date.now()): string {
  const date = new Date(d);
  const diffSec = Math.round((date.getTime() - now) / 1000);
  const abs = Math.abs(diffSec);
  const rtf = new Intl.RelativeTimeFormat(LOCALE[lang], { numeric: 'auto' });
  if (abs < 60) return rtf.format(diffSec, 'second');
  if (abs < 3600) return rtf.format(Math.round(diffSec / 60), 'minute');
  if (abs < 86_400) return rtf.format(Math.round(diffSec / 3600), 'hour');
  if (abs < 7 * 86_400) return rtf.format(Math.round(diffSec / 86_400), 'day');
  return formatDate(date, lang);
}