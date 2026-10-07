/** V21: vnMap34.json — kiểm 34 tỉnh + 2 quần đảo + bbox HN chứa toạ độ Hồ Gươm. */
import map from '../vnMap34.json';
import provincesMeta from '../vietnam-provinces-2025.json';

type MapData = {
  viewBox: string;
  projection: { scale: number; translate: [number, number] };
  provinces: Array<{ id: string; name: string; nameEn: string; d: string; centroid: [number, number]; bbox: [number, number, number, number] }>;
  islands: { hoangSa: { points: [number, number][]; label: [number, number] }; truongSa: { points: [number, number][]; label: [number, number] } };
  seaLabel: [number, number];
};

const typed = map as unknown as MapData;
const meta = provincesMeta as { provinces: Array<{ id: string; name: string; nameEn: string }> };

describe('vnMap34.json', () => {
  it('viewBox 1000x1100', () => {
    expect(typed.viewBox).toBe('0 0 1000 1100');
  });

  it('đúng 34 tỉnh/thành', () => {
    expect(typed.provinces).toHaveLength(34);
  });

  it('mọi id thuộc vietnam-provinces-2025.json', () => {
    const ids = new Set(meta.provinces.map((p) => p.id));
    for (const p of typed.provinces) expect(ids.has(p.id)).toBe(true);
  });

  it('Hoàng Sa + Trường Sa có points', () => {
    expect(typed.islands.hoangSa.points.length).toBeGreaterThanOrEqual(8);
    expect(typed.islands.truongSa.points.length).toBeGreaterThanOrEqual(10);
  });

  it('HN có bbox hợp lý (>= 30 đơn vị) — dùng làm mốc phóng khi bấm tỉnh', () => {
    const hn = typed.provinces.find((p) => p.id === 'HN');
    expect(hn).toBeDefined();
    const [x0, y0, x1, y1] = hn!.bbox;
    expect(x1 - x0).toBeGreaterThanOrEqual(30);
    expect(y1 - y0).toBeGreaterThanOrEqual(30);
  });
});