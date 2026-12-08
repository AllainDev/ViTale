'use client';

import Link from 'next/link';
import type { Lang } from '@/lib/routes';
import { format, tr } from '@/lib/i18n';
import { journeyPath, pick, type Tour } from '@/lib/journey';
import { Photo } from './parts';

/** Tổng quan tour: đầu tour → Hành trình qua 4 điểm dừng → Trải nghiệm nổi bật (5 mục). */
export function TourOverview({ lang, tour }: { lang: Lang; tour: Tour }) {
  const t = tr(lang).tours;
  return (
    <main className="screen-enter mx-auto w-full max-w-6xl space-y-12 px-4 py-6 md:px-8 md:py-12">
      <nav aria-label={t.breadcrumb} className="text-sm text-chu-phu">
        <Link href={journeyPath(lang)} className="hover:text-hong-sen">{t.hubTitle}</Link>
        <span aria-hidden> › </span>
        <span aria-current="page" className="text-muc">{pick(tour.name, lang)}</span>
      </nav>

      <header className="grid gap-6 md:grid-cols-2 md:items-center">
        <div className="space-y-3">
          <p className="text-xs font-semibold uppercase tracking-wide text-hong-sen">
            {t.regions[tour.region]} · {t.seasons[tour.season]} · {t.seasonMonths[tour.season]}
          </p>
          <h1 className="font-heading text-3xl text-muc md:text-4xl">{pick(tour.name, lang)}</h1>
          <p className="text-chu-phu md:text-lg">{pick(tour.intro, lang)}</p>
        </div>
        <Photo image={tour.cover} lang={lang} showCaption className="aspect-[16/10] rounded-2xl" />
      </header>

      <section aria-labelledby="tour-stops" className="space-y-4">
        <h2 id="tour-stops" className="font-heading text-2xl text-muc">{t.stopsTitle}</h2>
        <ol className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {tour.stops.map((s, i) => (
            <li key={s.slug}>
              <Link href={journeyPath(lang, tour.slug, s.slug)}
                className="group block h-full overflow-hidden rounded-2xl border border-hong-phan/40 bg-white shadow-sm hover:shadow-md">
                <Photo image={s.gallery[0]} lang={lang} className="aspect-[4/3]" />
                <div className="space-y-1 p-4">
                  <p className="text-xs font-semibold text-hong-sen">{format(t.stopN, { n: i + 1 })} · {pick(s.area, lang)}</p>
                  <h3 className="font-heading text-lg text-muc group-hover:text-hong-sen">{pick(s.name, lang)}</h3>
                  <p className="text-sm text-chu-phu">{pick(s.teaser, lang)}</p>
                </div>
              </Link>
            </li>
          ))}
        </ol>
      </section>

      <section aria-labelledby="tour-highlights" className="space-y-8">
        <h2 id="tour-highlights" className="font-heading text-2xl text-muc">{t.highlightsTitle}</h2>
        {tour.highlights.map((h, i) => {
          const stop = tour.stops.find((s) => s.slug === h.stop);
          return (
            <article key={i} className="grid gap-5 md:grid-cols-2 md:items-center">
              <Photo image={h.image} lang={lang} showCaption className={`aspect-[16/10] rounded-2xl ${i % 2 ? 'md:order-2' : ''}`} />
              <div className="space-y-3">
                <p className="font-heading text-3xl text-hong-sen">{String(i + 1).padStart(2, '0')}</p>
                <h3 className="font-heading text-xl text-muc">{pick(h.title, lang)}</h3>
                <p className="text-chu-phu">{pick(h.text, lang)}</p>
                {/* ponytail: nút Vào bếp / Phòng Trải nghiệm chưa hiện — thêm khi 2 màn đó được làm (h.action). */}
                {stop && (
                  <Link href={journeyPath(lang, tour.slug, stop.slug)} className="inline-block text-sm font-semibold text-hong-sen hover:underline">
                    {pick(stop.name, lang)} ›
                  </Link>
                )}
              </div>
            </article>
          );
        })}
      </section>
    </main>
  );
}
