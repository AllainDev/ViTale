// Sinh src/data/vnMap34.json từ public/data/vietnam-merged.geojson — node scripts/gen-vn-maps.mjs
import fs from 'fs';
import * as topo from 'topojson-client';
import { geoMercator, geoPath, geoBounds, geoCentroid } from 'd3-geo';

const read = (p) => JSON.parse(fs.readFileSync(new URL(p, import.meta.url), 'utf8'));

const provincesGeo = read('../public/data/vietnam-merged.geojson');
const meta = read('../src/data/vietnam-provinces-2025.json').provinces;

// Toạ độ gần đúng các đảo/đá chính (~0.05° chính xác, đủ cho tỉ lệ toàn quốc).
const HOANG_SA = [[112.33,16.83],[112.27,16.98],[112.73,16.67],[111.60,16.53],[111.71,16.45],[111.74,16.46],[111.20,15.78],[111.75,16.06],[112.10,16.97],[111.50,16.45]];
const TRUONG_SA = [[111.92,8.64],[114.33,11.43],[114.36,10.18],[114.33,9.88],[114.48,10.38],[112.92,7.89],[113.30,8.10],[113.69,8.96],[114.36,10.38],[114.10,11.05],[115.28,10.18],[116.60,10.80],[114.65,9.30],[112.89,9.28]];

const W = 1000, H = 1100, PAD = 24;
const proj = geoMercator().fitExtent([[PAD, PAD], [W - PAD, H - PAD]],
  { type: 'MultiPoint', coordinates: [[102.1, 23.45], [117.9, 6.4]] });
const path = geoPath(proj).digits(1);
const r1 = (n) => Math.round(n * 10) / 10;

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

// vnMapData.ts cho trang chủ (V22 dùng) — dùng vietnam-topo.json (63 tỉnh cũ) chỉ lấy đường viền.
const topoVN = read('../public/data/vietnam-topo.json');
const merged = topo.merge(topoVN, topoVN.objects.default.geometries);
const W2 = 560, H2 = 900;
const proj2v = geoMercator().fitExtent([[20, 20], [W2 - 20, H2 - 20]], { type: 'MultiPoint', coordinates: [[102.1, 23.4], [114.6, 8.4]] });
const r1v = (n) => Math.round(n * 10) / 10;
const parts = [];
for (const poly of merged.coordinates) {
  const ring = poly[0].map((c) => proj2v(c));
  let minx = 1e9, maxx = -1e9, miny = 1e9, maxy = -1e9;
  for (const [x, y] of ring) { minx = Math.min(minx, x); maxx = Math.max(maxx, x); miny = Math.min(miny, y); maxy = Math.max(maxy, y); }
  if ((maxx - minx) * (maxy - miny) < 6) continue;
  const out = [ring[0]];
  for (const p of ring) { const q = out[out.length - 1]; if (Math.hypot(p[0] - q[0], p[1] - q[1]) > 2.2) out.push(p); }
  if (out.length < 4) continue;
  parts.push('M' + out.map(([x, y]) => `${r1v(x)} ${r1v(y)}`).join('L') + 'Z');
}
const pts = { sapa: [103.84, 22.34], ninhbinh: [105.91, 20.25], halong: [107.08, 20.95], hanoi: [105.85, 21.03], phongnha: [106.28, 17.59], hue: [107.59, 16.46], danang: [108.22, 16.05], hoian: [108.33, 15.88], hcmc: [106.70, 10.78], mekong: [105.78, 10.03], phuquoc: [103.96, 10.22], hoangsa: [112.0, 16.5], truongsa: [114.0, 10.0] };
const P = Object.fromEntries(Object.entries(pts).map(([k, c]) => [k, proj2v(c).map(r1v)]));
const journey = `// Sinh tự động từ public/data/vietnam-topo.json — đường viền đất liền Việt Nam đã giản lược,\n// chiếu Mercator vào khung ${W2}×${H2}. Hoàng Sa, Trường Sa vẽ thêm bằng cụm chấm ở component.\nexport const VN_MAP_VIEWBOX = '0 0 ${W2} ${H2}';\nexport const VN_OUTLINE = ${JSON.stringify(parts.join(''))};\nexport const VN_POINTS = ${JSON.stringify(P)} as const;\n`;
fs.writeFileSync(new URL('../src/components/journey/vnMapData.ts', import.meta.url), journey);
console.log('vnMapData.ts', parts.length, 'parts');