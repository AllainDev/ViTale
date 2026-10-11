'use client';

import { useEffect, useRef, useState } from 'react';
import { X } from 'lucide-react';
import type { Language, Translations } from '../../lib/i18n';
import type { ProvinceDetail } from '../../lib/destinationsApi';
import { PhotosTab } from './tabs/PhotosTab';
import { LocationTab } from './tabs/LocationTab';
import { StoryTab } from './tabs/StoryTab';
import { track } from '../../lib/analytics';

type Tab = 'photos' | 'location' | 'story';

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
  /** Hộ chiếu số: điểm chưa có ảnh ⇒ mở thẳng tab Vị trí & check-in. */
  initialTab?: Tab;
  onClose: () => void;
}

const FOCUSABLE = 'a[href], button:not([disabled]), iframe, [tabindex]:not([tabindex="-1"])';

/**
 * V3-12: popup điểm đến — desktop panel kính mờ bên phải (~40%), mobile bottom sheet kéo xuống để đóng.
 * `role=dialog aria-modal`, bẫy focus, Esc đóng; trả focus do DestinationMap lo.
 */
export function DestinationPopup({ provinceName, detail, initialId, loading, error, language, isAuthenticated, reducedMotion, t, initialTab, onClose }: Props) {
  const ref = useRef<HTMLDivElement>(null);
  const [tab, setTab] = useState<Tab>(initialTab ?? 'photos');
  const [chosen, setChosen] = useState<string | null>(initialId);
  const [drag, setDrag] = useState(0);
  const dragStart = useRef<number | null>(null);
  const destinations = detail?.destinations ?? [];
  const d = destinations.find((x) => x.id === chosen) ?? destinations[0];
  const p = t.popup;

  // Hiện: lò xo nhẹ (scale .92→1, y 24→0, mờ→rõ) ~320 ms; giảm chuyển động ⇒ hiện ngay.
  useEffect(() => { track('destination_open'); }, []);
  useEffect(() => {
    const el = ref.current;
    if (!el) return;
    el.focus();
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

  // Điểm chưa có ảnh lẫn câu chuyện (bản đồ hộ chiếu) ⇒ chỉ còn tab Vị trí.
  const tabs: Tab[] = d && d.images.length === 0 && !d.story ? ['location'] : ['photos', 'location', 'story'];
  const shown = tabs.includes(tab) ? tab : tabs[0];

  return (
    <div
      ref={ref}
      role="dialog"
      aria-modal="true"
      aria-labelledby="dest-popup-title"
      tabIndex={-1}
      onKeyDown={onKeyDown}
      style={drag ? { transform: `translateY(${drag}px)` } : undefined}
      className="fixed inset-x-0 bottom-0 z-40 flex max-h-[85svh] flex-col rounded-t-3xl border border-white/60 bg-[#FFFCF5] shadow-[0_-12px_40px_rgba(43,39,35,0.18)] outline-none supports-[backdrop-filter]:bg-[#FFFCF5]/90 supports-[backdrop-filter]:backdrop-blur-xl md:absolute md:inset-y-6 md:bottom-auto md:left-auto md:right-6 md:max-h-none md:w-[min(40%,520px)] md:rounded-3xl md:shadow-[0_18px_50px_rgba(43,39,35,0.18)]"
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
        <div className="min-w-0">
          <p className="jn-meta text-nau-go">{provinceName}</p>
          <h3 id="dest-popup-title" className="mt-1 font-serif text-2xl font-light leading-tight text-muc">{d?.name ?? provinceName}</h3>
        </div>
        <button type="button" onClick={onClose} aria-label={p.close}
          className="flex h-11 w-11 shrink-0 items-center justify-center rounded-full text-muc hover:bg-muc/5 focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
          <X className="h-5 w-5" strokeWidth={1.75} />
        </button>
      </div>

      {destinations.length > 1 && (
        <div className="mt-3 flex gap-2 overflow-x-auto px-5 pb-1 md:px-6" role="group" aria-label={p.choose}>
          {destinations.map((x) => (
            <button key={x.id} type="button" aria-pressed={x.id === d?.id} onClick={() => { setChosen(x.id); setTab(initialTab ?? 'photos'); }}
              className={`min-h-11 shrink-0 rounded-full border px-4 text-sm transition-colors focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen ${x.id === d?.id ? 'border-hong-sen bg-hong-sen text-white' : 'border-muc/15 bg-white text-muc hover:border-muc/40'}`}>
              {x.name}
            </button>
          ))}
        </div>
      )}

      {loading || !d ? (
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
        <>
          <div role="tablist" aria-label={d.name} className="mt-4 flex shrink-0 gap-1 border-b border-muc/10 px-5 md:px-6">
            {tabs.map((k) => (
              <button key={k} type="button" role="tab" id={`dest-tab-${k}`} aria-selected={shown === k} aria-controls={`dest-panel-${k}`}
                onClick={() => setTab(k)}
                onKeyDown={(e) => {
                  if (e.key !== 'ArrowRight' && e.key !== 'ArrowLeft') return;
                  const next = tabs[(tabs.indexOf(k) + (e.key === 'ArrowRight' ? 1 : tabs.length - 1)) % tabs.length];
                  setTab(next);
                  document.getElementById(`dest-tab-${next}`)?.focus();
                }}
                tabIndex={shown === k ? 0 : -1}
                className={`-mb-px min-h-11 border-b-2 px-3 text-sm transition-colors focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen ${shown === k ? 'border-hong-sen font-medium text-hong-sen' : 'border-transparent text-nau-go hover:text-muc'}`}>
                {p.tabs[k]}
              </button>
            ))}
          </div>
          <div role="tabpanel" id={`dest-panel-${shown}`} aria-labelledby={`dest-tab-${shown}`} className="min-h-0 flex-1 overflow-y-auto px-5 py-5 md:px-6">
            {shown === 'photos' && <PhotosTab key={d.id} images={d.images} name={d.name} t={p} language={language} />}
            {shown === 'location' && <LocationTab key={d.id} destination={d} isAuthenticated={isAuthenticated} language={language} t={p} />}
            {shown === 'story' && <StoryTab summary={d.summary} story={d.story} t={p} />}
          </div>
        </>
      )}
    </div>
  );
}
