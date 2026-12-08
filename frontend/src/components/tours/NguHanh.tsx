'use client';

import { useEffect, useRef, useState } from 'react';
import { ArrowDown } from 'lucide-react';
import type { Lang } from '@/lib/routes';
import { format, tr } from '@/lib/i18n';
import { ELEMENT_INFO, ELEMENTS, pick, type Element, type Stop } from '@/lib/journey';
import { usePrefersReducedMotion } from '../journey/ui';
import { Photo } from './parts';

const EASE = 'cubic-bezier(.22,.8,.25,1)';
/** Pha màu hành vào nền/chữ của theme ⇒ một công thức đúng cho cả giao diện sáng lẫn tối. */
const mix = (c: string, pct: number, base = 'var(--color-giay-do)') => `color-mix(in srgb, ${c} ${pct}%, ${base})`;
/** Chữ màu hành: kéo về phía màu chữ chính để đủ tương phản trên nền sáng và tối. */
const ink = (c: string) => mix(c, 45, 'var(--color-muc)');
/** Mỗi hành một kiểu hạt: lá rơi, tàn lửa bay lên, hạt đất lắng, khói trầm, mưa. */
const PARTICLE: Record<Element, { w: number; h: number; r: string; bg: string; f: string; a: string; top: number; dur: number }> = {
  moc: { w: 14, h: 8, r: '0 80% 0 80%', bg: '#8EDB9E', f: 'none', a: 'nh-fall', top: -5, dur: 8 },
  hoa: { w: 6, h: 6, r: '50%', bg: '#FFB15C', f: 'drop-shadow(0 0 6px #FF7A3D)', a: 'nh-rise', top: 98, dur: 5 },
  tho: { w: 5, h: 5, r: '1px', bg: '#F0CF78', f: 'none', a: 'nh-drop', top: -5, dur: 8 },
  kim: { w: 60, h: 60, r: '50%', bg: 'rgba(235,230,218,.16)', f: 'blur(8px)', a: 'nh-smoke', top: 85, dur: 8 },
  thuy: { w: 2, h: 22, r: '2px', bg: 'rgba(170,210,255,.75)', f: 'none', a: 'nh-drop', top: -8, dur: 1.5 },
};
const CSS = `
@keyframes nh-fall{0%{transform:translate(0,-40px) rotate(0);opacity:0}10%{opacity:.9}100%{transform:translate(60px,700px) rotate(540deg);opacity:0}}
@keyframes nh-rise{0%{transform:translate(0,0);opacity:0}15%{opacity:1}100%{transform:translate(30px,-700px);opacity:0}}
@keyframes nh-drop{0%{transform:translateY(-60px);opacity:0}15%{opacity:.85}100%{transform:translateY(700px);opacity:0}}
@keyframes nh-smoke{0%{transform:translateY(0) scale(.5);opacity:0}30%{opacity:.6}100%{transform:translateY(-420px) scale(2.2);opacity:0}}
@keyframes nh-breathe{0%,100%{transform:scale(1)}50%{transform:scale(1.06)}}
@keyframes nh-cue{0%,100%{transform:translateY(0)}50%{transform:translateY(5px)}}`;

/** Vị trí 5 nút trên vòng (% của khung), Mộc ở đỉnh, đi theo chiều kim đồng hồ. */
const NODE = ELEMENTS.map((_, i) => {
  const a = ((-90 + i * 72) * Math.PI) / 180;
  return { x: 50 + 40 * Math.cos(a), y: 50 + 40 * Math.sin(a) };
});
const STAR = [0, 2, 4, 1, 3].map((i) => `${NODE[i].x.toFixed(1)},${NODE[i].y.toFixed(1)}`).join(' ');

/**
 * Năm giác quan theo ngũ hành: vùng ghim (sticky), cuộn trang ⇒ vòng ngũ hành xoay liên tục theo vòng tương sinh,
 * hành ở đỉnh mở giác quan của nó (lộ ra bằng vòng tròn loang). Bấm một hành ⇒ cuộn tới đó.
 */
