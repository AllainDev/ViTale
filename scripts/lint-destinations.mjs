// V3-11: kiem tra noi dung content/destinations/**.json va sinh CREDITS.md.
// Chay: node scripts/lint-destinations.mjs   (exit 1 neu co loi)
import { readFileSync, readdirSync, writeFileSync, statSync } from 'node:fs';
import { join, basename, relative } from 'node:path';

const root = join(import.meta.dirname, '..', 'content', 'destinations');
const map = JSON.parse(readFileSync(join(import.meta.dirname, '..', 'frontend', 'src', 'data', 'vnMap34.json'), 'utf8'));
const { scale, translate: [tx, ty] } = map.projection; // d3.geoMercator
const centroids = Object.fromEntries(map.provinces.map((p) => [p.id, {
  lon: ((p.centroid[0] - tx) / scale) * 180 / Math.PI,
  lat: (2 * Math.atan(Math.exp((ty - p.centroid[1]) / scale)) - Math.PI / 2) * 180 / Math.PI,
}]));

const PLACE_TYPES = ['spot', 'complex', 'town', 'vast'];
const LICENSES = /^(CC0|Public domain|CC BY(-SA)? [0-9.]+|Unsplash License|Pexels License)$/;
const BANNED = ['nestled', 'hidden gem', 'tapestry', 'vibrant', 'bustling', 'a must-visit', 'must-visit',
  'viên ngọc ẩn', 'không thể bỏ lỡ'];
const EMOJI = /\p{Extended_Pictographic}/u;
const words = (s) => s.replace(/[*#>_`]/g, ' ').split(/\s+/).filter((w) => /[\p{L}\p{N}]/u.test(w)).length;
const km = (a, b) => {
  const r = Math.PI / 180, dLat = (b.lat - a.lat) * r, dLon = (b.lon - a.lon) * r;
  const h = Math.sin(dLat / 2) ** 2 + Math.cos(a.lat * r) * Math.cos(b.lat * r) * Math.sin(dLon / 2) ** 2;
  return 12742 * Math.asin(Math.sqrt(h));
};

const files = [];
const walk = (dir) => readdirSync(dir).forEach((n) => {
  const p = join(dir, n);
  if (n.startsWith('_')) return;
  if (statSync(p).isDirectory()) walk(p); else if (n.endsWith('.json')) files.push(p);
});
walk(root);

const errors = [];
const slugs = new Set();
const all = [];
for (const file of files) {
  const rel = relative(root, file).replaceAll('\\', '/');
  const err = (m) => errors.push(`${rel}: ${m}`);
  let d;
  try { d = JSON.parse(readFileSync(file, 'utf8')); } catch (e) { err(`JSON loi: ${e.message}`); continue; }
  all.push(d);

  for (const k of ['provinceCode', 'slug', 'placeType', 'nameVi', 'nameEn', 'checkinPointNote',
    'summaryVi', 'summaryEn', 'storyVi', 'storyEn']) {
    if (typeof d[k] !== 'string' || !d[k].trim()) err(`thieu ${k}`);
  }
  if (d.slug !== basename(file, '.json')) err('slug phai trung ten file');
  if (slugs.has(d.slug)) err(`slug trung: ${d.slug}`);
  slugs.add(d.slug);
  if (!centroids[d.provinceCode]) err(`provinceCode khong co trong vnMap34.json: ${d.provinceCode}`);
  if (rel.split('/')[0] !== d.provinceCode) err('thu muc phai la provinceCode');
  if (!PLACE_TYPES.includes(d.placeType)) err(`placeType sai: ${d.placeType}`);
  if (!(d.radiusMeters >= 50 && d.radiusMeters <= 5000)) err('radiusMeters ngoai 50-5000');
  if (!(d.latitude >= 8 && d.latitude <= 24 && d.longitude >= 102 && d.longitude <= 118)) err('toa do ngoai lat 8-24 / lng 102-118');
  else if (centroids[d.provinceCode]) {
    const dist = km(centroids[d.provinceCode], { lat: d.latitude, lon: d.longitude });
    if (dist > 250) err(`cach tam tinh ${dist.toFixed(0)} km (> 250)`);
  }

  for (const [k, min, max] of [['summaryVi', 1, 25], ['summaryEn', 1, 25], ['storyVi', 180, 300], ['storyEn', 160, 260]]) {
    if (typeof d[k] !== 'string') continue;
    const n = words(d[k]);
    if (n < min || n > max) err(`${k} ${n} tu (can ${min}-${max})`);
  }
  const text = [d.nameVi, d.nameEn, d.summaryVi, d.summaryEn, d.storyVi, d.storyEn, d.checkinPointNote].join('\n');
  for (const b of BANNED) if (text.toLowerCase().includes(b)) err(`tu cam: "${b}"`);
  if (EMOJI.test(text)) err('co emoji');

  if (!Array.isArray(d.sources) || d.sources.length < 1 || !d.sources.every((s) => /^https:\/\//.test(s))) err('can >= 1 nguon https');
  if (!Array.isArray(d.images) || d.images.length < 2 || d.images.length > 4) err('can 2-4 anh');
  for (const [i, img] of (d.images ?? []).entries()) {
    for (const k of ['file', 'altVi', 'altEn', 'credit', 'license', 'sourceUrl']) {
      if (typeof img[k] !== 'string' || !img[k].trim()) err(`anh ${i + 1}: thieu ${k}`);
    }
    if (img.license && !LICENSES.test(img.license)) err(`anh ${i + 1}: giay phep khong chap nhan "${img.license}"`);
    if (img.sourceUrl && !/^https:\/\/(commons\.wikimedia\.org|unsplash\.com|www\.pexels\.com)\//.test(img.sourceUrl)) {
      err(`anh ${i + 1}: nguon anh chi Wikimedia Commons / Unsplash / Pexels`);
    }
  }
}

all.sort((a, b) => `${a.provinceCode}/${a.slug}`.localeCompare(`${b.provinceCode}/${b.slug}`));
const credits = ['# Ảnh điểm đến — tác giả & giấy phép', '',
  '_Sinh tự động bởi `node scripts/lint-destinations.mjs` — đừng sửa tay._', '',
  '| Điểm đến | Ảnh | Tác giả | Giấy phép |', '|---|---|---|---|',
  ...all.flatMap((d) => (d.images ?? []).map((img) =>
    `| ${d.nameVi} | [${img.altEn}](${img.sourceUrl}) | ${img.credit} | ${img.license} |`)), ''];
writeFileSync(join(root, 'CREDITS.md'), credits.join('\n'));

if (errors.length) {
  console.error(errors.join('\n'));
  console.error(`\nFAIL: ${errors.length} loi trong ${files.length} file`);
  process.exit(1);
}
console.log(`PASS: ${files.length} diem den, ${all.reduce((n, d) => n + d.images.length, 0)} anh`);
