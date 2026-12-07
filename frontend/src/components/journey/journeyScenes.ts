/**
 * Hình học cho "Hành trình qua Việt Nam" — trang chủ ViTale (D9, 2026-09-27).
 *
 * Toàn bộ phong cảnh vẽ trên một sân khấu SVG 1600×900. Mỗi lớp (núi xa, núi giữa,
 * đất gần, dải nước) là MỘT path có cấu trúc lệnh giống hệt nhau ở mọi cảnh
 * (M + 16 đoạn C + L + L + Z), nên GSAP nội suy thẳng chuỗi `d` giữa các cảnh:
 * dãy núi phía Bắc giãn ra thành núi đá vôi Tràng An, tách thành đảo Hạ Long,
 * dòng sông nở thành biển rồi thu lại thành sông Mê Kông — cùng một thế giới đổi hình.
 */

export const STAGE_W = 1600;
export const STAGE_H = 900;

/** Số điểm điều khiển của mỗi đường sống núi — PHẢI giống nhau ở mọi cảnh. */
export const RIDGE_POINTS = 17;
const X0 = -100;
const STEP = (STAGE_W + 200) / (RIDGE_POINTS - 1); // 112.5
const BOTTOM = 1000;

const r1 = (n: number) => Math.round(n * 10) / 10;
const xs = (i: number) => X0 + i * STEP;

type Pt = [number, number];

/** Catmull-Rom → Bézier bậc 3; trả về chuỗi các lệnh C (không có M). */
function curve(points: Pt[], tension = 1): string {
  let d = '';
  for (let i = 0; i < points.length - 1; i++) {
    const p0 = points[i - 1] ?? points[i];
    const p1 = points[i];
    const p2 = points[i + 1];
    const p3 = points[i + 2] ?? p2;
    const c1: Pt = [p1[0] + ((p2[0] - p0[0]) / 6) * tension, p1[1] + ((p2[1] - p0[1]) / 6) * tension];
    const c2: Pt = [p2[0] - ((p3[0] - p1[0]) / 6) * tension, p2[1] - ((p3[1] - p1[1]) / 6) * tension];
    d += `C${r1(c1[0])} ${r1(c1[1])} ${r1(c2[0])} ${r1(c2[1])} ${r1(p2[0])} ${r1(p2[1])}`;
  }
  return d;
}

function assertLen(ys: readonly number[], what: string) {
  if (ys.length !== RIDGE_POINTS) throw new Error(`${what}: cần ${RIDGE_POINTS} điểm, có ${ys.length}`);
}

/** Một dãy núi/đất khép kín xuống đáy sân khấu. `ys` = độ cao (y) tại 17 điểm cách đều. */
export function ridgePath(ys: readonly number[]): string {
  assertLen(ys, 'ridge');
  const pts: Pt[] = ys.map((y, i) => [xs(i), y]);
  return `M${r1(pts[0][0])} ${r1(pts[0][1])}${curve(pts)}L${r1(xs(RIDGE_POINTS - 1))} ${BOTTOM}L${X0} ${BOTTOM}Z`;
}

/** Dải nước: mép trên + mép dưới, khép kín. Sông mỏng hay biển rộng đều cùng cấu trúc. */
export function bandPath(top: readonly number[], bottom: readonly number[]): string {
  assertLen(top, 'band top');
  assertLen(bottom, 'band bottom');
  const t: Pt[] = top.map((y, i) => [xs(i), y]);
  const b: Pt[] = bottom.map((y, i) => [xs(i), y]).reverse() as Pt[];
  return `M${r1(t[0][0])} ${r1(t[0][1])}${curve(t)}L${r1(b[0][0])} ${r1(b[0][1])}${curve(b)}Z`;
}

/** Đường đồng mức (hở) — dùng cho các bậc ruộng. */
export function linePath(ys: readonly number[]): string {
  assertLen(ys, 'line');
  const pts: Pt[] = ys.map((y, i) => [xs(i), y]);
  return `M${r1(pts[0][0])} ${r1(pts[0][1])}${curve(pts)}`;
}

/** Mép trên của dải ruộng bậc thang giữa hai đường đồng mức. */
export function terraceBandPath(upper: readonly number[], lower: readonly number[]): string {
  return bandPath(upper, lower);
}

export type SceneId = 'terraces' | 'trangan' | 'halong' | 'hue' | 'hoian' | 'coast' | 'mekong' | 'panorama';

