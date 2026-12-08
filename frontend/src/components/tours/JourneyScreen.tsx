'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { screenFromPath, type Lang } from '@/lib/routes';
import { tr } from '@/lib/i18n';
import {
  currentMonthVn, findStop, findTour, journeyPath, parseJourneyPath, pick, REGION_STORAGE_KEY, REGIONS,
  seasonForMonth, SEASONS, TOURS, type Region, type Season, type Tour,
} from '@/lib/journey';
import { Photo } from './parts';
import { TourOverview } from './TourOverview';
import { StopPage } from './StopPage';

/** Màn Hành trình: đọc URL ⇒ trang tổng (hub) / tổng quan tour / một điểm. Slug lạ ⇒ về hub. */
export function JourneyScreen() {
  const pathname = usePathname();
  const { lang } = screenFromPath(pathname);
  const { tour, stop } = parseJourneyPath(pathname);
  const hit = findStop(tour, stop);
  if (hit) return <StopPage lang={lang} tour={hit.tour} index={hit.index} />;
  const t = findTour(tour);
  if (t) return <TourOverview lang={lang} tour={t} />;
  return <JourneyHub lang={lang} />;
}

const btnLine = 'btn-motion inline-flex min-h-11 items-center justify-center rounded-full border border-nau-go/30 px-5 text-sm font-semibold text-muc hover:bg-kem';

function JourneyHub({ lang }: { lang: Lang }) {
  const t = tr(lang).tours;
  // Tháng & miền chỉ có ở trình duyệt ⇒ đọc sau khi mount (tránh lệch HTML build sẵn).
  const [month, setMonth] = useState<number | null>(null);
  const [region, setRegion] = useState<Region | null>(null);
  const [ready, setReady] = useState(false);
  useEffect(() => {
    let saved: string | null = null;
    try { saved = localStorage.getItem(REGION_STORAGE_KEY); } catch { /* chế độ riêng tư */ }
    /* eslint-disable react-hooks/set-state-in-effect -- localStorage + giờ VN chỉ có ở trình duyệt */
    setMonth(currentMonthVn());
    if (saved && (REGIONS as string[]).includes(saved)) setRegion(saved as Region);
    setReady(true);
    /* eslint-enable react-hooks/set-state-in-effect */
  }, []);

  const chooseRegion = (r: Region) => {
    setRegion(r);
    try { localStorage.setItem(REGION_STORAGE_KEY, r); } catch { /* chế độ riêng tư */ }
  };

  if (!ready || month === null) return <div className="min-h-[60vh]" />;

  const nowSeason = seasonForMonth(currentMonthVn());
  const season = seasonForMonth(month);
  const current = region ? TOURS.find((x) => x.region === region && x.season === season) : undefined;
  const others = TOURS.filter((x) => x !== current);

  return (
    <main className="screen-enter mx-auto w-full max-w-6xl space-y-8 px-4 py-6 md:px-8 md:py-12">
      <header className="space-y-3">
        <h1 className="font-heading text-3xl text-muc md:text-4xl">{t.hubTitle}</h1>
        <p className="max-w-2xl text-chu-phu">{t.hubIntro}</p>
      </header>

      {!region ? (
        <section aria-labelledby="pick-region" className="space-y-4 rounded-2xl border border-hong-phan/40 bg-white p-6 shadow-sm">
          <h2 id="pick-region" className="font-heading text-xl text-muc">{t.pickRegionTitle}</h2>
          <p className="text-sm text-chu-phu">{t.pickRegionText}</p>
          <div className="grid gap-3 sm:grid-cols-3">
            {REGIONS.map((r) => (
              <button key={r} type="button" onClick={() => chooseRegion(r)}
                className="btn-motion min-h-20 rounded-2xl border border-hong-phan/50 bg-hong-nhat/40 px-4 font-heading text-lg text-muc hover:bg-hong-nhat">
                {t.regions[r]}
              </button>
            ))}
          </div>
        </section>
      ) : (
        <>
          <div className="flex flex-wrap items-center gap-3">
            <div role="radiogroup" aria-label={t.changeRegion} className="flex flex-wrap gap-2">
              {REGIONS.map((r) => (
                <button key={r} type="button" role="radio" aria-checked={r === region} onClick={() => chooseRegion(r)}
                  className={`min-h-11 rounded-full px-4 text-sm font-semibold ${r === region ? 'bg-hong-sen text-white' : 'border border-nau-go/30 text-muc hover:bg-kem'}`}>
                  {t.regions[r]}
                </button>
              ))}
            </div>
            <label className="ml-auto flex items-center gap-2 text-sm text-chu-phu">
              {t.month}
              <select value={month} onChange={(e) => setMonth(Number(e.target.value))}
                className="min-h-11 rounded-full border border-nau-go/30 bg-white px-3 text-muc">
                {Array.from({ length: 12 }, (_, i) => i + 1).map((m) => <option key={m} value={m}>{m}</option>)}
              </select>
            </label>
          </div>

          <div role="group" aria-label={t.month} className="grid grid-cols-2 gap-2 sm:grid-cols-4">
            {SEASONS.map((s) => (
              <SeasonTab key={s} s={s} lang={lang} active={s === season} now={s === nowSeason}
                onPick={() => setMonth(firstMonth(s))} />
            ))}
          </div>

          {current ? <TourCard tour={current} lang={lang} big /> : (
            <p className="rounded-2xl border border-dashed border-nau-go/40 p-6 text-chu-phu">
              {TOURS.some((x) => x.region === region) ? t.comingSoon : t.noRegionTours}
            </p>
          )}
        </>
      )}

      {others.length > 0 && (
        <section aria-labelledby="all-tours" className="space-y-4">
          <h2 id="all-tours" className="font-heading text-xl text-muc">{t.allTours}</h2>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {others.map((x) => <TourCard key={x.slug} tour={x} lang={lang} />)}
          </div>
        </section>
      )}
    </main>
  );
}

