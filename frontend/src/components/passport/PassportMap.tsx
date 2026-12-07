'use client';

import { useEffect, useMemo, useRef, useState } from 'react';
import { TransformWrapper, TransformComponent } from 'react-zoom-pan-pinch';
import { Minus, Plus, Maximize2 } from 'lucide-react';
import mapData from '../../data/vnMap34.json';
import type { Language, Translations } from '../../lib/i18n';
import type { ProvinceSummary } from '../../lib/destinationsApi';

import { useTheme } from '../../context/ThemeContext';

interface Province { id: string; name: string; nameEn: string; d: string; centroid: [number, number]; bbox: [number, number, number, number] }
interface MapData {
  provinces: Province[];
  islands: { hoangSa: { points: [number, number][]; label: [number, number] }; truongSa: { points: [number, number][]; label: [number, number] } };
}

const data = mapData as unknown as MapData;
// Khung cắt sát Việt Nam + Hoàng Sa, Trường Sa (toạ độ vnMap34) ⇒ bản đồ to hết bề ngang, cao tràn xuống, cuộn trang để xem.
const VB = { x: 20, y: 18, w: 890, h: 985 };
/** Màu bản đồ: giấy dó (sáng) / đêm chàm (tỉnh có điểm check-in ánh vàng đèn lồng). */
const MAP_DAY = { ink: '#2C2923', inkMuted: '#8A7A66', border: '#2C2923', land: '#FFF7E3', active: '#F1D58A', visited: '#DDB45A', hover: '#E9C46A', island: '#715B42', halo: '#FFF7E3' };
const MAP_NIGHT = { ink: '#F5EBD8', inkMuted: '#9E98B0', border: '#8C87A8', land: '#26253A', active: '#4A4030', visited: '#7A6232', hover: '#957637', island: '#D2C2A6', halo: '#16161F' };
const LABEL_PX = 13; // cỡ chữ tên tỉnh trên màn hình, giữ nguyên khi phóng to
const MAX_SCALE = 6;
/** Nhãn trên bản đồ: bỏ tiền tố "TP." / hậu tố "City" cho gọn. */
const short = (s: string) => s.replace(/^TP\.\s*/, '').replace(/\s+City$/, '');

type Box = { x: number; y: number; w: number; h: number };
const overlap = (a: Box, b: Box) => a.x < b.x + b.w && b.x < a.x + a.w && a.y < b.y + b.h && b.y < a.y + a.h;

/**
 * Nhãn tỉnh không đè nhau: xếp theo ưu tiên (tỉnh có điểm check-in trước, tỉnh rộng trước), nhãn nào chạm nhãn
 * đã đặt thì bỏ — phóng to thì chữ nhỏ lại (theo đơn vị bản đồ) nên hiện thêm tên.
 */
export function visibleLabels(items: { id: string; x: number; y: number; text: string }[], fs: number): Set<string> {
  const placed: Box[] = [];
  const out = new Set<string>();
  for (const it of items) {
    const w = it.text.length * fs * 0.58;
    const box = { x: it.x - w / 2, y: it.y - fs * 0.6, w, h: fs * 1.2 };
    if (placed.some((b) => overlap(b, box))) continue;
    placed.push(box);
    out.add(it.id);
  }
  return out;
}

interface Props {
  provinces: ProvinceSummary[];
  language: Language;
  t: Translations['journey']['map'];
  onOpen: (code: string) => void;
}

/**
 * Bản đồ check-in của Hộ chiếu số: 34 tỉnh, tỉnh có điểm check-in tô vàng (đã ghé ⇒ đậm hơn),
 * bấm tỉnh vàng ⇒ danh sách điểm trong tỉnh. Chụm 2 ngón / nút +− phóng to TRONG khung bản đồ
 * (không phóng cả trang); 1 ngón vẫn cuộn trang khi chưa phóng to.
 */
