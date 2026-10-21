'use client';

import { useEffect, useRef, useState, useSyncExternalStore } from 'react';
import { Play, ScanLine } from 'lucide-react';
import type { Language, Translations } from '../../lib/i18n';
import { pathFor } from '../../lib/routes';
import { useAuth } from '../../context/AuthContext';
import gsap from 'gsap';
import { SCENES } from './unlockGuideScenes';

const RM = '(prefers-reduced-motion: reduce)';
function useReducedMotion() {
  return useSyncExternalStore(
    (cb) => { const m = window.matchMedia?.(RM); m?.addEventListener('change', cb); return () => m?.removeEventListener('change', cb); },
    () => window.matchMedia?.(RM).matches ?? false,
    () => false,
  );
}

const STEP = 2; // giây mỗi cảnh ⇒ ~8 s/vòng

/**
 * V3-14: hướng dẫn mở khoá — mua hộp → lấy thẻ câu chuyện → quét QR → Nàng Tấm hiện 3D.
 * Chỉ chạy khi trong khung nhìn và tab đang hiện; giảm chuyển động ⇒ 4 hình tĩnh xếp hàng.
 * Bấm 1 bước ⇒ nhảy tới cảnh đó và dừng; nút phát lại.
 */
export default function UnlockGuide({ t, language, compact = false }: { t: Translations; language: Language; compact?: boolean }) {
  const g = t.unlockGuide;
  const { isAuthenticated } = useAuth();
  const reduced = useReducedMotion();
  const svgRef = useRef<SVGSVGElement>(null);
  const tlRef = useRef<gsap.core.Timeline | null>(null);
  const [active, setActive] = useState(0);
  const [paused, setPaused] = useState(false);
  const pausedRef = useRef(false);

  useEffect(() => {
    const svg = svgRef.current;
    if (reduced || !svg) return;
    const q = (s: string) => svg.querySelector(`[data-part="${s}"]`);
    const scenes = Array.from(svg.querySelectorAll('[data-scene]'));
    const tl = gsap.timeline({ repeat: -1, paused: true, onUpdate: () => setActive(Math.min(3, Math.floor(tl.time() / STEP))) });
    scenes.forEach((s, i) => {
      tl.addLabel(`s${i}`, i * STEP);
      tl.fromTo(s, { opacity: 0 }, { opacity: 1, duration: 0.25 }, i * STEP);
      tl.to(s, { opacity: 0, duration: 0.25 }, (i + 1) * STEP - 0.25);
    });
    tl.fromTo(q('lid'), { rotation: 0, y: 0 }, { rotation: -28, y: -10, svgOrigin: '84 120', duration: 0.8, ease: 'power2.out' }, 0.3);
    tl.fromTo(q('card'), { y: 70 }, { y: 0, duration: 0.6, ease: 'power2.out' }, STEP + 0.2);
    tl.fromTo(q('card-front'), { opacity: 1, scaleX: 1 }, { scaleX: 0, svgOrigin: '160 88', duration: 0.25 }, STEP + 0.9);
    tl.fromTo(q('card-back'), { scaleX: 0 }, { scaleX: 1, svgOrigin: '160 88', duration: 0.25 }, STEP + 1.15);
    tl.fromTo(q('phone'), { x: 70, opacity: 0 }, { x: 0, opacity: 1, duration: 0.5, ease: 'power2.out' }, 2 * STEP + 0.2);
    tl.fromTo(q('scanline'), { y: -24 }, { y: 24, duration: 0.4, repeat: 2, yoyo: true, ease: 'sine.inOut' }, 2 * STEP + 0.6);
    tl.fromTo(q('frame'), { opacity: 1 }, { opacity: 0.2, duration: 0.15, repeat: 3, yoyo: true }, 2 * STEP + 1.1);
    tl.fromTo(q('tam'), { opacity: 0, y: 8 }, { opacity: 1, y: 0, duration: 0.5 }, 3 * STEP + 0.25);
    tl.fromTo(q('shackle'), { rotation: 0, y: 0 }, { rotation: -25, y: -5, svgOrigin: '153 178', duration: 0.3, ease: 'back.out(2)' }, 3 * STEP + 0.8);
    tlRef.current = tl;

    let visible = false;
    const sync = () => { if (visible && !document.hidden && !pausedRef.current) tl.play(); else tl.pause(); };
    const io = typeof IntersectionObserver === 'function'
      ? new IntersectionObserver(([e]) => { visible = e.isIntersecting; sync(); }, { threshold: 0.3 })
      : null;
    if (io) io.observe(svg); else { visible = true; sync(); }
    document.addEventListener('visibilitychange', sync);
    return () => { io?.disconnect(); document.removeEventListener('visibilitychange', sync); tl.kill(); tlRef.current = null; };
  }, [reduced]);

  const jump = (i: number) => {
    setActive(i);
    if (!tlRef.current) return;
    pausedRef.current = true;
    setPaused(true);
    tlRef.current.seek(i * STEP + STEP - 0.3).pause(); // dừng ở trạng thái đã xong của cảnh
  };
  const replay = () => {
    pausedRef.current = false;
    setPaused(false);
    tlRef.current?.restart();
  };

  const scanTarget = `${pathFor(language, 'assistant')}?scan=1`;
  const scanHref = isAuthenticated ? scanTarget : `/${language}/login?returnTo=${encodeURIComponent(scanTarget)}`;

  return (
    <section aria-labelledby="unlock-guide-title" data-testid="unlock-guide"
      className={`rounded-2xl border border-nau-go/15 bg-giay-vang text-muc ${compact ? 'p-4' : 'p-6 md:p-10'}`}>
      {!compact && (
        <>
          <h2 id="unlock-guide-title" className="font-serif text-2xl md:text-3xl">{g.title}</h2>
          <p className="mt-2 max-w-xl text-sm text-chu-phu">{g.lead}</p>
        </>
      )}
      {compact && <h2 id="unlock-guide-title" className="sr-only">{g.title}</h2>}

      {reduced ? (
        <ul className="mt-6 grid grid-cols-2 gap-3 md:grid-cols-4" role="img" aria-label={g.aria}>
          {SCENES.map((Scene, i) => (
            <li key={i} className="rounded-xl bg-kem p-2">
              <svg viewBox="0 0 320 240" className="h-auto w-full text-muc" aria-hidden><Scene /></svg>
            </li>
          ))}
        </ul>
      ) : (
        <div className={`mx-auto rounded-xl bg-kem ${compact ? 'mt-1 max-w-[200px]' : 'mt-6 max-w-md'}`}>
          <svg ref={svgRef} viewBox="0 0 320 240" role="img" aria-label={g.aria} className="h-auto w-full text-muc">
            {SCENES.map((Scene, i) => <Scene key={i} />)}
          </svg>
        </div>
      )}

      <ol className={`grid grid-cols-2 ${compact ? 'mt-3 gap-1' : 'mt-5 gap-2 md:grid-cols-4'}`}>
        {g.steps.map((s, i) => (
          <li key={i}>
            <button type="button" onClick={() => jump(i)} aria-current={active === i ? 'step' : undefined}
              className={`flex min-h-11 w-full items-start gap-2 rounded-lg px-2 py-2 text-left text-sm transition-colors hover:bg-kem focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen ${active === i && !reduced ? 'font-semibold text-muc' : 'text-chu-phu'}`}>
              <span className={`inline-flex h-6 w-6 shrink-0 items-center justify-center rounded-full border text-xs ${active === i && !reduced ? 'border-hong-sen bg-hong-sen text-white' : 'border-nau-go/40'}`}>{i + 1}</span>
              <span>{s}</span>
            </button>
          </li>
        ))}
      </ol>
      {/* compact (màn hết lượt): bỏ dòng ghi chú, nút quét rộng hết khung ⇒ vừa một màn hình điện thoại */}
      {!compact && <p className="mt-3 text-sm text-chu-phu">{g.qrNote}</p>}

      <div className={`flex flex-wrap items-center gap-3 ${compact ? 'mt-3' : 'mt-5'}`}>
        <a href={scanHref} className={`${compact ? 'flex w-full justify-center' : 'inline-flex'} min-h-11 items-center gap-2 rounded-full bg-vang-non px-6 text-sm font-semibold text-muc transition-colors hover:bg-vang-lua focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-hong-sen`}>
          <ScanLine className="h-4 w-4" strokeWidth={1.75} aria-hidden /> {g.scanNow}
        </a>
        {paused && !reduced && (
          <button type="button" onClick={replay} className="inline-flex min-h-11 items-center gap-2 rounded-full border border-nau-go/30 px-5 text-sm hover:bg-kem focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
            <Play className="h-4 w-4" strokeWidth={1.75} aria-hidden /> {g.replay}
          </button>
        )}
      </div>
    </section>
  );
}