export interface Layer {
  ys: readonly number[];
  fill: string;
}

export interface SceneDef {
  id: SceneId;
  /** Màu trời: đỉnh → chân trời. */
  sky: readonly [string, string];
  sun: { cx: number; cy: number; r: number; fill: string; opacity: number };
  far: Layer;
  mid: Layer;
  near: Layer;
  water: { top: readonly number[]; bottom: readonly number[]; fill: string };
  /** Độ đậm sương mù 0–1. */
  mist: number;
  /** Chữ chú thích trên nền tối (Hội An lúc chạng vạng). */
  darkSky?: boolean;
}

const flat = (y: number) => Array.from({ length: RIDGE_POINTS }, () => y);
const hidden = flat(990);

/**
 * 8 cảnh theo thứ tự hành trình. Toạ độ y: số nhỏ = cao.
 * Vị trí vật thể trong JourneyProps.tsx khớp với các độ cao này.
 */
export const SCENES: readonly SceneDef[] = [
  {
    // 01 — Ruộng bậc thang Tây Bắc, buổi sáng có sương
    id: 'terraces',
    sky: ['#F1DFAE', '#FBF3DD'],
    sun: { cx: 1180, cy: 250, r: 92, fill: '#F2D27E', opacity: 0.9 },
    far: { ys: [360, 340, 318, 330, 352, 338, 312, 300, 322, 346, 330, 306, 296, 318, 340, 352, 360], fill: '#CDD0B6' },
    mid: { ys: [470, 452, 430, 418, 436, 462, 448, 420, 404, 426, 452, 470, 450, 428, 440, 462, 476], fill: '#A2AF95' },
    near: { ys: [548, 552, 566, 582, 596, 612, 630, 646, 654, 646, 634, 622, 612, 606, 602, 610, 622], fill: '#D8B55C' },
    water: { top: hidden, bottom: flat(1000), fill: '#8FAEAA' },
    mist: 0.85,
  },
  {
    // 02 — Tràng An, Ninh Bình: núi đá vôi, sông xanh, thuyền nan
    id: 'trangan',
    sky: ['#ECE6CE', '#F9F3E0'],
    sun: { cx: 1260, cy: 190, r: 64, fill: '#F4DC98', opacity: 0.75 },
    far: { ys: [420, 300, 430, 262, 410, 438, 286, 420, 250, 404, 432, 296, 418, 276, 430, 318, 424], fill: '#C1CBBB' },
    mid: { ys: [520, 520, 330, 540, 548, 566, 250, 520, 560, 300, 214, 540, 560, 360, 540, 548, 560], fill: '#8FA491' },
    near: { ys: [990, 990, 990, 990, 990, 990, 990, 990, 990, 990, 990, 990, 990, 990, 420, 150, 120], fill: '#6D8672' },
    water: {
      top: [652, 650, 646, 640, 636, 638, 644, 650, 652, 648, 642, 638, 640, 646, 652, 656, 658],
      bottom: [768, 772, 770, 764, 760, 764, 772, 778, 776, 770, 764, 762, 766, 772, 778, 780, 780],
      fill: '#8FAEAA',
    },
    mist: 0.45,
  },
  {
    // 03 — Vịnh Hạ Long: đá vôi tách thành đảo, sông nở thành biển
    id: 'halong',
    sky: ['#E8E7D5', '#FAF5E6'],
    sun: { cx: 820, cy: 220, r: 70, fill: '#F7E7B6', opacity: 0.8 },
    far: { ys: [600, 506, 600, 520, 492, 600, 600, 488, 600, 512, 600, 600, 498, 480, 600, 520, 600], fill: '#C4CFC6' },
    mid: { ys: [660, 660, 420, 660, 660, 380, 350, 660, 660, 660, 430, 660, 660, 660, 360, 660, 660], fill: '#94A99C' },
    near: { ys: [300, 340, 990, 990, 990, 990, 990, 990, 990, 990, 990, 990, 990, 990, 990, 990, 990], fill: '#718779' },
    water: { top: [562, 560, 558, 558, 560, 562, 562, 560, 558, 558, 560, 562, 562, 560, 558, 558, 560], bottom: flat(1000), fill: '#9DBAB5' },
    mist: 0.3,
  },
  {
    // 04 — Huế: núi Ngự Bình, hàng cây, sông Hương, chùa Thiên Mụ
    id: 'hue',
    sky: ['#F2DAAB', '#FBEFD6'],
    sun: { cx: 1260, cy: 330, r: 80, fill: '#EDBF6A', opacity: 0.85 },
    far: { ys: [488, 480, 470, 462, 458, 456, 452, 436, 424, 424, 436, 456, 468, 474, 480, 486, 490], fill: '#CBC2A6' },
    mid: { ys: [568, 556, 562, 552, 560, 550, 558, 552, 560, 554, 548, 558, 550, 560, 552, 560, 566], fill: '#8D9C7D' },
    near: { ys: [748, 746, 744, 746, 748, 750, 748, 746, 746, 748, 750, 752, 750, 748, 748, 750, 752], fill: '#AD986A' },
    water: {
      top: [664, 662, 660, 660, 662, 664, 664, 662, 660, 660, 662, 664, 664, 662, 660, 660, 662],
      bottom: [752, 752, 750, 750, 752, 754, 754, 752, 750, 750, 752, 754, 754, 752, 750, 750, 752],
      fill: '#A2B6A8',
    },
    mist: 0,
  },
  {
    // 05 — Hội An lúc chạng vạng: phố vàng, sông Thu Bồn, đèn lồng
    id: 'hoian',
    sky: ['#86788C', '#E6B58A'],
    sun: { cx: 1350, cy: 600, r: 70, fill: '#E7A45E', opacity: 0.55 },
    far: { ys: [560, 556, 552, 548, 552, 556, 552, 548, 552, 556, 552, 548, 552, 556, 552, 548, 552], fill: '#7E7086' },
    mid: { ys: [600, 596, 590, 596, 600, 594, 590, 596, 600, 594, 590, 596, 600, 594, 590, 596, 600], fill: '#6A5F70' },
    near: { ys: hidden, fill: '#5D5466' },
    water: { top: [706, 704, 702, 702, 704, 706, 706, 704, 702, 702, 704, 706, 706, 704, 702, 702, 704], bottom: flat(1000), fill: '#5E6E78' },
    mist: 0,
    darkSky: true,
  },
  {
    // 06 — Biển miền Trung: bờ cát, dừa, thuyền thúng
    id: 'coast',
    sky: ['#F4E3BF', '#FDF6E6'],
    sun: { cx: 860, cy: 470, r: 84, fill: '#F5CF83', opacity: 0.9 },
    far: { ys: [470, 488, 512, 540, 556, 562, 566, 566, 566, 566, 566, 566, 566, 566, 566, 566, 566], fill: '#BEC7BA' },
    mid: { ys: flat(600), fill: '#9FB0A4' },
    near: { ys: [700, 706, 716, 732, 760, 800, 852, 920, 990, 990, 990, 990, 990, 990, 990, 990, 990], fill: '#E8D19E' },
    water: { top: [568, 566, 566, 566, 566, 566, 566, 566, 566, 566, 566, 566, 566, 566, 566, 566, 568], bottom: flat(1000), fill: '#8FAEAA' },
    mist: 0,
  },
  {
    // 07 — Đồng bằng sông Cửu Long: dừa, dừa nước, chợ nổi
    id: 'mekong',
    sky: ['#F0DBA4', '#FBF0D2'],
    sun: { cx: 1100, cy: 250, r: 78, fill: '#F0C872', opacity: 0.85 },
    far: { ys: [548, 544, 540, 536, 540, 544, 540, 534, 538, 544, 540, 536, 540, 544, 540, 536, 540], fill: '#A9AF8C' },
    mid: { ys: [600, 586, 574, 590, 578, 592, 580, 588, 576, 590, 582, 574, 588, 578, 590, 580, 596], fill: '#7B906F' },
    near: { ys: [720, 728, 744, 770, 812, 870, 940, 990, 990, 990, 990, 990, 990, 990, 990, 990, 990], fill: '#6C7F57' },
    water: { top: [660, 658, 656, 654, 654, 656, 658, 660, 660, 658, 656, 654, 654, 656, 658, 660, 660], bottom: flat(1000), fill: '#B5A67A' },
    mist: 0,
  },
  {
    // 08 — Toàn cảnh: núi Bắc bên trái, đá vôi, biển, sông miền Nam bên phải
    id: 'panorama',
    sky: ['#F4E2B6', '#FFF7E3'],
    sun: { cx: 800, cy: 300, r: 132, fill: '#F2D48A', opacity: 0.7 },
    far: { ys: [330, 300, 318, 350, 330, 372, 404, 430, 452, 470, 486, 500, 512, 520, 526, 530, 534], fill: '#CACBB1' },
    mid: { ys: [470, 452, 470, 486, 400, 520, 360, 540, 420, 560, 586, 596, 600, 604, 606, 608, 610], fill: '#98A68E' },
    near: { ys: [640, 648, 664, 688, 720, 764, 820, 990, 990, 990, 990, 990, 990, 990, 760, 740, 730], fill: '#C9AE6A' },
    water: {
      top: [990, 980, 940, 880, 820, 760, 712, 680, 660, 650, 640, 632, 628, 626, 626, 628, 630],
      bottom: flat(1000),
      fill: '#9DB5AE',
    },
    mist: 0.2,
  },
];

