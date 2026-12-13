import type { MetadataRoute } from 'next';
import { absUrl, fetchAtBuild, PUBLIC_SCREENS } from '../lib/seo';
import { isHidden, LANGS, pathFor } from '../lib/routes';
import { journeyPath, TOURS } from '../lib/journey';

export const dynamic = 'force-static';

/** V3-17: màn công khai × 2 ngôn ngữ (kèm hreflang) + trang chi tiết búp bê lấy từ API lúc build (không gọi được ⇒ bỏ qua). */
export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
  const now = new Date();
  const pages: MetadataRoute.Sitemap = PUBLIC_SCREENS.flatMap((screen) =>
    LANGS.map((lang) => ({
      url: absUrl(pathFor(lang, screen)),
      lastModified: now,
      changeFrequency: 'weekly' as const,
      priority: screen === 'assistant' ? 1 : 0.8,
      alternates: { languages: { en: absUrl(pathFor('en', screen)), vi: absUrl(pathFor('vi', screen)) } },
    })),
  );

  // Hành trình: trang tổng quan tour + từng điểm (chỉ tour đã xuất bản).
  const journeyPaths = isHidden('journey') ? [] : TOURS.flatMap((t) => [[t.slug], ...t.stops.map((s) => [t.slug, s.slug])]);
  for (const [tour, stop] of journeyPaths) {
    for (const lang of LANGS) {
      pages.push({
        url: absUrl(journeyPath(lang, tour, stop)),
        lastModified: now,
        changeFrequency: 'monthly',
        priority: 0.7,
        alternates: { languages: { en: absUrl(journeyPath('en', tour, stop)), vi: absUrl(journeyPath('vi', tour, stop)) } },
      });
    }
  }

  const dolls = (await fetchAtBuild<{ slug: string | null; productType?: string }[]>('/collections')) ?? [];
  for (const d of dolls) {
    if (!d.slug || (d.productType && d.productType !== 'Doll')) continue;
    const q = `?doll=${encodeURIComponent(d.slug)}`;
    for (const lang of LANGS) {
      pages.push({
        url: absUrl(pathFor(lang, 'collections') + q),
        lastModified: now,
        changeFrequency: 'monthly',
        priority: 0.7,
        alternates: { languages: { en: absUrl(pathFor('en', 'collections') + q), vi: absUrl(pathFor('vi', 'collections') + q) } },
      });
    }
  }
  return pages;
}
