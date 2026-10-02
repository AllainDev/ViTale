# TASK-V22 — Bản đồ trang chủ ("09 — Điểm đến"): đường viền chính xác, đủ Hoàng Sa/Trường Sa, nhãn không đè

| Mục | Giá trị |
|---|---|
| Giai đoạn | 4 |
| Phụ thuộc | V21 (generator) |
| Effort | M |
| Xử lý | Yêu cầu user #4 (bản đồ trang chủ) |

## 1. Hiện trạng sai (`components/journey/VietnamInkMap.tsx` + `vnMapData.ts` do `scripts/gen-vn-map.mjs` cũ sinh)
- Đường viền giản lược thô: bỏ mọi điểm cách nhau < 2,2 px và bỏ đảo diện tích < 6 px² ⇒ bờ biển răng cưa, mất Côn Đảo/Cát Bà/Lý Sơn.
- Khung chiếu chỉ tới kinh độ 114,6° ⇒ phần đông Trường Sa (tới ~117,8°) bị cắt; 2 quần đảo chỉ là 6 chấm "giả" quanh một điểm.
- Hoạ tiết núi/sóng/sông là toạ độ pixel cứng theo phép chiếu cũ ⇒ đổi khung là lệch.
- Nhãn đặt trái/phải bằng tay (`LABEL_SIDE`) — dễ đè nhau (Huế/Đà Nẵng/Hội An).

## 2. Mục tiêu (kiểm được)
1. `gen-vn-maps.mjs` (từ V21) sinh thêm `vnMapData.ts` với: đường viền quốc gia giữ chi tiết (sai số ≤ 0,8 px), giữ các đảo ven bờ có diện tích ≥ 1,5 px², 2 cụm quần đảo theo toạ độ thật (cùng danh sách V21), mọi điểm đến/hoạ tiết sinh từ kinh–vĩ độ.
2. Không nhãn nào đè nhau ở trạng thái thường lẫn khi đang chọn (test hình học).
3. Giữ nguyên phong cách nét mực + animation hiện có (GSAP vẽ đường viền, chấm nhấp nháy, glow), giữ `prefers-reduced-motion`.
4. Nhãn quần đảo song ngữ đúng D11; có "Biển Đông"/"East Sea".

## 3. Phạm vi file
SỬA: `frontend/scripts/gen-vn-maps.mjs` (thêm phần sinh trang chủ), `frontend/src/components/journey/vnMapData.ts` (file sinh), `frontend/src/components/journey/VietnamInkMap.tsx`, `frontend/src/lib/locales/vi.ts`, `en.ts` (`journey.map.hoangsa/truongsa/sea`)
TẠO: `frontend/src/components/journey/__tests__/vnMapData.test.ts`

## 4. Generator — phần trang chủ (nối vào cuối `gen-vn-maps.mjs`)
```js
// ── Trang chủ: đường viền quốc gia + điểm đến ─────────────────────────────
const HW = 620, HH = 900;
const hp = geoMercator().fitExtent([[16, 16], [HW - 16, HH - 16]], { type: 'MultiPoint', coordinates: [[102.1, 23.45], [117.9, 6.4]] });
const merged = topo.merge(topoVN, topoVN.objects.default.geometries); // MultiPolygon đất liền + đảo
const simplify = (pts, tol) => { // Douglas–Peucker (pixel)
  if (pts.length < 3) return pts;
  const [a, b] = [pts[0], pts[pts.length - 1]];
  let idx = -1, max = 0;
  for (let i = 1; i < pts.length - 1; i++) {
    const [x, y] = pts[i], dx = b[0] - a[0], dy = b[1] - a[1];
    const d = Math.abs(dy * x - dx * y + b[0] * a[1] - b[1] * a[0]) / (Math.hypot(dx, dy) || 1);
    if (d > max) { max = d; idx = i; }
  }
  return max > tol ? [...simplify(pts.slice(0, idx + 1), tol).slice(0, -1), ...simplify(pts.slice(idx), tol)] : [a, b];
};
const area = (r) => Math.abs(r.reduce((s, [x, y], i) => { const [x2, y2] = r[(i + 1) % r.length]; return s + x * y2 - x2 * y; }, 0) / 2);
const parts = [];
for (const poly of merged.coordinates) {
  const ring = poly[0].map((c) => hp(c));
  if (area(ring) < 1.5) continue;
  const s = simplify(ring, 0.8);
  if (s.length < 4) continue;
  parts.push('M' + s.map(([x, y]) => `${r1(x)} ${r1(y)}`).join('L') + 'Z');
}
const P = (lonlat) => hp(lonlat).map(r1);
const places = {
  sapa: [103.84, 22.34], ninhbinh: [105.91, 20.25], halong: [107.08, 20.95], hanoi: [105.85, 21.03],
  phongnha: [106.28, 17.59], hue: [107.59, 16.46], danang: [108.22, 16.05], hoian: [108.33, 15.88],
  hcmc: [106.70, 10.78], mekong: [105.78, 10.03], phuquoc: [103.96, 10.22],
};
const deco = {
  mountains: [[103.6, 22.6], [104.2, 22.2], [104.9, 22.7], [105.6, 22.9], [103.4, 21.6], [104.6, 21.4]],
  waves: [[109.2, 14.5], [109.6, 13.2], [109.5, 12.0], [108.9, 15.6]],
  rivers: [[[105.0, 10.9], [105.6, 10.4], [106.2, 10.1], [106.7, 9.8]], [[104.9, 10.7], [105.4, 10.1], [105.9, 9.7], [106.4, 9.4]]],
};
const homeSrc = `// SINH TỰ ĐỘNG bởi scripts/gen-vn-maps.mjs — KHÔNG sửa tay.\n` +
  `export const VN_MAP_VIEWBOX = '0 0 ${HW} ${HH}';\n` +
  `export const VN_OUTLINE = ${JSON.stringify(parts.join(''))};\n` +
  `export const VN_POINTS = ${JSON.stringify(Object.fromEntries(Object.entries(places).map(([k, c]) => [k, P(c)])))} as const;\n` +
  `export const VN_ISLANDS = ${JSON.stringify({ hoangsa: { points: HOANG_SA.map(P), label: P([111.9, 17.45]) }, truongsa: { points: TRUONG_SA.map(P), label: P([114.4, 12.15]) } })} as const;\n` +
  `export const VN_SEA_LABEL = ${JSON.stringify(P([110.6, 13.2]))} as const;\n` +
  `export const VN_DECO = ${JSON.stringify({ mountains: deco.mountains.map(P), waves: deco.waves.map(P), rivers: deco.rivers.map((l) => l.map(P)) })} as const;\n`;