/* ─────────── Bản đêm (chế độ tối của site) ─────────── */

/**
 * Màu dưới ánh trăng: tối đi và ngả lam. `depth` < 1 làm lớp gần tối hơn lớp xa
 * (đêm thì tiền cảnh đậm nhất, núi xa nhạt dần trong sương trăng). Giữ kênh alpha nếu có.
 */
export function nightColor(hex: string, depth = 1): string {
  if (!/^#[0-9a-f]{6}([0-9a-f]{2})?$/i.test(hex)) return hex;
  const ch = (i: number) => parseInt(hex.slice(i, i + 2), 16);
  const rgb = [ch(1) * 0.36 + 14, ch(3) * 0.4 + 16, ch(5) * 0.52 + 28].map((v) =>
    Math.round(Math.min(255, v * depth)).toString(16).padStart(2, '0'),
  );
  return `#${rgb.join('')}${hex.slice(7)}`;
}

/** Trời đêm từng cảnh: đỉnh → chân trời (Hội An giữ ánh đỏ đèn lồng ở chân trời). */
const NIGHT_SKY: Record<SceneId, readonly [string, string]> = {
  terraces: ['#0E1326', '#2A3350'],
  trangan: ['#0F1428', '#283350'],
  halong: ['#0E1428', '#263452'],
  hue: ['#11132A', '#30304E'],
  hoian: ['#120F24', '#4A3048'],
  coast: ['#0D1428', '#22385A'],
  mekong: ['#10142A', '#2C3550'],
  panorama: ['#0F1328', '#2E3452'],
};

/** Vị trí trăng — đủ thấp để màn rộng (sân khấu bị cắt phần trên) vẫn thấy; tránh chữ tiêu đề; trên vệt trăng mặt nước. */
const NIGHT_MOON: Record<SceneId, { cx: number; cy: number; r: number }> = {
  terraces: { cx: 260, cy: 300, r: 46 },
  trangan: { cx: 1260, cy: 290, r: 40 },
  halong: { cx: 860, cy: 300, r: 44 },
  hue: { cx: 1300, cy: 300, r: 44 },
  hoian: { cx: 1110, cy: 280, r: 38 },
  coast: { cx: 860, cy: 330, r: 52 },
  mekong: { cx: 1120, cy: 300, r: 44 },
  panorama: { cx: 1360, cy: 300, r: 50 },
};

/** 8 cảnh về đêm: cùng hình, mặt trời thành mặt trăng, trời chàm có sao, sương mỏng hơn. */
export const NIGHT_SCENES: readonly SceneDef[] = SCENES.map((s) => ({
  ...s,
  sky: NIGHT_SKY[s.id],
  sun: { ...NIGHT_MOON[s.id], fill: '#F1EAD6', opacity: 0.95 },
  far: { ...s.far, fill: nightColor(s.far.fill, 1) },
  mid: { ...s.mid, fill: nightColor(s.mid.fill, 0.86) },
  near: { ...s.near, fill: nightColor(s.near.fill, 0.7) },
  water: { ...s.water, fill: nightColor(s.water.fill, 0.92) },
  mist: s.mist * 0.45,
}));

export const scenesFor = (night: boolean): readonly SceneDef[] => (night ? NIGHT_SCENES : SCENES);

export const SCENE_COUNT = SCENES.length;

/** Các đường bậc ruộng (cảnh 01), tính từ sống đất gần + độ lệch có gợn. */
export function terraceLines(count = 11): number[][] {
  const base = SCENES[0].near.ys;
  const lines: number[][] = [];
  for (let k = 1; k <= count; k++) {
    lines.push(base.map((y, i) => y + k * 27 + Math.sin(i * 0.9 + k * 1.7) * 5 + k * k * 0.6));
  }
  return lines;
}
