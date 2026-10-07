# TASK-V21 — Bản đồ Hộ chiếu mới (34 tỉnh/thành sau sáp nhập + Hoàng Sa, Trường Sa) và làm lại màn Hộ chiếu

| Mục | Giá trị |
|---|---|
| Giai đoạn | 4 |
| Phụ thuộc | V19, V18 |
| Effort | **X** (chia 2 phiên: phiên 1 = mục 3–4 backend + generator; phiên 2 = mục 5–6 component + màn) |
| Xử lý | D11, N-08, N-09; yêu cầu user #4 |

## 1. Hiện trạng sai (đã xác minh)
- `VietnamMap.tsx` vẽ từ `simplemaps-vietnam.json` (63 tỉnh CŨ, có vùng gộp lạ "Đông Bắc", "Đồng Bằng Sông Hồng", "Đông Nam Bộ", tên lỗi "Quàng Nam", "Ðong Tháp" dùng ký tự `Ð` U+00D0) rồi ghép sang 34 tỉnh mới bằng `includes()` ⇒ tô sai tỉnh, nhãn lệch.
- Gắn điểm check-in vào tỉnh bằng so khớp chuỗi mờ `region` ⇒ dễ sai.
- Không có Hoàng Sa, Trường Sa trên bản đồ Hộ chiếu.
- Đã có sẵn dữ liệu đúng: `public/data/vietnam-merged.geojson` (34 feature, `properties.id` = mã trong `src/data/vietnam-provinces-2025.json`: HN, HCM, DN, KH, …) và `public/data/vietnam-topo.json` (63 tỉnh, dùng cho đường viền quốc gia).

## 2. Kết quả mong muốn (kiểm được)
1. Bản đồ vẽ từ dữ liệu 34 tỉnh sinh sẵn lúc build (không tính toán hình học lúc chạy), đúng hình, không tỉnh nào thiếu/thừa.
2. Hoàng Sa và Trường Sa LUÔN hiện ở vị trí thật trên biển, có nhãn tên quần đảo (VI: "QĐ. Hoàng Sa (TP. Đà Nẵng)", "QĐ. Trường Sa (Khánh Hòa)"; EN: "Hoang Sa Archipelago (Da Nang)", "Truong Sa Archipelago (Khanh Hoa)") và nhãn biển "Biển Đông" / "East Sea".
3. Điểm check-in hiện thành ghim đúng toạ độ; tỉnh tô màu theo: không có điểm / có điểm / đã ghé ≥ 1 điểm / đang chọn.
4. Gắn điểm vào tỉnh bằng `regions.province_code` (contract B.9); Manager chọn tỉnh cho khu vực trong admin.
5. Bấm tỉnh ⇒ phóng tới tỉnh + mở `RegionPanel` (danh sách điểm, trạng thái, nút check-in). Có chế độ "Danh sách" thay bản đồ (a11y + máy yếu).
6. Màn Hộ chiếu theo phong cách V19 (kính, neumorphism), song ngữ đầy đủ.
7. Xoá `simplemaps-vietnam.json` và `VietnamMap.tsx`.

## 3. Backend: mã tỉnh cho khu vực
SỬA `Domain/Entities/Region.cs` (+ `ProvinceCode`, `SetProvinceCode(string?)` — chỉ nhận `^[A-Z]{2,5}$` hoặc null), `ApplicationDbContext` (`province_code`), DTO tạo/sửa region (+ `provinceCode`),
`Admin/ContentController` (lưu/trả `provinceCode`; danh sách region trả kèm), `GamificationController.GetAllCheckpoints` (DTO `NearbyGamificationCheckpointDto` + `ProvinceCode` lấy từ `c.RegionEntity?.ProvinceCode`; nếu `RegionId` null thì tra `Regions` theo `Name == c.Region`), `DatabaseSeeder` (đặt mã cho region seed).
Migration `RegionProvinceCode` + dữ liệu:
```sql
UPDATE regions SET province_code = 'HN'  WHERE province_code IS NULL AND lower(name) IN ('hà nội','ha noi','hanoi','tp. hà nội');
UPDATE regions SET province_code = 'HCM' WHERE province_code IS NULL AND lower(name) IN ('hồ chí minh','tp. hồ chí minh','ho chi minh','ho chi minh city','sài gòn','tp.hcm');
UPDATE regions SET province_code = 'DN'  WHERE province_code IS NULL AND lower(name) IN ('đà nẵng','da nang','tp. đà nẵng');
```
(Nếu checkpoints có `region` mà bảng `regions` chưa có dòng tương ứng: chạy endpoint có sẵn `POST /admin/regions/sync-from-legacy` sau migrate — ghi vào báo cáo.)
Frontend admin `app/admin/regions/page.tsx`: thêm cột + select "Tỉnh/thành (bản đồ)" lấy từ `vietnam-provinces-2025.json`; khu vực chưa có mã ⇒ badge vàng "Chưa gắn tỉnh — điểm check-in sẽ không hiện trên bản đồ".
Test backend: tạo region có mã ⇒ `all-checkpoints` trả `provinceCode`; mã sai định dạng ⇒ 400.

