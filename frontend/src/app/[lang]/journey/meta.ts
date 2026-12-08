import type { Metadata } from 'next';
import { absUrl, screenSeo } from '../../../lib/seo';
import { journeyPath } from '../../../lib/journey';
import type { Lang } from '../../../lib/routes';

/** Metadata trang tour / điểm: như màn Hành trình nhưng tiêu đề, mô tả và canonical riêng. */
export function journeyPageSeo(lang: Lang, title: string, description: string, tour: string, stop?: string): Metadata {
  const base = screenSeo('journey', lang);
  const url = absUrl(journeyPath(lang, tour, stop));
  return {
    ...base,
    title: { absolute: title },
    description,
    alternates: {
      canonical: url,
      languages: {
        en: absUrl(journeyPath('en', tour, stop)),
        vi: absUrl(journeyPath('vi', tour, stop)),
        'x-default': absUrl(journeyPath('en', tour, stop)),
      },
    },
    openGraph: { ...base.openGraph, url, title, description },
    twitter: { ...base.twitter, title, description },
  };
}

export const asLang = (l: string): Lang => (l === 'vi' ? 'vi' : 'en');
/** Mô tả ≤ 155 ký tự. */
export const clip = (s: string) => (s.length > 155 ? `${s.slice(0, 152).trimEnd()}…` : s);
