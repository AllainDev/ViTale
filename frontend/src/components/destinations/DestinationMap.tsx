'use client';

import { useEffect, useMemo, useRef, useState } from 'react';
import { geoMercator } from 'd3-geo';
import mapData from '../../data/vnMap34.json';
import { format, type Language, type Translations } from '../../lib/i18n';
import { destinationsApi, type ProvinceSummary } from '../../lib/destinationsApi';
import { usePrefersReducedMotion } from '../journey/ui';
import { layoutLabels, type Box } from './placeLabelLayout';
import { useViewBoxZoom } from './useViewBoxZoom';

import { useTheme } from '../../context/ThemeContext';

interface Province { id: string; name: string; nameEn: string; d: string; centroid: [number, number]; bbox: [number, number, number, number] }
interface MapData {
  viewBox: string;
  projection: { scale: number; translate: [number, number] };
  provinces: Province[];
  islands: { hoangSa: { points: [number, number][]; label: [number, number] }; truongSa: { points: [number, number][]; label: [number, number] } };
  seaLabel: [number, number];
}

const data = mapData as unknown as MapData;
const projection = geoMercator().scale(data.projection.scale).translate(data.projection.translate);
const FULL: Box = { x: 0, y: 0, w: 1000, h: 1100 };
const DRAW_MS = 1200; // mỗi tỉnh; so le 25 ms Bắc → Nam (34 × 25 ≈ 0,85 s) ⇒ xong ≈ 2,05 s
const LATE_MS = 1900; // đảo + nhãn
const PINS_MS = 2300; // ghim nảy lên ⇒ tổng < 3 s
/** Màu bản đồ: giấy dó (sáng) / đêm chàm (tối). */
const MAP_DAY = { ink: '#2C2923', border: '#2C2923', land: '#FFF7E3', active: '#F7EBCB', hover: '#F3D9A4', lift: '#B83A72', island: '#715B42', halo: '#FFF7E3', sea: '#5E8C86', pin: '#B86F50' };
const MAP_NIGHT = { ink: '#EFE9E1', border: '#8C87A8', land: '#26253A', active: '#3A3654', hover: '#544C72', lift: '#F08CB7', island: '#D2C2A6', halo: '#16161F', sea: '#8FB8B2', pin: '#E39C7D' };
const SEA_LABEL: [number, number] = [880, 540]; // giữa Hoàng Sa và Trường Sa, xa bờ (toạ độ vnMap34.seaLabel nằm sát bờ Quy Nhơn)

interface Pin { id: string; name: string; province: string; x: number; y: number }

/**
 * V3-12: bản đồ 34 tỉnh tràn viền. Vẽ nét khi cuộn tới (1 lần), hover tỉnh có điểm đến ⇒ nổi + tooltip.
 * Chỉ để ngắm — không bấm, không popup (chi tiết điểm + check-in nằm ở bản đồ Hộ chiếu số).
 */