fs.writeFileSync(new URL('../src/components/journey/vnMapData.ts', import.meta.url), homeSrc);
console.log('vnMapData.ts', parts.length, 'rings', homeSrc.length, 'bytes');
```
Giới hạn: `vnMapData.ts` < 60 KB; lớn hơn ⇒ tăng `tol` lên 1.0 và ghi lại.

## 5. `VietnamInkMap.tsx`
- Thay mọi toạ độ pixel cứng bằng `VN_DECO` (núi = hình răng cưa quanh từng điểm như cũ; sóng = đường `q…t…` bắt đầu tại điểm; sông = `M…Q…` qua các điểm — dùng `L` nối các điểm nếu không chắc).
- Quần đảo: vẽ từng điểm `VN_ISLANDS.*.points` (chấm r=1.8 `#715B42`), nhãn tại `label` (`m.hoangsa`, `m.truongsa`), `paint-order: stroke` viền giấy `#FFF7E3` 3 px để đọc rõ trên nét sóng.
- "Biển Đông"/"East Sea" tại `VN_SEA_LABEL`, chữ nghiêng `font-hand` 18 px màu `#8FAEAA` (là tên riêng địa lý — hiển thị cả 2 ngôn ngữ theo bản dịch).
- Nhãn điểm đến: thay `LABEL_SIDE` bằng hàm `placeLabels(points, active)` trong file: mặc định bên phải; nếu hộp nhãn (ước lượng `width = text.length * fontSize * 0.55`, `height = fontSize * 1.2`) chạm hộp nhãn khác hoặc ra ngoài viewBox ⇒ thử trái, rồi trên, rồi dưới. Export hàm để test.
- `svg` `max-w-[620px]`.

## 6. Bản dịch
`journey.map.hoangsa` VI "QĐ. Hoàng Sa" / EN "Hoang Sa Archipelago" · `truongsa` VI "QĐ. Trường Sa" / EN "Truong Sa Archipelago" · `sea` VI "Biển Đông" / EN "East Sea".
(Nếu key cũ đã có thì sửa giá trị; nhãn trang chủ không ghi tỉnh để gọn — bản đồ Hộ chiếu đã ghi.)

## 7. Test `vnMapData.test.ts`
- `VN_POINTS` đủ 11 điểm, tất cả nằm trong viewBox.
- `VN_ISLANDS.truongsa.points` có điểm với x > điểm Đà Nẵng + 150 (chứng minh không bị cắt) và mọi điểm trong viewBox.
- `placeLabels`: với 11 điểm, cả khi `active` lần lượt là từng điểm (cỡ chữ 15), không cặp hộp nhãn nào giao nhau.
- `VN_OUTLINE` chứa ≥ 5 vòng `M` (đất liền + đảo ven bờ).

## 8. Kiểm chứng
| Thao tác | Mong đợi |
|---|---|
| `node scripts/gen-vn-maps.mjs` | in số vòng & kích thước; `git diff --stat` chỉ 2 file data |
| tsc/lint/test/build | PASS |
| Trang chủ cuộn tới mục 09 ở 375/768/1280 px | đường viền mượt (không răng cưa), thấy Phú Quốc, Côn Đảo, 2 quần đảo + nhãn, "Biển Đông"; rê vào Huế/Đà Nẵng/Hội An nhãn không đè |
| Bật "giảm chuyển động" | bản đồ hiện ngay, không animation |

## 9. Commit
`fix(home): V22 bản đồ trang chủ chính xác hơn, đủ Hoàng Sa/Trường Sa, nhãn tự tránh đè`
