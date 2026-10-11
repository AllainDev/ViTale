'use client';

import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { geoMercator } from 'd3-geo';
import mapData from '../../data/vnMap34.json';
import { format, type Language, type Translations } from '../../lib/i18n';
import { destinationsApi, type MapSource, type ProvinceDetail, type ProvinceSummary } from '../../lib/destinationsApi';
import { useAuth } from '../../context/AuthContext';
import { usePrefersReducedMotion } from '../journey/ui';
import { DestinationPopup } from './DestinationPopup';
import { fitViewBox, layoutLabels, type Box } from './placeLabelLayout';
import { useViewBoxZoom } from './useViewBoxZoom';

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
const INK = '#2C2923';
const SEA_LABEL: [number, number] = [880, 540]; // giữa Hoàng Sa và Trường Sa, xa bờ (toạ độ vnMap34.seaLabel nằm sát bờ Quy Nhơn)

interface Pin { id: string; name: string; province: string; x: number; y: number; visited?: boolean }

/**
 * V3-12: bản đồ 34 tỉnh tràn viền. Vẽ nét khi cuộn tới (1 lần), hover tỉnh có điểm đến ⇒ nổi + tooltip,
 * bấm ⇒ zoom vào tỉnh + popup Ảnh / Vị trí & GPS / Câu chuyện. Tỉnh không có điểm đến không bấm được.
 */
interface MapProps {
  t: Translations['journey']['map'];
  language: Language;
  /** Mặc định: điểm công khai. Hộ chiếu số truyền checkpointSource() ⇒ mọi điểm check-in, tỉnh có điểm tô vàng, điểm đã ghé ghim xanh. */
  source?: MapSource;
}