export default function DestinationMap({ t, language }: { t: Translations['journey']['map']; language: Language }) {
  const C = useTheme().theme === 'dark' ? MAP_NIGHT : MAP_DAY;
  const reduced = usePrefersReducedMotion();
  const wrap = useRef<HTMLDivElement>(null);
  const { svgRef, box } = useViewBoxZoom(FULL, reduced ? 0 : 450);

  const [visible, setVisible] = useState(false);
  const [drawDone, setDrawDone] = useState(false);
  const [size, setSize] = useState({ w: 1000, h: 1100 });
  const [summaries, setSummaries] = useState<Map<string, ProvinceSummary>>(new Map());
  const [loadError, setLoadError] = useState(false);
  const [hover, setHover] = useState<{ id: string; x: number; y: number } | null>(null);

  // Vào viewport ⇒ vẽ + tải danh sách tỉnh (1 lần).
  useEffect(() => {
    const el = wrap.current;
    if (!el) return;
    const io = new IntersectionObserver(([e]) => {
      if (!e.isIntersecting) return;
      setVisible(true);
      io.disconnect();
    }, { rootMargin: '0px 0px -20% 0px' });
    io.observe(el);
    return () => io.disconnect();
  }, []);

  useEffect(() => {
    if (!visible) return;
    let alive = true;
    destinationsApi.provinces(language)
      .then((list) => { if (alive) setSummaries(new Map(list.map((p) => [p.provinceCode, p]))); })
      .catch(() => { if (alive) setLoadError(true); });
    const done = setTimeout(() => setDrawDone(true), reduced ? 0 : PINS_MS + 400);
    return () => { alive = false; clearTimeout(done); };
  }, [visible, language, reduced]);

  useEffect(() => {
    const el = wrap.current;
    if (!el) return;
    const ro = new ResizeObserver(([e]) => setSize({ w: e.contentRect.width, h: e.contentRect.height }));
    ro.observe(el);
    return () => ro.disconnect();
  }, []);

  // Đơn vị viewBox / 1 px màn hình (preserveAspectRatio meet).
  const unit = Math.max(box.w / Math.max(size.w, 1), box.h / Math.max(size.h, 1));


  const pins: Pin[] = useMemo(() => {
    const out: Pin[] = [];
    for (const s of summaries.values()) {
      for (const p of s.pins ?? []) {
        const xy = projection([p.longitude, p.latitude]);
        if (xy) out.push({ id: p.id, name: p.name, province: s.provinceCode, x: xy[0], y: xy[1] });
      }
    }
    return out;
  }, [summaries]);

  const labels = useMemo(() => {
    if (!drawDone && !reduced) return [];
    const inside = pins.filter((p) => p.x >= box.x && p.x <= box.x + box.w && p.y >= box.y && p.y <= box.y + box.h);
    // Vùng cấm: nhãn Hoàng Sa / Trường Sa (2 dòng) + Biển Đông.
    const fs = 11 * unit;
    const isl = (k: 'hoangSa' | 'truongSa', text: string): Box => {
      const w = Math.max(...text.split(' (').map((s) => s.length + 2)) * fs * 0.6;
      const [x, y] = data.islands[k].label;
      return { x: x - w / 2, y: y - fs, w, h: fs * 2.6 };
    };
    const seaW = t.sea.length * 16 * unit * 0.6;
    const obstacles = [isl('hoangSa', t.hoangsa), isl('truongSa', t.truongsa),
      { x: SEA_LABEL[0] - seaW / 2, y: SEA_LABEL[1] - 16 * unit, w: seaW, h: 20 * unit }];
    return layoutLabels(inside.map((p) => ({ id: p.id, x: p.x, y: p.y, text: p.name })), 13 * unit, box, 10 * unit, obstacles);
  }, [pins, box, unit, drawDone, reduced, t]);

  const nameOf = (p: Province) => (language === 'vi' ? p.name : p.nameEn);
  const shown = visible || reduced;
  const animate = !reduced;
  const hovered = hover ? data.provinces.find((p) => p.id === hover.id) : null;
  const pinById = new Map(pins.map((p) => [p.id, p]));

  const onEnter = (p: Province, e: React.PointerEvent | React.FocusEvent) => {
    const rect = wrap.current!.getBoundingClientRect();
    const pt = 'clientX' in e ? { x: e.clientX - rect.left, y: e.clientY - rect.top } : {
      x: ((p.centroid[0] - box.x) / unit), y: ((p.centroid[1] - box.y) / unit),
    };
    setHover({ id: p.id, ...pt });
  };
  const onLeave = () => {
    setHover(null);
  };

  const fade = (delay: number): React.CSSProperties => (animate
    ? { opacity: shown ? 1 : 0, transition: `opacity 600ms ease ${delay}ms` }
    : {});

  return (
    <div ref={wrap} className="relative h-[125svw] w-full md:h-[min(100svh,1100px)]" data-testid="destination-map">
      <svg
        ref={svgRef}
        viewBox={`${FULL.x} ${FULL.y} ${FULL.w} ${FULL.h}`}
        preserveAspectRatio="xMidYMid meet"
        className="h-full w-full touch-pan-y select-none"
        role="group"
        aria-label={t.mapLabel}
      >
        {/* biển — bấm ⇒ đóng popup, về toàn quốc */}

        <g>
          {data.provinces.map((p, i) => {
            const s = summaries.get(p.id);
            const active = !!s && s.destinationCount > 0;
            const drawStyle: React.CSSProperties = animate && !drawDone
              ? { strokeDasharray: 1, strokeDashoffset: shown ? 0 : 1, transition: `stroke-dashoffset ${DRAW_MS}ms ease ${i * 25}ms, fill-opacity 900ms ease ${600 + i * 25}ms, opacity 300ms` }
              : { transition: 'opacity 300ms, fill 200ms' };
            return (
              <path
                key={p.id}
                d={p.d}
                pathLength={1}
                data-province={p.id}
                data-active={active ? 'true' : 'false'}
                fill={active ? (hover?.id === p.id ? C.hover : C.active) : C.land}
                fillOpacity={shown ? 1 : 0}
                stroke={C.border}
                strokeOpacity={0.8}
                strokeWidth={drawDone || !animate ? 0.9 : 0.9 * unit}
                strokeLinejoin="round"
                vectorEffect={drawDone || !animate ? 'non-scaling-stroke' : undefined}
                style={{ ...drawStyle, cursor: 'default', outline: 'none' }}
                tabIndex={active ? 0 : undefined}
                aria-label={active ? `${nameOf(p)} · ${format(t.count, { count: s!.destinationCount })}` : undefined}
                onPointerEnter={active ? (e) => onEnter(p, e) : undefined}
                onPointerMove={active ? (e) => {
                  const rect = wrap.current!.getBoundingClientRect();
                  setHover({ id: p.id, x: e.clientX - rect.left, y: e.clientY - rect.top });
                } : undefined}
                onPointerLeave={active ? onLeave : undefined}
                onFocus={active ? (e) => onEnter(p, e) : undefined}
                onBlur={active ? onLeave : undefined}
              />
            );
          })}
        </g>

        {/* tỉnh đang hover / chọn: vẽ lại phía trên, nổi 3 px + bóng mềm (chỉ trang trí) */}
        {[hovered].filter((p): p is Province => !!p).map((p) => (
          <path
            key={`lift-${p.id}`}
            d={p.d}
            fill={C.hover}
            stroke={C.lift}
            strokeWidth={1.4}
            vectorEffect="non-scaling-stroke"
            pointerEvents="none"
            style={{
              transform: `translateY(${-3 * unit}px)`,
              filter: `drop-shadow(0 ${4 * unit}px ${6 * unit}px rgba(43,39,35,0.22))`,
              transition: 'transform 200ms ease',
            }}
          />
        ))}

        {/* Hoàng Sa, Trường Sa, Biển Đông — luôn có */}
        <g style={fade(LATE_MS)} pointerEvents="none">
          {(['hoangSa', 'truongSa'] as const).map((k) => {
            const isl = data.islands[k];
            const [line1, line2] = (k === 'hoangSa' ? t.hoangsa : t.truongsa).split(' (');
            const fs = 11 * unit;
            return (
              <g key={k} fill={C.island}>
                {isl.points.map(([x, y], i) => <circle key={i} cx={x} cy={y} r={1.6 * unit} />)}
                <text x={isl.label[0]} y={isl.label[1]} textAnchor="middle" fontSize={fs}
                  style={{ paintOrder: 'stroke', stroke: C.halo, strokeWidth: 3 * unit, letterSpacing: '0.02em' }}>
                  <tspan x={isl.label[0]}>{line1}</tspan>
                  {line2 && <tspan x={isl.label[0]} dy={fs * 1.2}>({line2}</tspan>}
                </text>
              </g>
            );
          })}
          <text x={SEA_LABEL[0]} y={SEA_LABEL[1]} textAnchor="middle" fontSize={16 * unit} fontStyle="italic" fill={C.sea}>
            {t.sea}
          </text>
        </g>

        {/* ghim điểm đến */}
        <g>
          {pins.map((p, i) => {
            const popIn: React.CSSProperties = animate
              ? { transformBox: 'fill-box', transformOrigin: 'center', transform: shown ? 'scale(1)' : 'scale(0)', transition: `transform 420ms cubic-bezier(.34,1.56,.64,1) ${PINS_MS + Math.min(i, 30) * 15}ms, opacity 300ms` }
              : {};
            return (
              <g key={p.id} style={popIn}>
                <circle cx={p.x} cy={p.y} r={4.5 * unit} fill={C.pin} className={reduced ? undefined : 'jn-dot-pulse'} style={{ animationDelay: `${(i % 8) * 0.3}s` }} pointerEvents="none" />
                <circle cx={p.x} cy={p.y} r={4.5 * unit} fill={C.pin} stroke={C.halo} strokeWidth={1.5 * unit} pointerEvents="none" />
                <circle
                  cx={p.x} cy={p.y} r={22 * unit} fill="transparent"
                  data-pin={p.id}
                  aria-label={p.name}
                />
              </g>
            );
          })}
        </g>

        {/* nhãn điểm đến: không đè nhau (đè ⇒ ẩn, hover tỉnh mới thấy) */}
        <g pointerEvents="none">
          {labels.map((l) => (
            <text key={l.id} x={l.x} y={l.y} textAnchor={l.anchor} fontSize={13 * unit} fill={C.ink}
              style={{ paintOrder: 'stroke', stroke: C.halo, strokeWidth: 3 * unit, fontWeight: 500 }}>
              {pinById.get(l.id)?.name}
            </text>
          ))}
        </g>
      </svg>

      {hover && (() => {
        const p = data.provinces.find((x) => x.id === hover.id);
        const s = summaries.get(hover.id);
        if (!p || !s) return null;
        return (
          <div role="tooltip" className="pointer-events-none absolute z-10 -translate-x-1/2 -translate-y-[calc(100%+14px)] whitespace-nowrap rounded-full border border-muc/10 bg-white/95 px-3 py-1.5 text-sm text-muc shadow-[0_6px_18px_rgba(43,39,35,0.14)]"
            style={{ left: hover.x, top: hover.y }}>
            {nameOf(p)} · {format(t.count, { count: s.destinationCount })}
          </div>
        );
      })()}

      {loadError && <p className="absolute inset-x-0 bottom-4 text-center text-sm text-nau-go">{t.loadError}</p>}

    </div>
  );
}