## 4. Generator dữ liệu bản đồ — `frontend/scripts/gen-vn-maps.mjs` (THAY `gen-vn-map.mjs`)
Chạy tay: `cd frontend && node scripts/gen-vn-maps.mjs` ⇒ ghi `src/data/vnMap34.json` (Hộ chiếu) và `src/components/journey/vnMapData.ts` (trang chủ — V22 dùng). Commit cả file sinh ra (không chạy lúc build).
Dùng package có sẵn: `d3-geo`, `topojson-client`. KHÔNG thêm package.
```js
import fs from 'fs';
import * as topo from 'topojson-client';
import { geoMercator, geoPath, geoBounds } from 'd3-geo';

const read = (p) => JSON.parse(fs.readFileSync(new URL(p, import.meta.url), 'utf8'));
const provincesGeo = read('../public/data/vietnam-merged.geojson');
const meta = read('../src/data/vietnam-provinces-2025.json').provinces;
const topoVN = read('../public/data/vietnam-topo.json');

// Quần đảo — toạ độ gần đúng các đảo/đá chính (độ chính xác ~0.05°, đủ cho tỉ lệ bản đồ toàn quốc)
const HOANG_SA = [[112.33,16.83],[112.27,16.98],[112.73,16.67],[111.60,16.53],[111.71,16.45],[111.74,16.46],[111.20,15.78],[111.75,16.06],[112.10,16.97],[111.50,16.45]];
const TRUONG_SA = [[111.92,8.64],[114.33,11.43],[114.36,10.18],[114.33,9.88],[114.48,10.38],[112.92,7.89],[113.30,8.10],[113.69,8.96],[114.36,10.38],[114.10,11.05],[115.28,10.18],[116.60,10.80],[114.65,9.30],[112.89,9.28]];

// Khung: đất liền + 2 quần đảo + lề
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

// Tham số phép chiếu để client đặt ghim đúng chỗ (d3 geoMercator().scale(s).translate(t))
const projection = { scale: proj.scale(), translate: proj.translate().map((n) => Math.round(n * 1000) / 1000) };

fs.writeFileSync(new URL('../src/data/vnMap34.json', import.meta.url),
  JSON.stringify({ viewBox: `0 0 ${W} ${H}`, projection, provinces, islands, seaLabel }));
console.log('vnMap34.json', provinces.length, 'provinces');
// V22: phần ghi vnMapData.ts cho trang chủ (đường viền quốc gia từ topoVN bằng topo.merge) đặt ở đây — xem TASK-V22.
```
Kiểm sau khi chạy: kích thước `vnMap34.json` < 200 KB (lớn hơn ⇒ đổi `digits(1)` thành `digits(0)` và ghi lại); mở file thấy đủ 34 `id`.
Mở thử: tạo tạm `/tmp/preview.html` vẽ các `d` để nhìn bằng mắt (không commit) HOẶC xem qua trang `/style-guide` (V19) — chụp màn hình vào báo cáo.

## 5. Component `PassportMap` (`frontend/src/components/passport/PassportMap.tsx`, TẠO)
Props:
```ts
interface PassportMapProps {
  checkpoints: Array<{ id: string; name: string; nameVi?: string | null; latitude: number; longitude: number; isVisited: boolean; provinceCode: string | null }>;
  selectedProvinceId: string | null;
  onSelectProvince: (provinceId: string | null) => void;
  onSelectCheckpoint: (checkpointId: string) => void;
}
```
- Import tĩnh `vnMap34.json`; tạo phép chiếu ghim: `geoMercator().scale(p.scale).translate(p.translate)` (chỉ dùng để chiếu điểm).
- SVG `viewBox` từ data, `role="img"` + `aria-labelledby` tiêu đề ẩn; bọc `TransformWrapper` (react-zoom-pan-pinch có sẵn) `minScale 1`, `maxScale 12`, `limitToBounds`, `doubleClick` bật, `wheel.step 0.08`; nút +/−/về mặc định (`.neu-raised` tròn 44 px) góc phải dưới.
- Lớp vẽ theo thứ tự: biển (rect nền `#EAF2F1` 0.6) → tỉnh → viền tỉnh đang chọn (vẽ lại path đó lên trên) → quần đảo → nhãn biển → ghim → nhãn tỉnh.
- Màu tỉnh (CSS var để đổi được): mặc định `#F3EADF` stroke `#FFFFFF` 0.8; có điểm `#F4C4D6`; đã ghé `rgba(184,58,114,0.72)`; đang chọn stroke `#B83A72` 2 px (`vector-effect: non-scaling-stroke` cho mọi stroke).
- Tỉnh có điểm: `tabIndex={0}`, `role="button"`, `aria-label` = `format(t.passport.provinceAria, { name, visited, total })`, Enter/Space chọn; tỉnh không có điểm: không focus được, `pointer-events` vẫn cho hover nhưng không mở panel.
- Bấm tỉnh có điểm ⇒ `onSelectProvince(id)` + phóng vào `bbox` (tính scale = min(W/bw, H/bh)·0.8, giới hạn 8; dùng `setTransform` của ref).
- Quần đảo: mỗi điểm là hình thoi nhỏ 4 px màu `#B83A72` 0.8; nhãn `font-body text-[13px] fill-chu-phu` có `paint-order: stroke; stroke: #fff; stroke-width: 3px`. Không bao giờ ẩn quần đảo/nhãn ở bất kỳ mức zoom nào.
- Ghim: vòng tròn r=6 (đã ghé: `#B83A72` + dấu ✓ trắng; chưa ghé: trắng viền `#B83A72`); kích thước ghim giữ nguyên khi zoom (chia theo `scale` hiện tại); bấm ⇒ `onSelectCheckpoint`; tooltip tên theo ngôn ngữ (`nameVi` khi VI).
- Nhãn tỉnh: chỉ hiện khi `scale ≥ 2.5` HOẶC tỉnh có điểm; tên `displayProvinceName` (giữ hàm cũ: bỏ "TP." ở bản EN — chuyển hàm sang file này) ; cỡ chữ chia theo scale.
- Chú thích (legend) dưới bản đồ: 4 ô màu + nhãn i18n.
- `prefers-reduced-motion`: tắt animation phóng.