const firstMonth = (s: Season) => ({ spring: 2, summer: 5, autumn: 9, winter: 12 })[s];

function SeasonTab({ s, lang, active, now, onPick }: { s: Season; lang: Lang; active: boolean; now: boolean; onPick: () => void }) {
  const t = tr(lang).tours;
  return (
    <button type="button" aria-pressed={active} onClick={onPick}
      className={`min-h-14 rounded-2xl px-3 py-2 text-left ${active ? 'bg-muc text-giay-do' : 'border border-nau-go/20 bg-white text-muc hover:bg-kem'}`}>
      <span className="block font-heading">{t.seasons[s]}{now && <span className="ml-2 rounded-full bg-vang-non px-2 text-xs text-muc">{t.nowLabel}</span>}</span>
      <span className={`block text-xs ${active ? 'opacity-80' : 'text-chu-phu'}`}>{t.seasonMonths[s]}</span>
    </button>
  );
}

function TourCard({ tour, lang, big = false }: { tour: Tour; lang: Lang; big?: boolean }) {
  const t = tr(lang).tours;
  return (
    <Link href={journeyPath(lang, tour.slug)}
      className={`group block overflow-hidden rounded-2xl border border-hong-phan/40 bg-white shadow-sm hover:shadow-md ${big ? 'md:grid md:grid-cols-2' : ''}`}>
      <Photo image={tour.cover} lang={lang} className={big ? 'aspect-[16/10] md:aspect-auto md:h-full' : 'aspect-[16/10]'} />
      <div className="space-y-2 p-5">
        <p className="text-xs font-semibold uppercase tracking-wide text-hong-sen">
          {t.regions[tour.region]} · {t.seasons[tour.season]} · {t.seasonMonths[tour.season]}
        </p>
        <h3 className={`font-heading text-muc ${big ? 'text-2xl' : 'text-lg'}`}>{pick(tour.name, lang)}</h3>
        {big && <p className="text-chu-phu">{pick(tour.intro, lang)}</p>}
        <p className="text-sm text-chu-phu">{tour.stops.map((s) => pick(s.name, lang)).join(' → ')}</p>
        <span className={`${btnLine} mt-2`}>{t.openTour}</span>
      </div>
    </Link>
  );
}
