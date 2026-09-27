'use client';

import { useId } from 'react';
import { toSvgId } from './svgId';

/**
 * BrocadeBand — dải thổ cẩm dệt (DESIGN-BRIEF mục 6).
 * Vẽ theo lưới ô vuông như sợi dệt: mỗi mô-típ rộng 11 ô, cao 17 ô
 *   - 2 hàng viền trên + 2 hàng viền dưới (hàng ngoài = màu 2, hàng trong = màu viền)
 *   - hình thoi bậc thang lồng nhau quanh tâm, theo khoảng cách Manhattan d:
 *       d = 0, 3 → màu 1 · d = 1, 4 → màu 2 · d = 2, 5, 6 → nền · d = 7 → chấm
 *
 * ⚠️ Bảng màu theo dân tộc là CÁCH ĐIỆU, chưa được nghệ nhân/chuyên gia xác nhận là
 * đúng hoa văn của dân tộc đó [CẦN XÁC NHẬN]. Không ghi tên dân tộc cạnh dải này.
 * Bảng `brand` theo màu thương hiệu (nâu đất + vàng đất + đỏ son); các bảng dân tộc dùng màu sợi
 * dệt riêng (`cham`, `do-son`, `xanh-la`) — những token này CHỈ dùng cho thổ cẩm.
 */
export type BrocadePalette = 'brand' | 'hmong' | 'thai' | 'ede' | 'kinh';

interface PaletteColors {
  bg: string;
  c1: string;
  c2: string;
  dot: string;
  edge: string;
}

const v = (token: string) => `var(--color-${token})`;

const PALETTES: Record<BrocadePalette, PaletteColors> = {
  brand: { bg: v('hong-sen'), c1: v('vang-non'), c2: v('xanh-ngoc'), dot: v('hong-nhat'), edge: v('vang-non') },
  hmong: { bg: v('cham'), c1: v('giay-do'), c2: v('do-son'), dot: v('vang-nghe'), edge: v('xanh-la') },
  thai: { bg: v('muc'), c1: v('vang-nghe'), c2: v('xanh-la'), dot: v('giay-do'), edge: v('do-son') },
  ede: { bg: v('muc'), c1: v('vang-nghe'), c2: v('do-son'), dot: v('giay-do'), edge: v('vang-nghe') },
  kinh: { bg: v('chu-phu'), c1: v('giay-do'), c2: v('muc'), dot: v('vang-nghe'), edge: v('giay-do') },
};

const COLS = 11;
const ROWS = 17;
const CX = 5;
const CY = 8;

type CellKey = 'c1' | 'c2' | 'dot' | 'edge';

/** Tính một lần: danh sách ô có màu (ô nền để trống). */
const CELLS: { x: number; y: number; key: CellKey }[] = (() => {
  const out: { x: number; y: number; key: CellKey }[] = [];
  for (let y = 0; y < ROWS; y++) {
    for (let x = 0; x < COLS; x++) {
      if (y === 0 || y === ROWS - 1) { out.push({ x, y, key: 'c2' }); continue; }
      if (y === 1 || y === ROWS - 2) { out.push({ x, y, key: 'edge' }); continue; }
      if (y === 2 || y === ROWS - 3) continue;
      const d = Math.abs(x - CX) + Math.abs(y - CY);
      if (d === 0 || d === 3) out.push({ x, y, key: 'c1' });
      else if (d === 1 || d === 4) out.push({ x, y, key: 'c2' });
      else if (d === 7) out.push({ x, y, key: 'dot' });
    }
  }
  return out;
})();

export interface BrocadeBandProps {
  palette?: BrocadePalette;
  /** Cạnh một ô, px (brief: 1.6–3). Chiều cao dải = 17 × cell. */
  cell?: number;
  className?: string;
}

export function BrocadeBand({ palette = 'brand', cell = 2, className = '' }: BrocadeBandProps) {
  const rid = useId();
  const patternId = toSvgId(rid, `brocade-${palette}`);
  const colors = PALETTES[palette];
  const w = COLS * cell;
  const h = ROWS * cell;

  return (
    <svg
      width="100%"
      height={h}
      aria-hidden="true"
      focusable="false"
      className={`block ${className}`}
      style={{ display: 'block' }}
    >
      <defs>
        <pattern id={patternId} x={0} y={0} width={w} height={h} patternUnits="userSpaceOnUse">
          <rect x={0} y={0} width={w} height={h} style={{ fill: colors.bg }} />
          {CELLS.map((c) => (
            <rect
              key={`${c.x}-${c.y}`}
              x={c.x * cell}
              y={c.y * cell}
              width={cell}
              height={cell}
              style={{ fill: colors[c.key] }}
              shapeRendering="crispEdges"
            />
          ))}
        </pattern>
      </defs>
      <rect x={0} y={0} width="100%" height={h} fill={`url(#${patternId})`} />
    </svg>
  );
}

export default BrocadeBand;
