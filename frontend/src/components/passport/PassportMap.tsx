'use client';

import { useEffect, useRef, useState } from 'react';
import mapData from '../../data/vnMap34.json';
import type { Language, Translations } from '../../lib/i18n';
import type { ProvinceSummary } from '../../lib/destinationsApi';

interface Province { id: string; name: string; nameEn: string; d: string; centroid: [number, number] }
interface MapData {
  provinces: Province[];
  islands: { hoangSa: { points: [number, number][]; label: [number, number] }; truongSa: { points: [number, number][]; label: [number, number] } };
}

const data = mapData as unknown as MapData;
// Khung cắt sát Việt Nam + Hoàng Sa, Trường Sa (toạ độ vnMap34) ⇒ bản đồ to hết bề ngang, cao tràn xuống, cuộn trang để xem.
const VB = { x: 20, y: 18, w: 890, h: 985 };
const INK = '#2C2923';
const LABEL_PX = 13; // cỡ chữ tên tỉnh trên màn hình, không phụ thuộc độ rộng bản đồ
/** Nhãn trên bản đồ: bỏ tiền tố "TP." / hậu tố "City" cho gọn. */
const short = (s: string) => s.replace(/^TP\.\s*/, '').replace(/\s+City$/, '');

interface Props {
  provinces: ProvinceSummary[];
  language: Language;
  t: Translations['journey']['map'];
  onOpen: (code: string) => void;
}

/**
 * Bản đồ check-in của Hộ chiếu số: 34 tỉnh có tên, tỉnh có điểm check-in tô vàng (đã ghé ⇒ đậm hơn),
 * bấm tỉnh vàng ⇒ danh sách điểm trong tỉnh. Không vẽ ghim từng điểm.
 */
export function PassportMap({ provinces, language, t, onOpen }: Props) {
  const ref = useRef<HTMLDivElement>(null);
  const [width, setWidth] = useState(900);
  const [hover, setHover] = useState<string | null>(null);

  useEffect(() => {
    const el = ref.current;
    if (!el) return;
    const ro = new ResizeObserver(([e]) => setWidth(e.contentRect.width || 900));
    ro.observe(el);
    return () => ro.disconnect();
  }, []);

  const byCode = new Map(provinces.map((p) => [p.provinceCode, p]));
  const unit = VB.w / Math.max(width, 1); // đơn vị viewBox / 1 px
  const fs = LABEL_PX * unit;
  // Điện thoại: bản đồ hẹp ⇒ chỉ ghi tên tỉnh có điểm check-in (34 tên sẽ đè nhau); chụm 2 ngón để phóng to.
  const allNames = width >= 640;

  return (
    <div ref={ref} className="w-full" data-testid="passport-map">
      <svg viewBox={`${VB.x} ${VB.y} ${VB.w} ${VB.h}`} className="h-auto w-full select-none" role="group" aria-label={t.mapLabel}>
        {data.provinces.map((p) => {
          const s = byCode.get(p.id);
          const active = !!s && s.pins.length > 0;
          const visited = !!s?.pins.some((x) => x.visited);
          const name = language === 'vi' ? p.name : p.nameEn;
          const fill = !active ? '#FFF7E3' : hover === p.id ? '#E9C46A' : visited ? '#DDB45A' : '#F1D58A';
          return (
            <path
              key={p.id}
              d={p.d}
              data-province={p.id}
              data-active={active ? 'true' : 'false'}
              fill={fill}
              stroke={INK}
              strokeOpacity={0.7}
              strokeWidth={0.8}
              vectorEffect="non-scaling-stroke"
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
        <g fill="#715B42" pointerEvents="none">
          {(['hoangSa', 'truongSa'] as const).map((k) => {
            const isl = data.islands[k];
            const [line1, line2] = (k === 'hoangSa' ? t.hoangsa : t.truongsa).split(' (');
            return (
              <g key={k}>
                {isl.points.map(([x, y], i) => <circle key={i} cx={x} cy={y} r={2 * unit} />)}
                <text x={isl.label[0]} y={isl.label[1]} textAnchor="middle" fontSize={fs * 0.9}
                  style={{ paintOrder: 'stroke', stroke: '#F5F3EF', strokeWidth: 3 * unit }}>
                  <tspan x={isl.label[0]}>{line1}</tspan>
                  {line2 && <tspan x={isl.label[0]} dy={fs * 1.1}>({line2}</tspan>}
                </text>
              </g>
            );
          })}
        </g>

        {/* Tên 34 tỉnh: tỉnh có điểm check-in chữ đậm, còn lại chữ nhạt */}
        <g pointerEvents="none">
          {data.provinces.map((p) => {
            const active = (byCode.get(p.id)?.pins.length ?? 0) > 0;
            if (!active && !allNames) return null;
            return (
              <text key={p.id} x={p.centroid[0]} y={p.centroid[1]} textAnchor="middle" dominantBaseline="middle"
                fontSize={active ? fs : fs * 0.85} fontWeight={active ? 600 : 400} fill={active ? INK : '#8A7A66'}
                style={{ paintOrder: 'stroke', stroke: '#FFF7E3', strokeWidth: 3 * unit }}>
                {short(language === 'vi' ? p.name : p.nameEn)}
              </text>
            );
          })}
        </g>
      </svg>
    </div>
  );
}
