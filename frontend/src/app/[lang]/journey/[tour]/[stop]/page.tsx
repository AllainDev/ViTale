import { notFound } from 'next/navigation';
import { findStop, pick, TOURS } from '../../../../../lib/journey';
import { asLang, clip, journeyPageSeo } from '../../meta';

export const dynamicParams = false;

// Trả cả tour + stop (không dựa vào params của tầng cha — dạng của nó đổi giữa các bản Next).
export function generateStaticParams() {
  return TOURS.flatMap((t) => t.stops.map((s) => ({ tour: t.slug, stop: s.slug })));
}

export async function generateMetadata({ params }: { params: Promise<{ lang: string; tour: string; stop: string }> }) {
  const { lang, tour, stop } = await params;
  const hit = findStop(tour, stop);
  if (!hit) return {};
  const l = asLang(lang);
  return journeyPageSeo(l, `${pick(hit.stop.name, l)} — ${pick(hit.tour.name, l)} | ViTale`, clip(pick(hit.stop.tamStory, l)), tour, stop);
}

// Nội dung do CanvasWrapper render theo URL.
export default async function Page({ params }: { params: Promise<{ tour: string; stop: string }> }) {
  const { tour, stop } = await params;
  if (!findStop(tour, stop)) notFound();
  return null;
}
