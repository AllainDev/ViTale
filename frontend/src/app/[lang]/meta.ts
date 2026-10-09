import type { Metadata } from 'next';
import type { ActiveScreen } from '../../types';
import { screenSeo } from '../../lib/seo';

/** V3-06 + V3-17: metadata từng màn (tiêu đề, mô tả, canonical, hreflang, OG, Twitter) — chuỗi ở locales `seo`. */
export async function screenMetadata(params: Promise<{ lang: string }>, screen: ActiveScreen): Promise<Metadata> {
  const { lang } = await params;
  return screenSeo(screen, lang === 'vi' ? 'vi' : 'en');
}
