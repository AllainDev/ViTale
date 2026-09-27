// Sinh src/components/journey/vnMapData.ts từ public/data/vietnam-topo.json: node scripts/gen-vn-map.mjs
import fs from 'fs';
import * as topo from 'topojson-client';
import { geoMercator } from 'd3-geo';
const t = JSON.parse(fs.readFileSync(new URL('../public/data/vietnam-topo.json', import.meta.url),'utf8'));
const merged = topo.merge(t, t.objects.default.geometries);
const W = 560, H = 900;
const proj = geoMercator().fitExtent([[20, 20], [W - 20, H - 20]], { type: 'MultiPoint', coordinates: [[102.1, 23.4], [114.6, 8.4]] });
const f = (n) => Math.round(n * 10) / 10;
let parts = [];
for (const poly of merged.coordinates) {
  const ring = poly[0].map((c) => proj(c));
  // bỏ đảo quá nhỏ
  let minx=1e9,maxx=-1e9,miny=1e9,maxy=-1e9; for (const [x,y] of ring){minx=Math.min(minx,x);maxx=Math.max(maxx,x);miny=Math.min(miny,y);maxy=Math.max(maxy,y);}
  if ((maxx-minx)*(maxy-miny) < 6) continue;
  const out = [ring[0]];
  for (const p of ring) { const q = out[out.length-1]; if (Math.hypot(p[0]-q[0], p[1]-q[1]) > 2.2) out.push(p); }
  if (out.length < 4) continue;
  parts.push('M' + out.map(([x,y]) => `${f(x)} ${f(y)}`).join('L') + 'Z');
}
const pts = {
  sapa:[103.84,22.34], ninhbinh:[105.91,20.25], halong:[107.08,20.95], hanoi:[105.85,21.03], phongnha:[106.28,17.59], hue:[107.59,16.46], danang:[108.22,16.05], hoian:[108.33,15.88], hcmc:[106.70,10.78], mekong:[105.78,10.03], phuquoc:[103.96,10.22],
  hoangsa:[112.0,16.5], truongsa:[114.0,10.0],
};
const P = Object.fromEntries(Object.entries(pts).map(([k,c]) => [k, proj(c).map(f)]));
const src = `// Sinh tự động từ public/data/vietnam-topo.json (mkmap.mjs) — đường viền đất liền Việt Nam đã giản lược,\n// chiếu Mercator vào khung ${W}×${H}. Hoàng Sa, Trường Sa vẽ thêm bằng cụm chấm ở component.\nexport const VN_MAP_VIEWBOX = '0 0 ${W} ${H}';\nexport const VN_OUTLINE = ${JSON.stringify(parts.join(''))};\nexport const VN_POINTS = ${JSON.stringify(P)} as const;\n`;
fs.writeFileSync(new URL('../src/components/journey/vnMapData.ts', import.meta.url), src);
console.log(parts.length, src.length, P);
