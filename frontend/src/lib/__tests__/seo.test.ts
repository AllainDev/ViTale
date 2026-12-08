import { dict } from '../i18n';
import { PUBLIC_SCREENS, screenSeo } from '../seo';
import type { ActiveScreen } from '../../types';

const SCREENS: ActiveScreen[] = ['assistant', 'home', 'collections', 'passport', 'contact', 'auth', 'profile', 'premium', 'journey'];

describe('V3-17 SEO', () => {
  it.each(['en', 'vi'] as const)('%s: tiêu đề ≤ 60, mô tả ≤ 155', (lang) => {
    for (const s of SCREENS) {
      const { title, description } = dict[lang].seo[s];
      expect({ s, len: title.length <= 60 }).toEqual({ s, len: true });
      expect({ s, len: description.length <= 155 }).toEqual({ s, len: true });
    }
  });

  it('canonical + hreflang en/vi/x-default; trang riêng tư noindex', () => {
    const m = screenSeo('collections', 'vi');
    expect(m.alternates?.canonical).toBe('https://vitale.com.vn/vi/dolls');
    expect(m.alternates?.languages).toEqual({
      en: 'https://vitale.com.vn/en/dolls', vi: 'https://vitale.com.vn/vi/dolls', 'x-default': 'https://vitale.com.vn/en/dolls',
    });
    expect(screenSeo('assistant', 'en').alternates?.canonical).toBe('https://vitale.com.vn/en');
    expect(screenSeo('profile', 'en').robots).toEqual({ index: false, follow: true });
    expect(PUBLIC_SCREENS).not.toContain('auth');
  });

  it('V4-22: màn premium công khai — có trong sitemap, không noindex', () => {
    expect(PUBLIC_SCREENS).toContain('premium');
    expect(screenSeo('premium', 'en').robots).toBeUndefined();
    expect(screenSeo('premium', 'vi').alternates?.canonical).toBe('https://vitale.com.vn/vi/premium');
  });
});
