import type { Metadata } from 'next';
import type { ActiveScreen } from '../types';
import { API_BASE_URL } from './apiBase';
import { tr } from './i18n';
import { isHidden, pathFor, type Lang } from './routes';

/** V3-17: domain chính (canonical, sitemap, JSON-LD). */
export const SITE_URL = 'https://vitale.com.vn';
/** Ảnh chia sẻ 1200×630 ghép từ ảnh thật (nền sen + ảnh sản phẩm Nàng Tấm + logo). */
export const OG_IMAGE = { url: '/og/vitale-og.jpg', width: 1200, height: 630 };
/** Màn công khai — có trong sitemap. Đăng nhập / tài khoản ⇒ noindex. */
export const PUBLIC_SCREENS: ActiveScreen[] = (['assistant', 'home', 'collections', 'passport', 'contact', 'premium', 'journey'] as ActiveScreen[]).filter((s) => !isHidden(s)); // V4-22: premium khi bán thật

export const absUrl = (path: string) => `${SITE_URL}${path}`;

/** canonical + hreflang en/vi/x-default (x-default = EN) cho một màn. */
export function langAlternates(screen: ActiveScreen, lang: Lang) {
  return {
    canonical: absUrl(pathFor(lang, screen)),
    languages: {
      en: absUrl(pathFor('en', screen)),
      vi: absUrl(pathFor('vi', screen)),
      'x-default': absUrl(pathFor('en', screen)),
    },
  };
}

/** Metadata đầy đủ của 1 màn: tiêu đề ≤ 60, mô tả ≤ 155 (kiểm ở test), canonical, hreflang, OG, Twitter. */
export function screenSeo(screen: ActiveScreen, lang: Lang): Metadata {
  const s = tr(lang).seo[screen];
  const pub = PUBLIC_SCREENS.includes(screen);
  return {
    title: { absolute: s.title },
    description: s.description,
    alternates: langAlternates(screen, lang),
    robots: pub ? undefined : { index: false, follow: true },
    openGraph: {
      type: 'website',
      siteName: 'ViTale',
      url: absUrl(pathFor(lang, screen)),
      title: s.title,
      description: s.description,
      locale: lang === 'vi' ? 'vi_VN' : 'en_US',
      alternateLocale: lang === 'vi' ? ['en_US'] : ['vi_VN'],
      images: [{ ...OG_IMAGE, alt: s.title }],
    },
    twitter: { card: 'summary_large_image', title: s.title, description: s.description, images: [OG_IMAGE.url] },
  };
}

/**
 * Gọi API công khai LÚC BUILD (sitemap, JSON-LD). API không gọi được / quá 5 s ⇒ null — build vẫn xanh,
 * chỉ thiếu phần động.
 */
export async function fetchAtBuild<T>(path: string): Promise<T | null> {
  if (!/^https:\/\//.test(API_BASE_URL)) return null; // build máy dev không có API thật ⇒ bỏ qua
  try {
    const res = await fetch(`${API_BASE_URL}${path}`, { signal: AbortSignal.timeout(5000) });
    return res.ok ? ((await res.json()) as T) : null;
  } catch {
    return null;
  }
}

