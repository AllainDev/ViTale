// Sinh src/data/vnMap34.json (Hộ chiếu, V21) + src/components/journey/vnMapData.ts (trang chủ, V22) —
// node scripts/gen-vn-maps.mjs
import fs from 'fs';
import * as topo from 'topojson-client';
import { geoMercator, geoPath } from 'd3-geo';

const read = (p) => JSON.parse(fs.readFileSync(new URL(p, import.meta.url), 'utf8'));
const r1 = (n) => Math.round(n * 10) / 10;

// ── Toạ độ thật quần đảo (chia sẻ Passport + Trang chủ) ────────────────────
const HOANG_SA = [[112.33,16.83],[112.27,16.98],[112.73,16.67],[111.60,16.53],[111.71,16.45],[111.74,16.46],[111.20,15.78],[111.75,16.06],[112.10,16.97],[111.50,16.45]];
const TRUONG_SA = [[111.92,8.64],[114.33,11.43],[114.36,10.18],[114.33,9.88],[114.48,10.38],[112.92,7.89],[113.30,8.10],[113.69,8.96],[114.36,10.38],[114.10,11.05],[115.28,10.18],[116.60,10.80],[114.65,9.30],[112.89,9.28]];

// ════════════════════════════════════════════════════════════════════════
// PHẦN 1: Hộ chiếu — 34 tỉnh (V21)
// ════════════════════════════════════════════════════════════════════════
const provincesGeo = read('../public/data/vietnam-merged.geojson');
const meta = read('../src/data/vietnam-provinces-2025.json').provinces;

const W = 1000, H = 1100, PAD = 24;
const proj = geoMercator().fitExtent([[PAD, PAD], [W - PAD, H - PAD]],
  { type: 'MultiPoint', coordinates: [[102.1, 23.45], [117.9, 6.4]] });
const path = geoPath(proj).digits(1);

const provinces = provincesGeo.features.map((f) => {
  const m = meta.find((x) => x.id === f.properties.id);
  if (!m) throw new Error('Province id not in vietnam-provinces-2025.json: ' + f.properties.id);
  const [[x0, y0], [x1, y1]] = path.bounds(f);
  const [cx, cy] = path.centroid(f);
  return { id: m.id, name: m.name, nameEn: m.nameEn, d: path(f), centroid: [r1(cx), r1(cy)], bbox: [r1(x0), r1(y0), r1(x1), r1(y1)] };
});
if (provinces.length !== 34) throw new Error('Expected 34 provinces, got ' + provinces.length);

const proj2 = (pts) => pts.map((c) => proj(c).map(r1));
const islands = {
  hoangSa:  { provinceId: 'DN', points: proj2(HOANG_SA),  label: proj([111.9, 17.45]).map(r1) },
  truongSa: { provinceId: 'KH', points: proj2(TRUONG_SA), label: proj([114.4, 12.15]).map(r1) },
};
const seaLabel = proj([110.6, 13.2]).map(r1);

const projection = { scale: proj.scale(), translate: proj.translate().map((n) => Math.round(n * 1000) / 1000) };

fs.writeFileSync(new URL('../src/data/vnMap34.json', import.meta.url),
  JSON.stringify({ viewBox: `0 0 ${W} ${H}`, projection, provinces, islands, seaLabel }));
console.log('vnMap34.json', provinces.length, 'provinces');

// ════════════════════════════════════════════════════════════════════════
// PHẦN 2: Trang chủ — đường viền quốc gia + điểm đến + quần đảo + deco (V22)
// ════════════════════════════════════════════════════════════════════════
const topoVN = read('../public/data/vietnam-topo.json');
const HW = 620, HH = 900;
const hp = geoMercator().fitExtent([[16, 16], [HW - 16, HH - 16]], { type: 'MultiPoint', coordinates: [[102.1, 23.45], [117.9, 6.4]] });
const P = (lonlat) => hp(lonlat).map(r1);

