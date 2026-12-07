'use client';

import { useEffect, useRef, useState } from 'react';
import { ArrowLeft, ChevronRight, MapPinCheck, X } from 'lucide-react';
import { format, type Language, type Translations } from '../../lib/i18n';
import type { ProvinceDetail } from '../../lib/destinationsApi';
import { PhotosTab } from './tabs/PhotosTab';
import { LocationTab } from './tabs/LocationTab';
import { StoryTab } from './tabs/StoryTab';
import { track } from '../../lib/analytics';

interface Props {
  provinceName: string;
  detail: ProvinceDetail | null;
  /** Bấm vào ghim ⇒ mở thẳng điểm đó. */
  initialId: string | null;
  loading: boolean;
  error: boolean;
  language: Language;
  isAuthenticated: boolean;
  reducedMotion: boolean;
  t: Translations['journey']['map'];
  /** Điểm đã check-in (hiện dấu ✓ trong danh sách). */
  visitedIds?: ReadonlySet<string>;
  onClose: () => void;
}

const FOCUSABLE = 'a[href], button:not([disabled]), iframe, [tabindex]:not([tabindex="-1"])';

/**
 * V3-12: popup điểm đến — desktop panel kính mờ bên phải (~40%), mobile bottom sheet kéo xuống để đóng.
 * `role=dialog aria-modal`, bẫy focus, Esc đóng; trả focus do DestinationMap lo.
 */