export function NguHanh({ stop, lang, onActive }: { stop: Stop; lang: Lang; onActive: (i: number) => void }) {
  const t = tr(lang).tours;
  const reduced = usePrefersReducedMotion();
  const sec = useRef<HTMLDivElement>(null);
  const pin = useRef<HTMLDivElement>(null);
  const last = useRef(-1);
  const [p, setP] = useState(0);
  // p bị kẹp về 0 cả khi chưa cuộn tới vòng ⇒ cần cờ riêng, không thì vào Mộc lần đầu không báo (Tấm không đọc câu Mộc).
  const [reached, setReached] = useState(false);
  const [wide, setWide] = useState(false);
  const idx = Math.round(p * 4);

  useEffect(() => {
    let raf = 0;
    const measure = () => {
      raf = 0;
      const s = sec.current, k = pin.current;
      if (!s || !k) return;
      const total = s.offsetHeight - k.offsetHeight;
      if (total <= 0) return;
      const top = parseFloat(getComputedStyle(k).top) || 0;
      const raw = (top - s.getBoundingClientRect().top) / total;
      setReached(raw >= 0);
      setP(Math.min(1, Math.max(0, raw)));
    };
    const onScroll = () => { if (!raf) raf = requestAnimationFrame(measure); };
    const mq = window.matchMedia('(min-width: 1024px)');
    const onMq = () => setWide(mq.matches);
    onMq();
    measure();
    window.addEventListener('scroll', onScroll, { passive: true });
    window.addEventListener('resize', onScroll);
    mq.addEventListener('change', onMq);
    return () => {
      cancelAnimationFrame(raf);
      window.removeEventListener('scroll', onScroll);
      window.removeEventListener('resize', onScroll);
      mq.removeEventListener('change', onMq);
    };
  }, []);

  // Chỉ báo khi hành thật sự đổi (không phải mỗi khung hình cuộn) ⇒ Tấm nói câu của giác quan đó.
  useEffect(() => {
    if (!reached || idx === last.current) return;
    last.current = idx;
    onActive(idx);
  }, [idx, reached, onActive]);

  const go = (i: number) => {
    const s = sec.current, k = pin.current;
    if (!s || !k) return;
    const total = s.offsetHeight - k.offsetHeight;
    const top = parseFloat(getComputedStyle(k).top) || 0;
    window.scrollTo({ top: window.scrollY + s.getBoundingClientRect().top - top + (total * i) / 4, behavior: reduced ? 'auto' : 'smooth' });
  };

  const rot = -p * 288;
  const cur = ELEMENTS[idx];
  const info = ELEMENT_INFO[cur];
  const origin = wide ? '0% 50%' : '50% 0%';
  const tr8 = (v: string) => (reduced ? 'none' : v);

  return (
    <section aria-labelledby="ngu-hanh-title">
      <style>{CSS}</style>
      <div className="mx-auto max-w-6xl space-y-2 px-4 pb-4 pt-10 md:px-8 md:pt-14">
        <p className="text-xs font-extrabold uppercase tracking-[.14em] text-hong-sen">{t.nguHanhKicker}</p>
        <h2 id="ngu-hanh-title" className="font-heading text-3xl text-muc md:text-4xl">{format(t.nguHanhTitle, { place: pick(stop.name, lang) })}</h2>
        <p className="max-w-3xl text-chu-phu">{t.nguHanhIntro}</p>
      </div>

      <div ref={sec} className="relative" style={{ height: 'calc(100svh + 280svh)' }}>
        <div
          ref={pin}
          className="sticky top-14 h-[calc(100svh-3.5rem)] overflow-hidden text-muc lg:top-16 lg:h-[calc(100svh-4rem)]"
          style={{ background: `radial-gradient(80% 80% at ${wide ? '22% 50%' : '50% 18%'}, ${mix(info.color, 24)} 0%, var(--color-giay-do) 72%)`, transition: tr8('background 0.9s ease') }}
        >
          <div className="mx-auto flex h-full max-w-6xl flex-col gap-4 px-4 pb-40 pt-5 lg:flex-row lg:items-center lg:gap-12 lg:px-8 lg:py-6">
            <div className="flex items-center gap-5 lg:w-[400px] lg:shrink-0 lg:flex-col lg:gap-7">
              <div className="relative h-[180px] w-[180px] shrink-0 lg:h-[400px] lg:w-[400px]">
                <span aria-hidden className="absolute -top-3 left-1/2 -translate-x-1/2 border-x-[8px] border-t-[12px] border-x-transparent lg:-top-4 lg:border-x-[10px] lg:border-t-[14px]" style={{ borderTopColor: info.color, transition: tr8('border-color .6s ease') }} />
                <div className="absolute inset-0" style={{ transform: `rotate(${rot}deg)`, transition: tr8(`transform .7s ${EASE}`) }}>
                  <svg aria-hidden viewBox="0 0 100 100" className="absolute inset-0 h-full w-full">
                    <circle cx="50" cy="50" r="40" fill="none" stroke="currentColor" strokeOpacity=".3" strokeWidth=".5" strokeDasharray="1.3 1.8" />
                    <polygon points={STAR} fill="none" stroke="currentColor" strokeOpacity=".12" strokeWidth=".4" />
                  </svg>
                  {ELEMENTS.map((el, i) => {
                    const on = i === idx;
                    const c = ELEMENT_INFO[el].color;
                    return (
                      <button
                        key={el}
                        type="button"
                        onClick={() => go(i)}
                        aria-current={on ? 'step' : undefined}
                        aria-label={`${t.elements[el]} – ${t.senses[ELEMENT_INFO[el].sense]}`}
                        className="absolute h-[23%] w-[23%] -translate-x-1/2 -translate-y-1/2 rounded-full border-2"
                        style={{
                          left: `${NODE[i].x}%`, top: `${NODE[i].y}%`, borderColor: on ? c : ink(c),
                          background: on ? c : 'var(--color-giay-do)', color: on ? '#16161F' : ink(c),
                          boxShadow: on ? `0 0 0 6px ${c}40, 0 0 36px ${c}` : 'none',
                          transition: tr8('background .6s ease, color .6s ease, box-shadow .6s ease'),
                        }}
                      >
                        <span className="flex h-full w-full flex-col items-center justify-center" style={{ transform: `rotate(${-rot}deg) scale(${on ? 1.12 : 1})`, transition: tr8(`transform .7s ${EASE}`) }}>
                          <span aria-hidden className="font-serif text-base leading-none lg:text-2xl">{ELEMENT_INFO[el].glyph}</span>
                          <span className="text-[10px] font-extrabold lg:text-xs">{t.elements[el]}</span>
                        </span>
                      </button>
                    );
                  })}
                </div>
                <div
                  aria-hidden
                  className="absolute left-[30%] top-[30%] flex h-[40%] w-[40%] flex-col items-center justify-center rounded-full text-center"
                  style={{ background: `radial-gradient(circle, ${info.color}55 0%, transparent 70%)`, animation: reduced ? 'none' : 'nh-breathe 4s ease-in-out infinite' }}
                >
                  <span className="font-heading text-sm font-bold capitalize lg:text-2xl">{t.senses[info.sense]}</span>
                  <span className="text-[11px] font-bold uppercase tracking-[.14em] lg:text-xs" style={{ color: ink(info.color) }}>{t.organs[info.sense]}</span>
                </div>
              </div>
              <div className="flex min-w-0 flex-col gap-2 lg:items-center">
                <div aria-hidden className="flex items-center gap-1.5">
                  {ELEMENTS.map((el, i) => (
                    <span key={el} className="h-2 rounded-full" style={{ width: i === idx ? 28 : 8, background: i === idx ? ELEMENT_INFO[el].color : 'color-mix(in srgb, var(--color-muc) 20%, transparent)', transition: tr8(`width .6s ${EASE}, background .6s ease`) }} />
                  ))}
                </div>
                <p aria-live="polite" className="text-sm font-bold lg:text-base">
                  {format(t.stepLabel, { n: idx + 1, el: t.elements[cur], sense: t.senses[info.sense] })}
                </p>
                <p className="flex items-center gap-1.5 text-xs text-chu-phu">
                  <ArrowDown aria-hidden className="h-3.5 w-3.5" style={{ animation: reduced ? 'none' : 'nh-cue 1.6s ease-in-out infinite' }} />
                  {t.scrollHint}
                </p>
              </div>
            </div>

            <div className="relative min-h-0 flex-1 lg:h-[600px] lg:max-h-full">
              {stop.senses.map((s, i) => {
                const on = i === idx;
                const el = ELEMENT_INFO[s.element];
                const part = PARTICLE[s.element];
                return (
                  <article
                    key={s.element}
                    aria-hidden={!on}
                    inert={!on}
                    className="absolute inset-0 flex flex-col gap-3 overflow-hidden rounded-3xl p-3 lg:grid lg:grid-cols-2 lg:gap-9 lg:p-9"
                    style={{
                      background: `radial-gradient(120% 100% at ${origin}, ${mix(el.color, 34)} 0%, ${mix(el.color, 10)} 60%, var(--color-giay-do) 100%)`,
                      border: `1px solid ${mix(el.color, 35, 'transparent')}`,
                      clipPath: `circle(${on ? '150%' : '0%'} at ${origin})`,
                      opacity: on ? 1 : 0,
                      transition: tr8(`clip-path 1.1s ${EASE}, opacity .7s ease`),
                    }}
                  >
                    <div aria-hidden className="pointer-events-none absolute inset-0">
                      {on && !reduced && Array.from({ length: 14 }, (_, k) => (
                        <span
                          key={k}
                          className="absolute opacity-0"
                          style={{
                            left: `${(k * 37 + 7) % 100}%`, top: `${part.top}%`, width: part.w, height: part.h, borderRadius: part.r,
                            background: part.bg, filter: part.f,
                            animation: `${part.a} ${(part.dur * (0.8 + ((k * 13) % 7) / 10)).toFixed(2)}s linear ${((k * 0.53) % part.dur).toFixed(2)}s infinite`,
                          }}
                        />
                      ))}
                    </div>
                    <div className="relative h-32 shrink-0 overflow-hidden rounded-2xl shadow-xl sm:h-44 lg:h-full" style={{ transform: `scale(${on ? 1 : 1.12})`, transition: tr8(`transform 1.4s ${EASE}`) }}>
                      <Photo image={s.image} lang={lang} className="h-full w-full" />
                    </div>
                    <div className="relative flex flex-col justify-center gap-2 lg:gap-4" style={{ transform: `translateY(${on ? 0 : 24}px)`, transition: tr8(`transform .9s ${EASE} .15s`) }}>
                      <p className="text-xs font-extrabold uppercase tracking-[.14em]" style={{ color: ink(el.color) }}>
                        {t.elements[s.element]} · {t.senses[el.sense]} · {t.organs[el.sense]}
                      </p>
                      <h3 className="font-heading text-[22px] leading-tight text-muc lg:text-[38px]">{pick(s.title, lang)}</h3>
                      <p className="text-sm leading-relaxed text-chu-phu lg:text-[17px] lg:leading-[1.65]">{pick(s.text, lang)}</p>
                    </div>
                  </article>
                );
              })}
            </div>
          </div>
        </div>
      </div>
    </section>
  );
}