// Douglas–Peucker (đơn giản, đệ quy) — sai số ≤ tol pixel.
const simplify = (pts, tol) => {
  if (pts.length < 3) return pts;
  const [a, b] = [pts[0], pts[pts.length - 1]];
  let idx = -1, max = 0;
  const dx = b[0] - a[0], dy = b[1] - a[1];
  const norm = Math.hypot(dx, dy) || 1;
  for (let i = 1; i < pts.length - 1; i++) {
    const [x, y] = pts[i];
    const d = Math.abs(dy * x - dx * y + b[0] * a[1] - b[1] * a[0]) / norm;
    if (d > max) { max = d; idx = i; }
  }
  return max > tol ? [...simplify(pts.slice(0, idx + 1), tol).slice(0, -1), ...simplify(pts.slice(idx), tol)] : [a, b];
};
const area = (r) => Math.abs(r.reduce((s, [x, y], i) => {
  const [x2, y2] = r[(i + 1) % r.length]; return s + x * y2 - x2 * y;
}, 0) / 2);

const merged = topo.merge(topoVN, topoVN.objects.default.geometries);
const parts = [];
for (const poly of merged.coordinates) {
  const ringRaw = poly[0].map((c) => hp(c));
  // Vòng đã đóng (điểm cuối trùng điểm đầu) — bỏ điểm cuối trước khi DP.
  const ring = ringRaw.length > 1 && ringRaw[0][0] === ringRaw[ringRaw.length - 1][0] && ringRaw[0][1] === ringRaw[ringRaw.length - 1][1]
    ? ringRaw.slice(0, -1)
    : ringRaw;
  if (area([...ring, ring[0]]) < 1.0) continue; // giữ đảo ven bờ có diện tích ≥ 1.0 px²
  const s = simplify(ring, 0.4); // sai số ≤ 0.4 px
  if (s.length < 3) continue;
  parts.push('M' + s.map(([x, y]) => `${r1(x)} ${r1(y)}`).join('L') + 'Z');
}

const placesObj = {
  sapa: [103.84, 22.34], ninhbinh: [105.91, 20.25], halong: [107.08, 20.95], hanoi: [105.85, 21.03],
  phongnha: [106.28, 17.59], hue: [107.59, 16.46], danang: [108.22, 16.05], hoian: [108.33, 15.88],
  hcmc: [106.70, 10.78], mekong: [105.78, 10.03], phuquoc: [103.96, 10.22],
};
const deco = {
  mountains: [[103.6, 22.6], [104.2, 22.2], [104.9, 22.7], [105.6, 22.9], [103.4, 21.6], [104.6, 21.4]],
  waves: [[109.2, 14.5], [109.6, 13.2], [109.5, 12.0], [108.9, 15.6]],
  rivers: [[[105.0, 10.9], [105.6, 10.4], [106.2, 10.1], [106.7, 9.8]], [[104.9, 10.7], [105.4, 10.1], [105.9, 9.7], [106.4, 9.4]]],
};
const POINTS = Object.fromEntries(Object.entries(placesObj).map(([k, c]) => [k, P(c)]));
const homeSrc =
  `// SINH TỰ ĐỘNG bởi scripts/gen-vn-maps.mjs — KHÔNG sửa tay.\n` +
  `export const VN_MAP_VIEWBOX = '0 0 ${HW} ${HH}';\n` +
  `export const VN_OUTLINE = ${JSON.stringify(parts.join(''))} as const;\n` +
  `export const VN_POINTS = ${JSON.stringify(POINTS)} as const;\n` +
  `export const VN_ISLANDS = ${JSON.stringify({
    hoangsa:  { points: HOANG_SA.map(P), label: P([111.9, 17.45]) },
    truongsa: { points: TRUONG_SA.map(P), label: P([114.4, 12.15]) },
  })} as const;\n` +
  `export const VN_SEA_LABEL = ${JSON.stringify(P([110.6, 13.2]))} as const;\n` +
  `export const VN_DECO = ${JSON.stringify({
    mountains: deco.mountains.map(P),
    waves: deco.waves.map(P),
    rivers: deco.rivers.map((l) => l.map(P)),
  })} as const;\n`;

fs.writeFileSync(new URL('../src/components/journey/vnMapData.ts', import.meta.url), homeSrc);
console.log('vnMapData.ts', parts.length, 'rings', homeSrc.length, 'bytes');