## 6. Màn Hộ chiếu (`PassportView.tsx` — làm lại phần giao diện; giữ logic gọi API/V18)
- Tách: `components/passport/PassportHeader.tsx` (cấp, XP `XpProgressBar`, số tem, số tỉnh đã ghé / 34 — dùng `provinceCode` của checkpoint đã ghé), `PassportMap`, `CheckpointList.tsx` (chế độ danh sách: nhóm theo tỉnh, mỗi điểm 1 dòng với trạng thái + nút check-in), `RegionPanel` (giữ file, đổi style sang `.glass-strong`, nhận province theo kiểu mới).
- Bố cục ≥ lg: bản đồ `GlassCard` chiếm 2/3 trái, panel/ danh sách tem 1/3 phải. Mobile: header → `SegmentedControl` "Bản đồ | Danh sách" → nội dung; `RegionPanel` là bottom sheet.
- Tên điểm hiển thị theo ngôn ngữ (`nameVi` có từ V24/P10 — chưa có thì dùng `name`).
- Mọi chữ qua i18n (nhóm `passport` — gom các key cũ `passportView`, `passportUi` còn dùng vào đây; xoá key không dùng).
- Xoá: `src/components/VietnamMap.tsx`, `src/data/simplemaps-vietnam.json`, `frontend/scripts/gen-vn-map.mjs`; grep import để chắc không còn ai dùng.

## 7. Test
- `PassportMap.test.tsx`: render 34 `path[data-province]`; có text "Hoàng Sa" (VI) / "Hoang Sa" (EN) và "Trường Sa"/"Truong Sa"; checkpoint `provinceCode='HN', isVisited=true` ⇒ path HN có `data-state="visited"`; tỉnh có điểm focus được bằng Tab, Enter gọi `onSelectProvince('HN')`; tỉnh không điểm không có `tabindex`.
- `vnMap34.test.ts`: file có đúng 34 tỉnh, mọi `id` thuộc `vietnam-provinces-2025.json`, có `islands.hoangSa.points.length ≥ 8`, `islands.truongSa.points.length ≥ 10`, chiếu thử toạ độ Hồ Gươm (105.8542, 21.0285) rơi vào `bbox` của HN.
- Jest có thể không chạy được `react-zoom-pan-pinch` trong jsdom ⇒ mock module đó (`jest.mock('react-zoom-pan-pinch', …)` render children).

## 8. Kiểm chứng
| Thao tác | Mong đợi |
|---|---|
| `node scripts/gen-vn-maps.mjs` | in "34 provinces"; file < 200 KB |
| backend build/test; frontend tsc/lint/test/build | PASS |
| `/?screen=passport` 375 px & 1280 px | bản đồ đủ 34 tỉnh, thấy rõ 2 quần đảo + nhãn, ghim Hà Nội đúng chỗ (Hồ Gươm nằm trong HN), zoom/kéo mượt, nút +/− dùng được |
| Bấm Hà Nội | phóng vào, panel liệt kê điểm, check-in hoạt động như V18 |
| Bàn phím: Tab tới Hà Nội, Enter | mở panel |
| "Danh sách" | đủ điểm nhóm theo tỉnh |
| `grep -rn "simplemaps\|VietnamMap" frontend/src` | rỗng |

## 9. Commit
`feat(passport): V21 bản đồ 34 tỉnh/thành có Hoàng Sa, Trường Sa, gắn điểm theo mã tỉnh, làm lại màn Hộ chiếu`

## 10. Bẫy thường gặp
- GeoJSON có thể có winding ngược khiến d3 vẽ "phủ cả thế giới": nếu `path.bounds` của 1 tỉnh ≈ cả khung ⇒ đảo chiều vòng (`ring.reverse()`) cho feature đó trong generator, ghi vào báo cáo.
- Không dùng `Math.random`/thời gian trong generator (kết quả phải ổn định giữa các lần chạy).
- Không tính `geoPath` lúc render (đã sinh sẵn) — chỉ chiếu điểm ghim.
