import { screenMetadata } from '../meta';
import { JsonLd } from '../../../components/seo/JsonLd';
import { fetchAtBuild } from '../../../lib/seo';
import type { ProvinceSummary } from '../../../lib/destinationsApi';

// V3-06: Khám phá (trang hành trình) — nội dung do CanvasWrapper ở layout render theo URL.
export function generateMetadata({ params }: { params: Promise<{ lang: string }> }) {
  return screenMetadata(params, 'home');
}

/** V3-17: JSON-LD `TouristAttraction` cho điểm đến đã công khai (lấy lúc build; API lỗi ⇒ không có). */
export default async function Page({ params }: { params: Promise<{ lang: string }> }) {
  const { lang } = await params;
  const provinces = (await fetchAtBuild<ProvinceSummary[]>(`/destinations/provinces?lang=${lang === 'vi' ? 'vi' : 'en'}`)) ?? [];
  const places = provinces.flatMap((p) => p.pins.map((pin) => ({
    '@context': 'https://schema.org',
    '@type': 'TouristAttraction',
    name: pin.name,
    geo: { '@type': 'GeoCoordinates', latitude: pin.latitude, longitude: pin.longitude },
    containedInPlace: { '@type': 'AdministrativeArea', name: p.name, containedInPlace: { '@type': 'Country', name: 'Vietnam' } },
  })));
  return places.length ? <JsonLd data={places} /> : null;
}
