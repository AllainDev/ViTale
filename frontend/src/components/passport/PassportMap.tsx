'use client';

import { memo } from 'react';
import { geoMercator } from 'd3-geo';
import mapData from '../../data/vnMap34.json';

interface Province {
  id: string;
  name: string;
  nameEn: string;
  d: string;
  centroid: [number, number];
  bbox: [number, number, number, number];
}
interface Islands {
  hoangSa: { provinceId: string; points: [number, number][]; label: [number, number] };
  truongSa: { provinceId: string; points: [number, number][]; label: [number, number] };
}
interface MapData {
  viewBox: string;
  projection: { scale: number; translate: [number, number] };
  provinces: Province[];
  islands: Islands;
  seaLabel: [number, number];
}

interface CheckpointPin {
  id: string;
  name: string;
  nameVi?: string | null;
  latitude: number;
  longitude: number;
  isVisited: boolean;
  provinceCode?: string | null;
}

interface PassportMapProps {
  checkpoints: CheckpointPin[];
  selectedProvinceId: string | null;
  language: 'vi' | 'en';
  onSelectProvince: (provinceId: string | null) => void;
  onSelectCheckpoint: (checkpointId: string) => void;
}

const typed = mapData as unknown as MapData;

const projection = geoMercator()
  .scale(typed.projection.scale)
  .translate(typed.projection.translate);

function projectPin(c: CheckpointPin): [number, number] | null {
  const p = projection([c.longitude, c.latitude]);
  return p ? [Math.round(p[0] * 10) / 10, Math.round(p[1] * 10) / 10] : null;
}

export const PassportMap = memo(function PassportMap({
  checkpoints,
  selectedProvinceId,
  language,
  onSelectProvince,
  onSelectCheckpoint,
}: PassportMapProps) {
  const pinsByProvince = new Map<string, CheckpointPin[]>();
  for (const c of checkpoints) {
    if (!c.provinceCode) continue;
    const list = pinsByProvince.get(c.provinceCode) ?? [];
    list.push(c);
    pinsByProvince.set(c.provinceCode, list);
  }

  return (
    <svg
      role="group"
      aria-label="Việt Nam map"
      viewBox={typed.viewBox}
      className="w-full h-auto"
    >
      {/* Sea */}
      <rect x="0" y="0" width="1000" height="1100" fill="#EAF2F1" />

      {/* Provinces */}
      <g>
        {typed.provinces.map((p) => {
          const pins = pinsByProvince.get(p.id) ?? [];
          const hasPins = pins.length > 0;
          const visited = pins.some((x) => x.isVisited);
          const fill = visited
            ? 'rgba(184,58,114,0.72)'
            : hasPins
            ? '#F4C4D6'
            : '#F3EADF';
          const stroke = p.id === selectedProvinceId ? '#B83A72' : '#FFFFFF';
          const strokeWidth = p.id === selectedProvinceId ? 2 : 0.8;
          const labelFill = p.id === selectedProvinceId ? '#B83A72' : '#5b4434';
          return (
            <g key={p.id}>
              <path
                d={p.d}
                fill={fill}
                stroke={stroke}
                strokeWidth={strokeWidth}
                vectorEffect="non-scaling-stroke"
                data-province={p.id}
                data-state={visited ? 'visited' : hasPins ? 'has-pins' : 'none'}
                onClick={() => hasPins && onSelectProvince(p.id)}
                // a11y: tỉnh có điểm check-in bấm được bằng bàn phím (Tab + Enter/Space).
                role={hasPins ? 'button' : undefined}
                tabIndex={hasPins ? 0 : undefined}
                aria-label={hasPins ? `${language === 'vi' ? p.name : p.nameEn} (${pins.length})` : undefined}
                onKeyDown={hasPins ? (e) => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); onSelectProvince(p.id); } } : undefined}
                style={{ cursor: hasPins ? 'pointer' : 'default' }}
              />
              <text
                x={p.centroid[0]}
                y={p.centroid[1]}
                textAnchor="middle"
                fontSize={p.id === selectedProvinceId ? 16 : 12}
                fontWeight={p.id === selectedProvinceId ? 700 : 600}
                fill={labelFill}
                style={{ pointerEvents: 'none', paintOrder: 'stroke', stroke: '#fff', strokeWidth: 3 }}
              >
                {language === 'vi' ? p.name : p.nameEn}
              </text>
            </g>
          );
        })}
      </g>

      {/* Islands — luôn hiện */}
      <g>
        {typed.islands.hoangSa.points.map((pt, i) => (
          <circle key={`hs-${i}`} cx={pt[0]} cy={pt[1]} r={3} fill="#B83A72" fillOpacity={0.8} />
        ))}
        <text
          x={typed.islands.hoangSa.label[0]}
          y={typed.islands.hoangSa.label[1]}
          textAnchor="middle"
          fontSize={13}
          fill="#5b4434"
          style={{ pointerEvents: 'none', paintOrder: 'stroke', stroke: '#fff', strokeWidth: 3 }}
        >
          {language === 'vi' ? 'QĐ. Hoàng Sa (TP. Đà Nẵng)' : 'Hoang Sa Archipelago (Da Nang)'}
        </text>
        {typed.islands.truongSa.points.map((pt, i) => (
          <circle key={`ts-${i}`} cx={pt[0]} cy={pt[1]} r={3} fill="#B83A72" fillOpacity={0.8} />
        ))}
        <text
          x={typed.islands.truongSa.label[0]}
          y={typed.islands.truongSa.label[1]}
          textAnchor="middle"
          fontSize={13}
          fill="#5b4434"
          style={{ pointerEvents: 'none', paintOrder: 'stroke', stroke: '#fff', strokeWidth: 3 }}
        >
          {language === 'vi' ? 'QĐ. Trường Sa (Khánh Hòa)' : 'Truong Sa Archipelago (Khanh Hoa)'}
        </text>
      </g>

      {/* Sea label */}
      <text
        x={typed.seaLabel[0]}
        y={typed.seaLabel[1]}
        textAnchor="middle"
        fontSize={14}
        fontStyle="italic"
        fill="#5b4434"
        opacity={0.7}
        style={{ pointerEvents: 'none' }}
      >
        {language === 'vi' ? 'Biển Đông' : 'East Sea'}
      </text>

      {/* Checkpoint pins */}
      <g>
        {checkpoints.map((c) => {
          const pt = projectPin(c);
          if (!pt) return null;
          return (
            <g key={c.id} onClick={() => onSelectCheckpoint(c.id)} style={{ cursor: 'pointer' }}>
              <circle
                cx={pt[0]}
                cy={pt[1]}
                r={6}
                fill={c.isVisited ? '#B83A72' : '#FFFFFF'}
                stroke="#B83A72"
                strokeWidth={2}
                vectorEffect="non-scaling-stroke"
              >
                <title>{c.nameVi ?? c.name}</title>
              </circle>
              {c.isVisited && (
                <text
                  x={pt[0]}
                  y={pt[1] + 1}
                  textAnchor="middle"
                  dominantBaseline="middle"
                  fontSize={8}
                  fontWeight={700}
                  fill="#fff"
                  style={{ pointerEvents: 'none' }}
                >
                  ✓
                </text>
              )}
            </g>
          );
        })}
      </g>
    </svg>
  );
});