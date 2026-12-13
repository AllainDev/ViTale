import type { ActiveScreen } from '../types';

/**
 * V3-06 (E1): nguồn DUY NHẤT cho URL site khách `/{lang}/{màn}`.
 * Không trailing slash (static export `trailingSlash: false` ⇒ `out/en.html`, `out/en/dolls.html`).
 */
export type Lang = 'en' | 'vi';
export const LANGS: Lang[] = ['en', 'vi'];
export const DEFAULT_LANG: Lang = 'en';
/** Khoá localStorage lưu lựa chọn ngôn ngữ (dùng chung với LanguageContext). */
export const LANG_STORAGE_KEY = 'vitale_language';
/** Đổi /en ↔ /vi: lưu chỗ đang cuộn để trang mới cuộn lại đúng chỗ (Canvas đọc, hết hạn sau vài giây). */
export const LANG_SCROLL_KEY = 'vitale_lang_scroll';

export const SCREEN_PATH: Record<ActiveScreen, string> = {
  assistant: '',
  home: 'discover',
  collections: 'dolls',
  passport: 'passport',
  contact: 'contact',
  auth: 'login',
  profile: 'account',
  premium: 'premium',
  journey: 'journey',
};

/** Tạm ẩn (12/12/2026): Khám phá, Hộ chiếu số, Hành trình — code giữ nguyên; xoá khỏi mảng để bật lại. */
export const HIDDEN_SCREENS: ActiveScreen[] = ['home', 'passport', 'journey'];
export const isHidden = (screen: ActiveScreen) => HIDDEN_SCREENS.includes(screen);

export const pathFor = (lang: Lang, screen: ActiveScreen): string =>
  SCREEN_PATH[screen] ? `/${lang}/${SCREEN_PATH[screen]}` : `/${lang}`;

export function langFromPath(pathname: string | null | undefined): Lang | null {
  const m = /^\/(en|vi)(?=\/|$)/.exec(pathname ?? '');
  return m ? (m[1] as Lang) : null;
}

export function screenFromPath(pathname: string | null | undefined): { lang: Lang; screen: ActiveScreen } {
  const lang = langFromPath(pathname) ?? DEFAULT_LANG;
  const rest = (pathname ?? '').replace(/^\/(en|vi)(?=\/|$)/, '').replace(/^\/+|\/+$/g, '');
  // Hành trình có trang con /journey/{tour}/{stop} — cùng một màn.
  if (rest === 'journey' || rest.startsWith('journey/')) return { lang, screen: 'journey' };
  const hit = (Object.keys(SCREEN_PATH) as ActiveScreen[]).find((s) => SCREEN_PATH[s] === rest);
  return { lang, screen: hit ?? 'assistant' };
}

/** Đổi tiền tố ngôn ngữ, giữ màn + query. Đường dẫn không có tiền tố ⇒ trả nguyên. */
export function swapLang(pathWithQuery: string, lang: Lang): string {
  return langFromPath(pathWithQuery) ? pathWithQuery.replace(/^\/(en|vi)/, `/${lang}`) : pathWithQuery;
}

/** Chỉ nhận đường dẫn nội bộ: bắt đầu `/`, không `//` hay `/\` (mở sang domain khác), không vào admin. */
export function safeReturnTo(value: string | null | undefined): string | null {
  if (!value || !value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\')) return null;
  if (/^\/admin(\/|$|\?)/i.test(value)) return null;
  return value;
}

/** Link cũ `/?screen=xxx&...` ⇒ URL mới (giữ các query khác). */
export function legacyTarget(search: string, lang: Lang): string {
  const params = new URLSearchParams(search);
  const screen = params.get('screen');
  params.delete('screen');
  const known = screen && Object.prototype.hasOwnProperty.call(SCREEN_PATH, screen) ? (screen as ActiveScreen) : 'assistant';
  const qs = params.toString();
  return pathFor(lang, known) + (qs ? `?${qs}` : '');
}

/** Ngôn ngữ hiện tại ở trình duyệt: tiền tố URL ⇒ lựa chọn đã lưu ⇒ EN. Chỉ gọi phía client. */
export function preferredLang(): Lang {
  if (typeof window === 'undefined') return DEFAULT_LANG;
  const fromPath = langFromPath(window.location.pathname);
  if (fromPath) return fromPath;
  try {
    const saved = localStorage.getItem(LANG_STORAGE_KEY);
    if (saved === 'en' || saved === 'vi') return saved;
  } catch { /* private mode */ }
  return DEFAULT_LANG;
}
