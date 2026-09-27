'use client';

import { useRef, useState } from 'react';
import { Minus, Plus } from 'lucide';
import type { Translations } from '../../lib/i18n';
import { gsap, useGSAP } from './motion';
import { MorphIcon, usePrefersReducedMotion } from './ui';
import { VN_MAP_VIEWBOX, VN_OUTLINE, VN_POINTS } from './vnMapData';

/**
 * Bản đồ Việt Nam vẽ nét mực: đường viền tự vẽ ra khi cuộn tới, miền Bắc có núi,
 * miền Trung có sóng, miền Nam có sông. Rê chuột/chạm/Tab vào một điểm đến để thắp sáng.
 * Có Hoàng Sa, Trường Sa (Việt Nam).
 */
type PlaceKey = keyof Translations['journey']['map']['places'];

const REGIONS: { key: 'north' | 'central' | 'south'; places: PlaceKey[] }[] = [
  { key: 'north', places: ['sapa', 'ninhbinh', 'halong'] },
  { key: 'central', places: ['phongnha', 'hue', 'danang', 'hoian'] },
  { key: 'south', places: ['hcmc', 'mekong', 'phuquoc'] },
];

/** Nhãn đặt bên trái hay phải chấm để không đè lên nhau. */
const LABEL_SIDE: Partial<Record<PlaceKey, 'left' | 'right'>> = {
  sapa: 'left', ninhbinh: 'left', phongnha: 'left', hue: 'left', hcmc: 'right', mekong: 'left', phuquoc: 'left', danang: 'right', hoian: 'right', halong: 'right',
};

