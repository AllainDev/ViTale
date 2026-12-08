import { notFound } from 'next/navigation';
import { findTour, pick, TOURS } from '../../../../lib/journey';
import { asLang, clip, journeyPageSeo } from '../meta';

export const dynamicParams = false;

export function generateStaticParams() {
  return TOURS.map((t) => ({ tour: t.slug }));
}

export async function generateMetadata({ params }: { params: Promise<{ lang: string; tour: string }> }) {
  const { lang, tour } = await params;
  const t = findTour(tour);
  if (!t) return {};
  const l = asLang(lang);
  return journeyPageSeo(l, `${pick(t.name, l)} | ViTale`, clip(pick(t.intro, l)), t.slug);
}

// Nội dung do CanvasWrapper render theo URL.
export default async function Page({ params }: { params: Promise<{ tour: string }> }) {
  if (!findTour((await params).tour)) notFound();
  return null;
}
