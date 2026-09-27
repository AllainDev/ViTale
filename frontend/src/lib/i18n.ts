/**
 * i18n của ViTale — hai bản dịch nằm ở lib/locales/vi.ts và lib/locales/en.ts.
 * Thuật ngữ thống nhất: docs/redesign/I18N-GLOSSARY.md.
 * Ngôn ngữ mặc định cho khách mới: tiếng Anh (DEFAULT_LANGUAGE).
 */
import { vi, type Messages } from './locales/vi';
import { en } from './locales/en';

const normalize = <T,>(obj: T): T => JSON.parse(JSON.stringify(obj).normalize('NFC')) as T;

export const dict = { vi: normalize(vi), en: normalize(en) } as const satisfies Record<string, Messages>;

export type Translations = Messages;
export type Language = keyof typeof dict;

export const DEFAULT_LANGUAGE: Language = 'en';
export const SUPPORTED_LANGUAGES: readonly Language[] = ['en', 'vi'];

export function getTranslation(lang: Language): Translations {
  return dict[lang] || dict[DEFAULT_LANGUAGE];
}

/** Điền biến vào chuỗi dịch: format("Còn {xp} XP", { xp: 20 }) */
export function format(template: string, values: Record<string, string | number | null | undefined>): string {
  return template.replace(/\{(\w+)\}/g, (m, key: string) => (key in values ? String(values[key] ?? '') : m));
}

/** Rút gọn cho component chỉ có biến ngôn ngữ dạng string: tr(language).chat.send */
export function tr(lang: string | null | undefined): Translations {
  return getTranslation(lang === 'vi' ? 'vi' : 'en');
}
