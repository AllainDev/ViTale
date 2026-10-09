import { screenMetadata } from '../meta';
import { JsonLd } from '../../../components/seo/JsonLd';
import { absUrl, fetchAtBuild } from '../../../lib/seo';
import { pathFor } from '../../../lib/routes';
import { parseVnd } from '../../../lib/formatVnd';
import type { DollSummary } from '../../../components/dolls/types';

// V3-06: Búp bê / chi tiết (?doll=slug) — nội dung do CanvasWrapper ở layout render theo URL.
export function generateMetadata({ params }: { params: Promise<{ lang: string }> }) {
  return screenMetadata(params, 'collections');
}

/** V3-17: JSON-LD `Product` cho từng búp bê (lấy lúc build; không có giá ⇒ bỏ `offers`). */
export default async function Page({ params }: { params: Promise<{ lang: string }> }) {
  const { lang } = await params;
  const vi = lang === 'vi';
  const dolls = ((await fetchAtBuild<DollSummary[]>('/collections')) ?? []).filter((d) => d.productType === 'Doll' && d.slug);
  if (dolls.length === 0) return null;
  const products = dolls.map((d) => {
    const price = parseVnd(d.price);
    return {
      '@context': 'https://schema.org',
      '@type': 'Product',
      name: vi ? d.vietnameseTitle || d.title : d.title,
      description: (vi ? d.subtitleVi : d.subtitleEn) ?? undefined,
      image: d.image ?? undefined,
      url: absUrl(`${pathFor(vi ? 'vi' : 'en', 'collections')}?doll=${encodeURIComponent(d.slug!)}`),
      brand: { '@type': 'Brand', name: 'ViTale' },
      ...(price ? { offers: { '@type': 'Offer', price, priceCurrency: 'VND', availability: 'https://schema.org/InStock' } } : {}),
    };
  });
  return <JsonLd data={products} />;
}