export function PassportMap({ provinces, language, t, onOpen }: Props) {
  const C = useTheme().theme === 'dark' ? MAP_NIGHT : MAP_DAY;
  const ref = useRef<HTMLDivElement>(null);
  const [width, setWidth] = useState(900);
  const [scale, setScale] = useState(1);
  const [hover, setHover] = useState<string | null>(null);

  useEffect(() => {
    const el = ref.current;
    if (!el) return;
    const ro = new ResizeObserver(([e]) => setWidth(e.contentRect.width || 900));
    ro.observe(el);
    return () => ro.disconnect();
  }, []);

  const byCode = useMemo(() => new Map(provinces.map((p) => [p.provinceCode, p])), [provinces]);
  const unit = VB.w / Math.max(width, 1) / scale; // đơn vị viewBox / 1 px màn hình (sau khi phóng to)
  const fs = LABEL_PX * unit;
  const isActive = (id: string) => (byCode.get(id)?.pins.length ?? 0) > 0;

  // Làm tròn scale ⇒ không tính lại nhãn mỗi khung hình khi đang chụm ngón.
  const scaleStep = Math.round(scale * 4) / 4;
  const shown = useMemo(() => {
    const area = (p: Province) => (p.bbox[2] - p.bbox[0]) * (p.bbox[3] - p.bbox[1]);
    const items = [...data.provinces]
      .sort((a, b) => Number(isActive(b.id)) - Number(isActive(a.id)) || area(b) - area(a))
      .map((p) => ({ id: p.id, x: p.centroid[0], y: p.centroid[1], text: short(language === 'vi' ? p.name : p.nameEn) }));
    return visibleLabels(items, LABEL_PX * (VB.w / Math.max(width, 1)) / scaleStep);
    // eslint-disable-next-line react-hooks/exhaustive-deps -- isActive chỉ phụ thuộc byCode
  }, [byCode, language, width, scaleStep]);

  const btn = 'grid h-11 w-11 place-items-center rounded-full border border-muc/15 bg-white/90 text-muc shadow-sm backdrop-blur ' +
    'hover:bg-white disabled:opacity-40 focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen';

  return (
    <div ref={ref} className="relative w-full" data-testid="passport-map">
      <TransformWrapper
        minScale={1}
        maxScale={MAX_SCALE}
        // Lăn chuột vẫn cuộn trang (máy tính dùng nút +−); chạm 2 lần dễ bấm nhầm tỉnh ⇒ tắt.
        wheel={{ disabled: true }}
        doubleClick={{ disabled: true }}
        // Chưa phóng to ⇒ 1 ngón cuộn trang như bình thường; phóng to rồi mới kéo bản đồ.
        panning={{ disabled: scale <= 1.01, velocityDisabled: true }}
        onTransform={(_, s) => setScale(s.scale)}
      >
        {({ zoomIn, zoomOut, resetTransform }) => (
          <>
            <TransformComponent
              wrapperStyle={{ width: '100%', touchAction: scale > 1.01 ? 'none' : 'pan-y' }}
              contentStyle={{ width: '100%' }}
            >
              <svg viewBox={`${VB.x} ${VB.y} ${VB.w} ${VB.h}`} className="h-auto w-full select-none" role="group" aria-label={t.mapLabel}>
                {data.provinces.map((p) => {
                  const s = byCode.get(p.id);
                  const active = !!s && s.pins.length > 0;
                  const visited = !!s?.pins.some((x) => x.visited);
                  const name = language === 'vi' ? p.name : p.nameEn;
                  const fill = !active ? C.land : hover === p.id ? C.hover : visited ? C.visited : C.active;
                  return (
                    <path
                      key={p.id}
                      d={p.d}
                      data-province={p.id}
                      data-active={active ? 'true' : 'false'}
                      fill={fill}
                      stroke={C.border}
                      strokeOpacity={0.7}
                      strokeWidth={0.8 * unit}
                      strokeLinejoin="round"
                      style={{ cursor: active ? 'pointer' : 'default', outline: 'none', transition: 'fill 150ms' }}
                      role={active ? 'button' : undefined}
                      tabIndex={active ? 0 : undefined}
                      aria-label={active ? `${name} · ${s!.pins.length}` : undefined}
                      onPointerEnter={active ? () => setHover(p.id) : undefined}
                      onPointerLeave={active ? () => setHover(null) : undefined}
                      onClick={active ? () => onOpen(p.id) : undefined}
                      onKeyDown={active ? (e) => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); onOpen(p.id); } } : undefined}
                    />
                  );
                })}

                {/* Hoàng Sa, Trường Sa (Việt Nam) */}
                <g fill={C.island} pointerEvents="none">
                  {(['hoangSa', 'truongSa'] as const).map((k) => {
                    const isl = data.islands[k];
                    const [line1, line2] = (k === 'hoangSa' ? t.hoangsa : t.truongsa).split(' (');
                    // Điện thoại hẹp: kéo nhãn vào trong khung (không bị cắt mép phải).
                    const half = Math.max(line1.length, (line2?.length ?? 0) + 1) * fs * 0.9 * 0.3;
                    const lx = Math.min(isl.label[0], VB.x + VB.w - half - 4 * unit);
                    return (
                      <g key={k}>
                        {isl.points.map(([x, y], i) => <circle key={i} cx={x} cy={y} r={2 * unit} />)}
                        <text x={lx} y={isl.label[1]} textAnchor="middle" fontSize={fs * 0.9}
                          style={{ paintOrder: 'stroke', stroke: C.halo, strokeWidth: 3 * unit }}>
                          <tspan x={lx}>{line1}</tspan>
                          {line2 && <tspan x={lx} dy={fs * 1.1}>({line2}</tspan>}
                        </text>
                      </g>
                    );
                  })}
                </g>

                {/* Tên tỉnh không đè nhau; tỉnh có điểm check-in chữ đậm */}
                <g pointerEvents="none">
                  {data.provinces.map((p) => {
                    if (!shown.has(p.id)) return null;
                    const active = isActive(p.id);
                    return (
                      <text key={p.id} x={p.centroid[0]} y={p.centroid[1]} textAnchor="middle" dominantBaseline="middle"
                        fontSize={active ? fs : fs * 0.85} fontWeight={active ? 600 : 400} fill={active ? C.ink : C.inkMuted}
                        style={{ paintOrder: 'stroke', stroke: C.halo, strokeWidth: 3 * unit }}>
                        {short(language === 'vi' ? p.name : p.nameEn)}
                      </text>
                    );
                  })}
                </g>
              </svg>
            </TransformComponent>

            <div className="absolute right-2 top-2 flex flex-col gap-2">
              <button type="button" className={btn} onClick={() => zoomIn(0.6)} disabled={scale >= MAX_SCALE - 0.01} aria-label={t.zoomIn}>
                <Plus className="h-5 w-5" aria-hidden="true" />
              </button>
              <button type="button" className={btn} onClick={() => zoomOut(0.6)} disabled={scale <= 1.01} aria-label={t.zoomOut}>
                <Minus className="h-5 w-5" aria-hidden="true" />
              </button>
              {scale > 1.01 && (
                <button type="button" className={btn} onClick={() => resetTransform()} aria-label={t.zoomReset}>
                  <Maximize2 className="h-4 w-4" aria-hidden="true" />
                </button>
              )}
            </div>
          </>
        )}
      </TransformWrapper>
    </div>
  );
}