export default function DestinationMap({ t, language, source }: MapProps) {
  const api = source ?? destinationsApi;
  const passport = !!source;
  const reduced = usePrefersReducedMotion();
  const { isAuthenticated } = useAuth();
  const wrap = useRef<HTMLDivElement>(null);
  const { svgRef, box, zoomTo } = useViewBoxZoom(FULL, reduced ? 0 : 450);

  const [visible, setVisible] = useState(false);
  const [drawDone, setDrawDone] = useState(false);
  const [size, setSize] = useState({ w: 1000, h: 1100 });
  const [summaries, setSummaries] = useState<Map<string, ProvinceSummary>>(new Map());
  const [loadError, setLoadError] = useState(false);
  const [hover, setHover] = useState<{ id: string; x: number; y: number } | null>(null);
  const [selected, setSelected] = useState<{ province: string; pin: string | null } | null>(null);
  const [detail, setDetail] = useState<ProvinceDetail | null>(null);
  const [detailState, setDetailState] = useState<'idle' | 'loading' | 'error'>('idle');
  const cache = useRef(new Map<string, Promise<ProvinceDetail | null>>());
  const hoverTimer = useRef<ReturnType<typeof setTimeout> | null>(null);
  const returnFocus = useRef<SVGElement | null>(null);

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
    api.provinces(language)
      .then((list) => { if (alive) setSummaries(new Map(list.map((p) => [p.provinceCode, p]))); })
      .catch(() => { if (alive) setLoadError(true); });
    const done = setTimeout(() => setDrawDone(true), reduced ? 0 : PINS_MS + 400);
    return () => { alive = false; clearTimeout(done); };
  }, [visible, language, reduced, api]);

  useEffect(() => {
    const el = wrap.current;
    if (!el) return;
    const ro = new ResizeObserver(([e]) => setSize({ w: e.contentRect.width, h: e.contentRect.height }));
    ro.observe(el);
    return () => ro.disconnect();
  }, []);

  // Đơn vị viewBox / 1 px màn hình (preserveAspectRatio meet).
  const unit = Math.max(box.w / Math.max(size.w, 1), box.h / Math.max(size.h, 1));
  const isDesktop = size.w >= 768;

  const loadDetail = useCallback((code: string) => {
    let p = cache.current.get(code);
    if (!p) {
      p = api.province(code, language);
      p.catch(() => cache.current.delete(code));
      cache.current.set(code, p);
    }
    return p;
  }, [language, api]);
  useEffect(() => { cache.current.clear(); }, [api]);

  const open = (code: string, pin: string | null, from: SVGElement | null) => {
    const prov = data.provinces.find((p) => p.id === code);
    if (!prov) return;
    returnFocus.current = from;
    setSelected({ province: code, pin });
    setHover(null);
    setDetail(null);
    setDetailState('loading');
    zoomTo(fitViewBox(prov.bbox, size.w / Math.max(size.h, 1), 0.15, isDesktop ? 0.42 : 0, isDesktop ? 0 : 0.55));
    loadDetail(code)
      .then((d) => { setDetail(d); setDetailState(d ? 'idle' : 'error'); })
      .catch(() => setDetailState('error'));
  };

  const close = useCallback(() => {
    setSelected(null);
    zoomTo(FULL);
    const el = returnFocus.current;
    if (el) setTimeout(() => el.focus(), 0);
  }, [zoomTo]);

  // Esc khi focus không nằm trong popup (vd vừa bấm bằng chuột).
  useEffect(() => {
    if (!selected) return;
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') close(); };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [selected, close]);

  const pins: Pin[] = useMemo(() => {
    const out: Pin[] = [];
    for (const s of summaries.values()) {
      for (const p of s.pins ?? []) {
        const xy = projection([p.longitude, p.latitude]);
        if (xy) out.push({ id: p.id, name: p.name, province: s.provinceCode, x: xy[0], y: xy[1], visited: p.visited });
      }
    }
    return out;
  }, [summaries]);

  const labels = useMemo(() => {
    if (!drawDone && !reduced) return [];
    const inside = pins.filter((p) => p.x >= box.x && p.x <= box.x + box.w && p.y >= box.y && p.y <= box.y + box.h
      && (!selected || p.province === selected.province));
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
  }, [pins, box, unit, drawDone, reduced, selected, t]);

  const nameOf = (p: Province) => (language === 'vi' ? p.name : p.nameEn);
  const shown = visible || reduced;
  const animate = !reduced;
  const hovered = hover ? data.provinces.find((p) => p.id === hover.id) : null;
  const selectedProv = selected ? data.provinces.find((p) => p.id === selected.province) : null;
  const pinById = new Map(pins.map((p) => [p.id, p]));

  const onEnter = (p: Province, e: React.PointerEvent | React.FocusEvent) => {
    if (selected) return;
    const rect = wrap.current!.getBoundingClientRect();
    const pt = 'clientX' in e ? { x: e.clientX - rect.left, y: e.clientY - rect.top } : {
      x: ((p.centroid[0] - box.x) / unit), y: ((p.centroid[1] - box.y) / unit),
    };
    setHover({ id: p.id, ...pt });
    if (hoverTimer.current) clearTimeout(hoverTimer.current);
    hoverTimer.current = setTimeout(() => { void loadDetail(p.id).catch(() => undefined); }, 150);
  };
  const onLeave = () => {
    setHover(null);
    if (hoverTimer.current) clearTimeout(hoverTimer.current);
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
        <rect x={-5000} y={-5000} width={11000} height={11100} fill="transparent" onClick={() => selected && close()} />

        <g>
          {data.provinces.map((p, i) => {
            const s = summaries.get(p.id);
            const active = !!s && s.destinationCount > 0;
            const dim = selected && selected.province !== p.id;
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
                fill={active ? (hover?.id === p.id ? '#F3D9A4' : passport ? '#F1D58A' : '#F7EBCB') : '#FFF7E3'}
                fillOpacity={shown ? 1 : 0}
                stroke={INK}
                strokeOpacity={0.8}
                strokeWidth={drawDone || !animate ? 0.9 : 0.9 * unit}
                strokeLinejoin="round"
                vectorEffect={drawDone || !animate ? 'non-scaling-stroke' : undefined}
                opacity={dim ? 0.35 : 1}
                style={{ ...drawStyle, cursor: active ? 'pointer' : 'default', outline: 'none' }}
                role={active ? 'button' : undefined}
                tabIndex={active ? 0 : undefined}
                aria-label={active ? `${nameOf(p)} · ${format(t.count, { count: s!.destinationCount })}` : undefined}
                onPointerEnter={active ? (e) => onEnter(p, e) : undefined}
                onPointerMove={active && !selected ? (e) => {
                  const rect = wrap.current!.getBoundingClientRect();
                  setHover({ id: p.id, x: e.clientX - rect.left, y: e.clientY - rect.top });
                } : undefined}
                onPointerLeave={active ? onLeave : undefined}
                onFocus={active ? (e) => onEnter(p, e) : undefined}
                onBlur={active ? onLeave : undefined}
                onClick={active ? (e) => open(p.id, null, e.currentTarget) : undefined}
                onKeyDown={active ? (e) => {
                  if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); open(p.id, null, e.currentTarget); }
                } : undefined}
              />
            );
          })}
        </g>

        {/* tỉnh đang hover / chọn: vẽ lại phía trên, nổi 3 px + bóng mềm (chỉ trang trí) */}
        {[hovered, selectedProv].filter((p, i, a): p is Province => !!p && a.indexOf(p) === i).map((p) => (
          <path
            key={`lift-${p.id}`}
            d={p.d}
            fill="#F3D9A4"
            stroke="#B83A72"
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
              <g key={k} fill="#715B42">
                {isl.points.map(([x, y], i) => <circle key={i} cx={x} cy={y} r={1.6 * unit} />)}
                <text x={isl.label[0]} y={isl.label[1]} textAnchor="middle" fontSize={fs}
                  style={{ paintOrder: 'stroke', stroke: '#F5F3EF', strokeWidth: 3 * unit, letterSpacing: '0.02em' }}>
                  <tspan x={isl.label[0]}>{line1}</tspan>
                  {line2 && <tspan x={isl.label[0]} dy={fs * 1.2}>({line2}</tspan>}
                </text>
              </g>
            );
          })}
          <text x={SEA_LABEL[0]} y={SEA_LABEL[1]} textAnchor="middle" fontSize={16 * unit} fontStyle="italic" fill="#5E8C86">
            {t.sea}
          </text>
        </g>

        {/* ghim điểm đến */}
        <g>
          {pins.map((p, i) => {
            const dim = selected && selected.province !== p.province;
            const popIn: React.CSSProperties = animate
              ? { transformBox: 'fill-box', transformOrigin: 'center', transform: shown ? 'scale(1)' : 'scale(0)', transition: `transform 420ms cubic-bezier(.34,1.56,.64,1) ${PINS_MS + Math.min(i, 30) * 15}ms, opacity 300ms` }
              : {};
            return (
              <g key={p.id} opacity={dim ? 0.25 : 1} style={popIn}>
                <circle cx={p.x} cy={p.y} r={4.5 * unit} fill="#B86F50" className={reduced ? undefined : 'jn-dot-pulse'} style={{ animationDelay: `${(i % 8) * 0.3}s` }} pointerEvents="none" />
                <circle cx={p.x} cy={p.y} r={4.5 * unit} fill={selected?.pin === p.id ? '#B83A72' : p.visited ? '#4C7A4F' : '#B86F50'} stroke="#FFF7E3" strokeWidth={1.5 * unit} pointerEvents="none" />
                <circle
                  cx={p.x} cy={p.y} r={22 * unit} fill="transparent"
                  data-pin={p.id}
                  role="button"
                  tabIndex={-1}
                  aria-label={p.name}
                  style={{ cursor: 'pointer' }}
                  onClick={(e) => { e.stopPropagation(); open(p.province, p.id, e.currentTarget); }}
                />
              </g>
            );
          })}
        </g>

        {/* nhãn điểm đến: không đè nhau (đè ⇒ ẩn, hover tỉnh mới thấy) */}
        <g pointerEvents="none">
          {labels.map((l) => (
            <text key={l.id} x={l.x} y={l.y} textAnchor={l.anchor} fontSize={13 * unit} fill={INK}
              style={{ paintOrder: 'stroke', stroke: '#FFF7E3', strokeWidth: 3 * unit, fontWeight: 500 }}>
              {pinById.get(l.id)?.name}
            </text>
          ))}
        </g>
      </svg>

      {hover && !selected && (() => {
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

      {selected && selectedProv && (
        <DestinationPopup
          key={`${selected.province}-${selected.pin ?? ''}`}
          provinceName={nameOf(selectedProv)}
          detail={detail}
          initialId={selected.pin}
          loading={detailState === 'loading'}
          error={detailState === 'error'}
          language={language}
          isAuthenticated={isAuthenticated}
          reducedMotion={reduced}
          t={t}
          initialTab={passport ? 'location' : undefined}
          onClose={close}
        />
      )}
    </div>
  );
}
