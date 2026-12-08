'use client';

import { useCallback, useMemo, useRef, useState } from 'react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { Images, MessageCircle, Stamp, X } from 'lucide-react';
import { pathFor, type Lang } from '@/lib/routes';
import { format, tr } from '@/lib/i18n';
import { savePendingChat } from '@/lib/pendingChat';
import { useAuth } from '@/context/AuthContext';
import { ELEMENT_INFO, journeyPath, pick, type Tour } from '@/lib/journey';
import { Photo } from './parts';
import { NguHanh } from './NguHanh';
import { TamDialog } from './TamDialog';

const card = 'flex flex-col gap-3 rounded-3xl border border-hong-phan/40 bg-white p-6 shadow-sm';
const btnPrimary = 'btn-motion inline-flex min-h-12 items-center justify-center gap-2 rounded-full bg-hong-sen px-5 text-sm font-semibold text-white';

/** Một điểm dừng: ảnh lớn → năm giác quan theo ngũ hành (cuộn để xoay) → ảnh → tem, hỏi Tấm, điểm tiếp. */
export function StopPage({ lang, tour, index }: { lang: Lang; tour: Tour; index: number }) {
  const t = tr(lang).tours;
  const router = useRouter();
  const dialog = useRef<HTMLDialogElement>(null);
  const stop = tour.stops[index];
  const next = tour.stops[index + 1];
  const name = pick(stop.name, lang);
  const [active, setActive] = useState<number | null>(null);
  const onActive = useCallback((i: number) => setActive(i), []);

  const line = useMemo(() => {
    if (active === null) return { key: 'intro' as const, text: pick(stop.tamStory, lang), label: name };
    const s = stop.senses[active];
    return { key: s.element, text: pick(s.tam, lang), label: `${t.elements[s.element]} · ${t.senses[ELEMENT_INFO[s.element].sense]}` };
  }, [active, lang, name, stop, t]);

  const askTam = () => {
    savePendingChat(format(t.askTamQuestion, { place: name, season: t.seasons[tour.season].toLowerCase() }));
    router.push(pathFor(lang, 'assistant'));
  };
  const { isAuthenticated } = useAuth();
  const passportTarget = `${pathFor(lang, 'passport')}?province=${encodeURIComponent(stop.province)}&place=${encodeURIComponent(stop.checkpointSlug)}`;
  // Chưa đăng nhập ⇒ qua trang đăng nhập trước, xong quay lại đúng điểm trong Hộ chiếu.
  const passportHref = isAuthenticated ? passportTarget : `${pathFor(lang, 'auth')}?returnTo=${encodeURIComponent(passportTarget)}`;

  return (
    <main className="screen-enter w-full">
      <section className="relative flex min-h-[440px] items-end overflow-hidden md:min-h-[600px]">
        <Photo image={stop.gallery[0]} lang={lang} className="!absolute inset-0 h-full w-full" />
        <div aria-hidden className="absolute inset-0 bg-gradient-to-b from-transparent via-giay-do/30 to-giay-do" />
        <div className="relative mx-auto flex w-full max-w-6xl flex-col gap-3 px-4 pb-8 md:gap-4 md:px-8 md:pb-12">
          <nav aria-label={t.breadcrumb} className="text-sm text-chu-phu">
            <Link href={journeyPath(lang)} className="hover:text-hong-sen">{t.hubTitle}</Link>
            <span aria-hidden> › </span>
            <Link href={journeyPath(lang, tour.slug)} className="hover:text-hong-sen">{pick(tour.name, lang)}</Link>
            <span aria-hidden> › </span>
            <span aria-current="page" className="text-muc">{name}</span>
          </nav>
          <ol className="flex max-w-xs gap-2" aria-label={t.tourStops}>
            {tour.stops.map((s, i) => (
              <li key={s.slug} className="flex-1">
                <Link href={journeyPath(lang, tour.slug, s.slug)} aria-current={i === index ? 'step' : undefined} aria-label={pick(s.name, lang)}
                  className={`block h-1.5 rounded-full ${i === index ? 'bg-hong-sen' : 'bg-muc/25 hover:bg-muc/40'}`} />
              </li>
            ))}
          </ol>
          <p className="text-xs font-extrabold uppercase tracking-[.14em] text-hong-sen">{format(t.stopN, { n: index + 1 })} · {pick(stop.area, lang)}</p>
          <h1 className="font-heading text-4xl leading-tight text-muc md:text-7xl">{name}</h1>
          <p className="max-w-2xl text-muc md:text-xl">{t.heroLead}</p>
          <div className="flex flex-wrap gap-2 text-sm font-semibold text-muc">
            <span className="rounded-full bg-muc/10 px-3 py-1.5">{t.seasons[tour.season]} · {t.seasonMonths[tour.season]}</span>
            <span className="rounded-full bg-muc/10 px-3 py-1.5">{pick(stop.weather, lang)}</span>
          </div>
        </div>
      </section>

      <NguHanh stop={stop} lang={lang} onActive={onActive} />

      <section aria-labelledby="stop-photos" className="mx-auto max-w-6xl px-4 pt-12 md:px-8">
        <div className="mb-4 flex items-center justify-between gap-4">
          <h2 id="stop-photos" className="font-heading text-2xl text-muc">{format(t.photosTitle, { place: name })}</h2>
          <button type="button" onClick={() => dialog.current?.showModal()}
            className="btn-motion inline-flex min-h-11 items-center gap-2 rounded-full border border-nau-go/30 px-4 text-sm font-semibold text-muc hover:bg-kem">
            <Images aria-hidden className="h-4 w-4" />{format(t.seeAllPhotos, { n: stop.gallery.length })}
          </button>
        </div>
        <div className="flex snap-x snap-mandatory gap-3 overflow-x-auto md:grid md:grid-cols-6 md:overflow-visible">
          {stop.gallery.slice(1, 7).map((img, i) => (
            <Photo key={i} image={img} lang={lang} className="aspect-[4/3] w-60 shrink-0 snap-start rounded-2xl md:w-auto" />
          ))}
        </div>
      </section>
      <dialog ref={dialog} aria-label={format(t.seeAllPhotos, { n: stop.gallery.length })}
        className="m-auto max-h-[90vh] w-[min(64rem,95vw)] rounded-2xl bg-giay-do p-4 backdrop:bg-black/60">
        <div className="mb-3 flex justify-end">
          <button type="button" onClick={() => dialog.current?.close()} aria-label={t.closePhotos}
            className="inline-flex h-11 w-11 items-center justify-center rounded-full hover:bg-kem"><X aria-hidden className="h-5 w-5" /></button>
        </div>
        <div className="grid gap-3 sm:grid-cols-2">
          {stop.gallery.map((img, i) => <Photo key={i} image={img} lang={lang} showCaption className="aspect-[4/3] rounded-xl" />)}
        </div>
      </dialog>

      <section className="mx-auto grid max-w-6xl gap-5 px-4 pb-48 pt-10 md:grid-cols-3 md:px-8 lg:pb-40">
        <div className={card}>
          <h2 className="flex items-center gap-2 font-heading text-xl text-muc"><Stamp aria-hidden className="h-5 w-5 text-hong-sen" />{format(t.stampTitle, { place: name })}</h2>
          <p className="text-sm text-chu-phu">{t.stampText}</p>
          <Link href={passportHref} className={`${btnPrimary} mt-auto`}>{t.stampCta}</Link>
        </div>
        <div className={card}>
          <h2 className="flex items-center gap-2 font-heading text-xl text-muc"><MessageCircle aria-hidden className="h-5 w-5 text-hong-sen" />{t.askTam}</h2>
          <p className="text-sm text-chu-phu">{t.askTamText}</p>
          <button type="button" onClick={askTam} className="btn-motion mt-auto inline-flex min-h-12 items-center justify-center rounded-full border border-nau-go/30 text-sm font-semibold text-muc hover:bg-kem">{t.askTam}</button>
        </div>
        {next ? (
          <Link href={journeyPath(lang, tour.slug, next.slug)} className={`${card} hover:shadow-md`}>
            <p className="text-xs font-extrabold uppercase tracking-[.14em] text-hong-sen">{format(t.stopN, { n: index + 2 })}</p>
            <h2 className="font-heading text-2xl text-muc">{pick(next.name, lang)}</h2>
            <p className="text-sm text-chu-phu">{pick(next.teaser, lang)}</p>
            <span className="mt-auto font-semibold text-hong-sen">{format(t.nextStop, { name: pick(next.name, lang) })} ›</span>
          </Link>
        ) : (
          <Link href={journeyPath(lang, tour.slug)} className={`${card} hover:shadow-md`}>
            <h2 className="font-heading text-2xl text-muc">{pick(tour.name, lang)}</h2>
            <span className="mt-auto font-semibold text-hong-sen">{t.backToTour} ›</span>
          </Link>
        )}
      </section>

      <TamDialog tour={tour.slug} stop={stop.slug} lang={lang} line={line} />
    </main>
  );
}