export function DestinationPopup({ provinceName, detail, initialId, loading, error, language, isAuthenticated, reducedMotion, t, visitedIds, onClose }: Props) {
  const ref = useRef<HTMLDivElement>(null);
  const [chosen, setChosen] = useState<string | null>(initialId);
  const [drag, setDrag] = useState(0);
  const dragStart = useRef<number | null>(null);
  const destinations = detail?.destinations ?? [];
  // Danh sách điểm (cuộn dọc) ⇒ bấm một điểm mở chi tiết; tỉnh chỉ có 1 điểm ⇒ mở thẳng chi tiết.
  const d = destinations.find((x) => x.id === chosen) ?? (destinations.length === 1 ? destinations[0] : undefined);
  const p = t.popup;

  // Hiện: lò xo nhẹ (scale .92→1, y 24→0, mờ→rõ) ~320 ms; giảm chuyển động ⇒ hiện ngay.
  useEffect(() => { track('destination_open'); }, []);
  useEffect(() => {
    const el = ref.current;
    if (!el) return;
    // preventScroll: iPhone Safari cuộn cả trang khi focus phần tử trong lớp phủ cố định (trang hộ chiếu nhảy lên đầu).
    el.focus({ preventScroll: true });
    if (reducedMotion || typeof el.animate !== 'function') return;
    el.animate(
      [{ opacity: 0, transform: 'translateY(24px) scale(.92)' }, { opacity: 1, transform: 'translateY(0) scale(1)' }],
      { duration: 320, easing: 'cubic-bezier(.34,1.4,.64,1)' },
    );
  }, [reducedMotion]);

  const onKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Escape') { e.stopPropagation(); onClose(); return; }
    if (e.key !== 'Tab' || !ref.current) return;
    const items = Array.from(ref.current.querySelectorAll<HTMLElement>(FOCUSABLE)).filter((x) => x.offsetParent !== null);
    if (items.length === 0) return;
    const first = items[0], last = items[items.length - 1];
    if (e.shiftKey && document.activeElement === first) { e.preventDefault(); last.focus(); }
    else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first.focus(); }
  };

  // Bottom sheet (mobile): kéo tay cầm xuống quá 30% chiều cao ⇒ đóng.
  const onHandleDown = (e: React.PointerEvent) => {
    dragStart.current = e.clientY;
    (e.target as HTMLElement).setPointerCapture(e.pointerId);
  };
  const onHandleMove = (e: React.PointerEvent) => {
    if (dragStart.current !== null) setDrag(Math.max(0, e.clientY - dragStart.current));
  };
  const onHandleUp = () => {
    const h = ref.current?.offsetHeight ?? 1;
    dragStart.current = null;
    if (drag > h * 0.3) onClose(); else setDrag(0);
  };

  return (
    <div
      ref={ref}
      role="dialog"
      aria-modal="true"
      aria-labelledby="dest-popup-title"
      tabIndex={-1}
      onKeyDown={onKeyDown}
      style={drag ? { transform: `translateY(${drag}px)` } : undefined}
      className="fixed inset-x-0 bottom-0 z-40 flex max-h-[85svh] flex-col rounded-t-3xl border border-white/60 bg-[#FFFCF5] dark:border-[#ffffff1a] dark:bg-[#1E1D2B] shadow-[0_-12px_40px_rgba(43,39,35,0.18)] outline-none supports-[backdrop-filter]:bg-[#FFFCF5]/90 dark:supports-[backdrop-filter]:bg-[#1E1D2B]/92 supports-[backdrop-filter]:backdrop-blur-xl md:absolute md:inset-y-6 md:left-auto md:right-6 md:max-h-none md:w-[min(40%,520px)] md:rounded-3xl md:shadow-[0_18px_50px_rgba(43,39,35,0.18)]"
    >
      <div
        className="flex h-6 shrink-0 cursor-grab touch-none items-center justify-center md:hidden"
        onPointerDown={onHandleDown}
        onPointerMove={onHandleMove}
        onPointerUp={onHandleUp}
        onPointerCancel={onHandleUp}
        aria-hidden="true"
      >
        <span className="h-1.5 w-10 rounded-full bg-muc/20" />
      </div>

      <div className="flex items-start justify-between gap-3 px-5 pt-1 md:px-6 md:pt-6">
        <div className="flex min-w-0 items-start gap-2">
          {d && destinations.length > 1 && (
            <button type="button" onClick={() => setChosen(null)} aria-label={p.back}
              className="-ml-2 flex h-11 w-11 shrink-0 items-center justify-center rounded-full text-muc hover:bg-muc/5 focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
              <ArrowLeft className="h-5 w-5" strokeWidth={1.75} />
            </button>
          )}
          <div className="min-w-0">
            <p className="jn-meta text-nau-go">{d ? provinceName : format(t.count, { count: destinations.length })}</p>
            <h3 id="dest-popup-title" className="mt-1 font-serif text-2xl font-light leading-tight text-muc">{d?.name ?? provinceName}</h3>
          </div>
        </div>
        <button type="button" onClick={onClose} aria-label={p.close}
          className="flex h-11 w-11 shrink-0 items-center justify-center rounded-full text-muc hover:bg-muc/5 focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
          <X className="h-5 w-5" strokeWidth={1.75} />
        </button>
      </div>

      {loading || destinations.length === 0 ? (
        <div className="flex flex-1 items-center justify-center px-6 py-16 text-sm text-nau-go">
          {error ? t.loadError : (
            // V3-15: skeleton ảnh + vài dòng chữ thay vòng quay
            <div role="status" aria-label={t.loading} className="w-full animate-pulse space-y-3 motion-reduce:animate-none">
              <div className="aspect-[16/9] w-full rounded-xl bg-muc/[0.07]" />
              <div className="h-3 w-3/4 rounded bg-muc/[0.07]" />
              <div className="h-3 w-1/2 rounded bg-muc/[0.07]" />
            </div>
          )}
        </div>
      ) : (
        <div className="min-h-0 flex-1 overflow-y-auto overscroll-contain px-5 pb-6 pt-4 md:px-6">
          {!d ? (
            <ul aria-label={p.choose} className="space-y-2">
              {destinations.map((x) => {
                const thumb = x.images[0]?.thumbUrl ?? x.images[0]?.url;
                const visited = visitedIds?.has(x.id);
                return (
                  <li key={x.id}>
                    <button type="button" onClick={() => setChosen(x.id)}
                      className="flex w-full items-center gap-3 rounded-2xl border border-muc/10 bg-white/70 p-2 pr-3 text-left transition-colors hover:border-hong-sen/40 hover:bg-white focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
                      {thumb
                        // eslint-disable-next-line @next/next/no-img-element -- ảnh nhỏ R2
                        ? <img src={thumb} alt="" loading="lazy" className="h-16 w-16 shrink-0 rounded-xl bg-kem object-cover" />
                        : <span aria-hidden className="flex h-16 w-16 shrink-0 items-center justify-center rounded-xl bg-vang-non/30 font-serif text-xl text-nau-go">{x.name[0]}</span>}
                      <span className="min-w-0 flex-1">
                        <span className="block truncate font-medium text-muc">{x.name}</span>
                        {x.summary && <span className="mt-0.5 line-clamp-2 block text-sm text-nau-go">{x.summary}</span>}
                      </span>
                      {visited && <MapPinCheck aria-label={p.visited} className="h-5 w-5 shrink-0 text-xanh-la" strokeWidth={1.75} />}
                      <ChevronRight aria-hidden className="h-5 w-5 shrink-0 text-nau-go" strokeWidth={1.75} />
                    </button>
                  </li>
                );
              })}
            </ul>
          ) : (
            <div key={d.id} className="space-y-6">
              {d.images.length > 0 && <PhotosTab images={d.images} name={d.name} t={p} language={language} />}
              <StoryTab summary={d.summary} story={d.story} t={p} />
              <LocationTab destination={d} isAuthenticated={isAuthenticated} language={language} t={p} />
            </div>
          )}
        </div>
      )}
    </div>
  );
}
