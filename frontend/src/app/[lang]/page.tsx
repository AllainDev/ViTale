import Link from 'next/link';
import { screenMetadata } from './meta';
import { tr } from '../../lib/i18n';
import { pathFor, type Lang } from '../../lib/routes';

// V3-06: Trợ lý 3D Nàng Tấm (màn gốc) — khung 3D do CanvasWrapper ở layout render theo URL.
export function generateMetadata({ params }: { params: Promise<{ lang: string }> }) {
  return screenMetadata(params, 'assistant');
}

/**
 * V3-17: chữ thật trong HTML tĩnh của trang gốc (h1 + giới thiệu + link) — nằm ngay dưới khung chat,
 * không giấu. Khung 3D tải sau, nên máy tìm kiếm và người dùng chậm mạng vẫn đọc được trang là gì.
 */
export default async function Page({ params }: { params: Promise<{ lang: string }> }) {
  const { lang: raw } = await params;
  const lang: Lang = raw === 'vi' ? 'vi' : 'en';
  const t = tr(lang).seo.intro;
  return (
    <section aria-labelledby="assistant-intro" className="relative z-[1] mx-auto max-w-3xl px-5 py-12 text-center text-muc md:py-16">
      <h1 id="assistant-intro" className="font-heading text-2xl leading-snug md:text-3xl">{t.title}</h1>
      <p className="mx-auto mt-4 max-w-2xl text-sm leading-relaxed text-nau-go md:text-base">{t.body}</p>
      <div className="mt-6 flex flex-wrap justify-center gap-3">
        <Link href={pathFor(lang, 'home')} className="inline-flex min-h-11 items-center rounded-full bg-vang-non px-6 text-sm font-semibold text-muc hover:bg-[#F2D27A]">{t.discover}</Link>
        <Link href={pathFor(lang, 'collections')} className="inline-flex min-h-11 items-center rounded-full border border-muc/20 bg-white/80 px-6 text-sm font-semibold text-muc hover:border-muc/40">{t.dolls}</Link>
      </div>
    </section>
  );
}
