'use client';

import { useRef, useState } from 'react';
import { Minus, Plus } from 'lucide';
import type { Translations } from '../../lib/i18n';
import { gsap, useGSAP } from './motion';
import { MorphIcon, usePrefersReducedMotion } from './ui';
import { VN_MAP_VIEWBOX, VN_OUTLINE, VN_POINTS, VN_ISLANDS, VN_SEA_LABEL, VN_DECO } from './vnMapData';
import { placeLabels } from './placeLabels';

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
          <p className="jn-meta text-nau-go">09 — {m.eyebrow}</p>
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
          <svg viewBox={VN_MAP_VIEWBOX} className="mx-auto h-auto w-full max-w-[620px]" role="img" aria-label={m.title}>
            <defs>
              <radialGradient id="jn-map-glow">
                <stop offset="0" stopColor="#E8C96A" stopOpacity="0.9" />
                <stop offset="1" stopColor="#E8C96A" stopOpacity="0" />
              </radialGradient>
            </defs>
            {/* nền giấy hơi đậm trong lòng đất liền */}
            <path d={VN_OUTLINE} fill="#FFF7E3" data-map-fade="" />
            {/* núi phía Bắc — VN_DECO.mountains */}
            <g data-map-fade="" stroke="#748B78" strokeWidth={1.3} fill="none" strokeLinejoin="round">
              {VN_DECO.mountains.map(([x, y], i) => (
                <path key={i} d={`M${x - 14} ${y + 8} L${x - 4} ${y - 6} L${x + 2} ${y + 2} L${x + 8} ${y - 8} L${x + 18} ${y + 8}`} />
              ))}
            </g>
            {/* sóng miền Trung — VN_DECO.waves */}
            <g data-map-fade="" stroke="#8FAEAA" strokeWidth={1.3} fill="none" strokeLinecap="round">
              {VN_DECO.waves.map(([x, y], i) => (
                <path key={i} d={`M${x} ${y} q8 -7 16 0 t16 0 t16 0`} />
              ))}
            </g>
            {/* sông miền Nam — VN_DECO.rivers */}
            <g data-map-fade="" stroke="#8FAEAA" strokeWidth={1.2} fill="none" strokeLinecap="round">
              {VN_DECO.rivers.map((line, i) => (
                <path key={i} d={`M${line[0][0]} ${line[0][1]} L${line[1][0]} ${line[1][1]} L${line[2][0]} ${line[2][1]} L${line[3][0]} ${line[3][1]}`} />
              ))}
            </g>
            {/* đường viền nét mực */}
            <path d={VN_OUTLINE} fill="none" stroke="#2C2923" strokeWidth={1.4} strokeLinejoin="round" data-outline="" />

            {/* Hoàng Sa, Trường Sa — VN_ISLANDS */}
            {(['hoangsa', 'truongsa'] as const).map((k) => {
              const island = VN_ISLANDS[k];
              return (
                <g key={k} data-map-fade="" fill="#715B42">
                  {island.points.map(([x, y], i) => (
                    <circle key={i} cx={x} cy={y} r={1.8} />
                  ))}
                  <text
                    x={island.label[0]}
                    y={island.label[1] + 6}
                    textAnchor="middle"
                    fontSize={12}
                    fill="#715B42"
                    style={{ letterSpacing: '0.06em', paintOrder: 'stroke', stroke: '#FFF7E3', strokeWidth: 3 }}
                  >
                    {m[k]}
                  </text>
                </g>
              );
            })}

            {/* Biển Đông / East Sea */}
            <text
              x={VN_SEA_LABEL[0]}
              y={VN_SEA_LABEL[1]}
              textAnchor="middle"
              fontSize={18}
              fontStyle="italic"
              fill="#8FAEAA"
              style={{ pointerEvents: 'none' }}
            >
              {m.sea}
            </text>

            {/* điểm đến — nhãn tự flip nếu sắp ra ngoài viewBox */}
            {placeLabels(VN_POINTS, active).filter(({ key }) => !!m.places[key]).map(({ key, x, y, anchor, fontSize: fs }, i) => (
              <g
                key={key}
                data-map-fade=""
                className="cursor-pointer"
                onMouseEnter={() => setActive(key)}
                onClick={() => setActive(active === key ? null : key)}
              >
                <circle cx={x} cy={y} r={active === key ? 34 : 0} fill="url(#jn-map-glow)" style={{ transition: 'r 600ms cubic-bezier(0.22,1,0.36,1)' }} />
                <circle cx={x} cy={y} r={4} fill="#B86F50" className="jn-dot-pulse" style={{ animationDelay: `${i * 0.25}s` }} />
                <circle cx={x} cy={y} r={active === key ? 6 : 4} fill={active === key ? '#B83A72' : '#B86F50'} stroke="#FFF7E3" strokeWidth={1.5} style={{ transition: 'r 400ms, fill 400ms' }} />
                <circle cx={x} cy={y} r={16} fill="transparent" />
                <text
                  x={anchor === 'end' ? x + 12 : x - 12}
                  y={y + 4}
                  textAnchor={anchor}
                  fontSize={fs}
                  fill={active === key ? '#B83A72' : '#2C2923'}
                  style={{ transition: 'font-size 400ms, fill 400ms', fontWeight: active === key ? 700 : 500 }}
                >
                  {m.places[key].name}
                </text>
              </g>
            ))}
          </svg>
        </div>
      </div>
    </section>
  );
}

export default VietnamInkMap;
