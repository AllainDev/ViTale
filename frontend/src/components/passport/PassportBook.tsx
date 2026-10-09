'use client';

import { useEffect, useLayoutEffect, useRef, useSyncExternalStore, type ReactNode } from 'react';
import { ChevronLeft, ChevronRight } from 'lucide-react';
import { format, type Translations } from '../../lib/i18n';
import { PassportPage } from './PassportPage';
import { usePageFlip } from './usePageFlip';

export interface BookPage { key: string; node: ReactNode }

function useMedia(query: string) {
  return useSyncExternalStore(
    (cb) => { const m = window.matchMedia?.(query); m?.addEventListener('change', cb); return () => m?.removeEventListener('change', cb); },
    () => window.matchMedia?.(query).matches ?? false,
    () => false,
  );
}

const EASE = 'cubic-bezier(.22,1,.36,1)';
const BLANK = <PassportPage />;

/**
 * V3-13: cuốn hộ chiếu — desktop 2 trang mở (≤ 1100 px), mobile 1 trang. Lật bằng nút, ←/→, hoặc vuốt (> 30%).
 * Lật = một "tờ" xoay quanh gáy (rotateY, 500 ms); giảm chuyển động ⇒ đổi trang ngay.
 * `shake` tăng ⇒ rung trang 2 px (vừa đóng dấu).
 */
export function PassportBook({ pages, t, reducedMotion, shake = 0 }: {
  pages: BookPage[]; t: Translations['passportBook']; reducedMotion: boolean; shake?: number;
}) {
  const desktop = useMedia('(min-width: 768px)');
  const per = desktop ? 2 : 1;
  const sheets: BookPage[][] = [];
  for (let i = 0; i < pages.length; i += per) sheets.push(pages.slice(i, i + per));
  const { index, turning, dragDx, go, finish, bind } = usePageFlip(sheets.length, reducedMotion);
  const leafRef = useRef<HTMLDivElement>(null);
  const bookRef = useRef<HTMLDivElement>(null);

  const page = (s: number, k: number) => sheets[s]?.[k]?.node ?? BLANK;

  useLayoutEffect(() => {
    const el = leafRef.current;
    if (!turning || !el) return;
    const fwd = turning.dir === 1;
    const frames = desktop
      ? [{ transform: 'rotateY(0deg)' }, { transform: `rotateY(${fwd ? -180 : 180}deg)` }]
      : fwd ? [{ transform: 'rotateY(0deg)' }, { transform: 'rotateY(-180deg)' }]
        : [{ transform: 'rotateY(-180deg)' }, { transform: 'rotateY(0deg)' }];
    if (typeof el.animate !== 'function') { finish(); return; }
    const a = el.animate(frames, { duration: 500, easing: EASE, fill: 'forwards' });
    a.onfinish = finish;
    return () => { a.onfinish = null; };
  }, [turning, desktop, finish]);

  useEffect(() => {
    const el = bookRef.current;
    if (!shake || reducedMotion || !el || typeof el.animate !== 'function') return;
    el.animate([{ transform: 'translateX(0)' }, { transform: 'translateX(-2px)' }, { transform: 'translateX(2px)' }, { transform: 'translateX(0)' }],
      { duration: 180, iterations: 2 });
  }, [shake, reducedMotion]);

  // Lớp nền + tờ đang lật (xem usePageFlip). Mỗi trang chỉ xuất hiện ở đúng một chỗ.
  let base: ReactNode[];
  let leaf: { front: ReactNode; back: ReactNode; side: 'left' | 'right' | 'full'; origin: string } | null = null;
  if (!turning) {
    base = desktop ? [page(index, 0), page(index, 1)] : [page(index, 0)];
  } else if (desktop) {
    const { from, to, dir } = turning;
    if (dir === 1) {
      base = [page(from, 0), page(to, 1)];
      leaf = { front: page(from, 1), back: page(to, 0), side: 'right', origin: 'left center' };
    } else {
      base = [page(to, 0), page(from, 1)];
      leaf = { front: page(from, 0), back: page(to, 1), side: 'left', origin: 'right center' };
    }
  } else {
    const { from, to, dir } = turning;
    base = [page(dir === 1 ? to : from, 0)];
    leaf = { front: page(dir === 1 ? from : to, 0), back: BLANK, side: 'full', origin: 'left center' };
  }

  const navBtn = 'inline-flex h-11 w-11 items-center justify-center rounded-full border border-nau-go/30 bg-kem text-muc transition-colors hover:bg-giay-do-dam disabled:opacity-40 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-hong-sen';

  return (
    <div className="mx-auto w-full max-w-[1100px]">
      <div
        ref={bookRef}
        tabIndex={0}
        role="region"
        aria-roledescription="book"
        aria-label={format(t.pageOf, { n: index + 1, total: sheets.length })}
        data-testid="passport-book"
        className="relative h-[640px] rounded-2xl shadow-[0_22px_40px_-24px_rgba(43,39,35,.55)] outline-none [perspective:2400px] focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-hong-sen md:h-[700px]"
        style={{ touchAction: 'pan-y' }}
        {...bind}
      >
        <div
          className="grid h-full grid-cols-1 md:grid-cols-2"
          style={dragDx ? { transform: `translateX(${dragDx * 0.25}px)` } : undefined}
        >
          {base.map((n, i) => <div key={i} className="h-full min-h-0">{n}</div>)}
        </div>
        {leaf && (
          <div
            ref={leafRef}
            aria-hidden
            inert
            className={`pointer-events-none absolute inset-y-0 ${leaf.side === 'right' ? 'left-1/2 w-1/2' : leaf.side === 'left' ? 'left-0 w-1/2' : 'left-0 w-full'}`}
            style={{ transformStyle: 'preserve-3d', transformOrigin: leaf.origin }}
          >
            <div className="absolute inset-0 [backface-visibility:hidden]">{leaf.front}</div>
            <div className="absolute inset-0 [backface-visibility:hidden]" style={{ transform: 'rotateY(180deg)' }}>{leaf.back}</div>
          </div>
        )}
      </div>
      <div className="mt-4 flex items-center justify-center gap-4">
        <button type="button" className={navBtn} onClick={() => go(-1)} disabled={index === 0 || !!turning} aria-label={t.prev}>
          <ChevronLeft className="h-5 w-5" strokeWidth={1.75} />
        </button>
        <span className="min-w-24 text-center text-sm text-nau-go" aria-live="polite">{format(t.pageOf, { n: index + 1, total: sheets.length })}</span>
        <button type="button" className={navBtn} onClick={() => go(1)} disabled={index >= sheets.length - 1 || !!turning} aria-label={t.next}>
          <ChevronRight className="h-5 w-5" strokeWidth={1.75} />
        </button>
      </div>
    </div>
  );
}