export function VietnamInkMap({ t }: { t: Translations }) {
  const m = t.journey.map;
  const [active, setActive] = useState<PlaceKey | null>(null);
  const root = useRef<HTMLElement>(null);
  const reduced = usePrefersReducedMotion();

  useGSAP(
    () => {
      if (reduced) return;
      const outline = root.current?.querySelector<SVGPathElement>('[data-outline]');
      if (!outline) return;
      const len = outline.getTotalLength();
      gsap.fromTo(
        outline,
        { strokeDasharray: len, strokeDashoffset: len },
        { strokeDashoffset: 0, duration: 3.2, ease: 'power2.inOut', scrollTrigger: { trigger: outline, start: 'top 80%', once: true } },
      );
      gsap.from(root.current!.querySelectorAll('[data-map-fade]'), {
        opacity: 0,
        duration: 1.2,
        stagger: 0.08,
        delay: 1.2,
        scrollTrigger: { trigger: outline, start: 'top 80%', once: true },
      });
      gsap.from(root.current!.querySelectorAll('[data-map-item]'), {
        y: 24,
        opacity: 0,
        duration: 0.9,
        stagger: 0.06,
        ease: 'power3.out',
        scrollTrigger: { trigger: root.current, start: 'top 70%', once: true },
      });
    },
    { scope: root, dependencies: [reduced], revertOnUpdate: true },
  );

  const P = VN_POINTS;
  return (
    <section ref={root} id="jn-map" className="relative mx-auto max-w-[1280px] px-5 py-24 md:px-10 md:py-32" aria-labelledby="jn-map-title">
      <div className="grid grid-cols-1 gap-12 md:grid-cols-12 md:gap-6">
        <div className="md:col-span-5">
          <p className="jn-meta text-nau-go">08 — {m.eyebrow}</p>
          <h2 id="jn-map-title" className="jn-h2 mt-4 max-w-[14ch]">
            {m.title}
          </h2>
          <p className="mt-4 max-w-[36ch] text-nau-go">{m.lead}</p>

          <div className="mt-10 space-y-8" role="list" aria-label={m.listLabel}>
            {REGIONS.map((r) => (
              <div key={r.key} role="listitem">
                <p className="jn-meta mb-2 text-dat-nung">{m[r.key]}</p>
                <ul className="m-0 list-none border-t border-muc/15 p-0">
                  {r.places.map((key) => {
                    const on = active === key;
                    const place = m.places[key];
                    return (
                      <li key={key} data-map-item className="border-b border-muc/15">
                        <button
                          type="button"
                          aria-expanded={on}
                          onMouseEnter={() => setActive(key)}
                          onFocus={() => setActive(key)}
                          onClick={() => setActive(on ? null : key)}
                          className="group flex min-h-12 w-full items-center justify-between gap-4 py-2 text-left"
                        >
                          <span className="flex flex-col">
                            <span className={`font-serif text-xl font-light transition-transform duration-500 ${on ? 'translate-x-2 text-hong-sen' : 'text-muc group-hover:translate-x-1'}`}>
                              {place.name}
                            </span>
                            <span
                              className={`grid text-sm text-nau-go transition-all duration-500 ${on ? 'grid-rows-[1fr] pt-1 opacity-100' : 'grid-rows-[0fr] opacity-0'}`}
                            >
                              <span className="overflow-hidden">{place.note}</span>
                            </span>
                          </span>
                          <MorphIcon icon={on ? Minus : Plus} size={18} strokeWidth={1.6} className="shrink-0 text-nau-go" />
                        </button>
                      </li>
                    );
                  })}
                </ul>
              </div>
            ))}
          </div>
        </div>

        <div className="relative md:col-span-6 md:col-start-7">
          <svg viewBox={VN_MAP_VIEWBOX} className="mx-auto h-auto w-full max-w-[560px]" role="img" aria-label={m.title}>
            <defs>
              <radialGradient id="jn-map-glow">
                <stop offset="0" stopColor="#E8C96A" stopOpacity="0.9" />
                <stop offset="1" stopColor="#E8C96A" stopOpacity="0" />
              </radialGradient>
            </defs>
            {/* nền giấy hơi đậm trong lòng đất liền */}
            <path d={VN_OUTLINE} fill="#FFF7E3" data-map-fade="" />
            {/* núi phía Bắc */}
            <g data-map-fade="" stroke="#748B78" strokeWidth={1.3} fill="none" strokeLinejoin="round">
              {[
                [70, 150], [110, 128], [150, 160], [120, 196], [190, 150], [85, 205],
              ].map(([x, y], i) => (
                <path key={i} d={`M${x - 14} ${y + 8} L${x - 4} ${y - 6} L${x + 2} ${y + 2} L${x + 8} ${y - 8} L${x + 18} ${y + 8}`} />
              ))}
            </g>
            {/* sóng miền Trung (ngoài khơi) */}
            <g data-map-fade="" stroke="#8FAEAA" strokeWidth={1.3} fill="none" strokeLinecap="round">
              {[
                [300, 470], [322, 520], [330, 580], [300, 420],
              ].map(([x, y], i) => (
                <path key={i} d={`M${x} ${y} q8 -7 16 0 t16 0 t16 0`} />
              ))}
            </g>
            {/* sông miền Nam */}
            <g data-map-fade="" stroke="#8FAEAA" strokeWidth={1.2} fill="none" strokeLinecap="round">
              <path d="M150 650 Q170 680 205 700 T250 720" />
              <path d="M140 668 Q160 700 190 718 T236 738" />
              <path d="M130 690 Q150 716 176 734" />
            </g>
            {/* đường viền nét mực */}
            <path d={VN_OUTLINE} fill="none" stroke="#2C2923" strokeWidth={1.4} strokeLinejoin="round" data-outline="" />

            {/* Hoàng Sa, Trường Sa */}
            {(['hoangsa', 'truongsa'] as const).map((k) => {
              const [x, y] = P[k];
              return (
                <g key={k} data-map-fade="" fill="#715B42">
                  {[[0, 0], [9, 5], [-7, 8], [4, -8], [14, -3], [-4, 16]].map(([dx, dy], i) => (
                    <circle key={i} cx={x + dx} cy={y + dy} r={1.8} />
                  ))}
                  <text x={x + 18} y={y + 34} textAnchor="end" fontSize={12} fill="#715B42" style={{ letterSpacing: '0.06em' }}>
                    {m[k]}
                  </text>
                </g>
              );
            })}

            {/* điểm đến */}
            {REGIONS.flatMap((r) => r.places).map((key, i) => {
              const [x, y] = P[key];
              const on = active === key;
              const side = LABEL_SIDE[key] ?? 'right';
              return (
                <g
                  key={key}
                  data-map-fade=""
                  className="cursor-pointer"
                  onMouseEnter={() => setActive(key)}
                  onClick={() => setActive(on ? null : key)}
                >
                  <circle cx={x} cy={y} r={on ? 34 : 0} fill="url(#jn-map-glow)" style={{ transition: 'r 600ms cubic-bezier(0.22,1,0.36,1)' }} />
                  <circle cx={x} cy={y} r={4} fill="#B86F50" className="jn-dot-pulse" style={{ animationDelay: `${i * 0.25}s` }} />
                  <circle cx={x} cy={y} r={on ? 6 : 4} fill={on ? '#B83A72' : '#B86F50'} stroke="#FFF7E3" strokeWidth={1.5} style={{ transition: 'r 400ms, fill 400ms' }} />
                  <circle cx={x} cy={y} r={16} fill="transparent" />
                  <text
                    x={side === 'left' ? x - 12 : x + 12}
                    y={y + 4}
                    textAnchor={side === 'left' ? 'end' : 'start'}
                    fontSize={on ? 15 : 12.5}
                    fill={on ? '#B83A72' : '#2C2923'}
                    style={{ transition: 'font-size 400ms, fill 400ms', fontWeight: on ? 700 : 500 }}
                  >
                    {m.places[key].name}
                  </text>
                </g>
              );
            })}
          </svg>
        </div>
      </div>
    </section>
  );
}

export default VietnamInkMap;
