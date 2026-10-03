/** V22: vnMapData — kiểm đủ 11 điểm, Trường Sa không bị cắt, placeLabels không đè. */
import { VN_POINTS, VN_OUTLINE, VN_ISLANDS, VN_SEA_LABEL } from '../vnMapData';
import { placeLabels } from '../placeLabels';

const PLACE_KEYS = ['sapa', 'ninhbinh', 'halong', 'hanoi', 'phongnha', 'hue', 'danang', 'hoian', 'hcmc', 'mekong', 'phuquoc'];

function inViewBox(p: readonly [number, number]): boolean {
  const [x, y] = p;
  return x >= 0 && x <= 620 && y >= 0 && y <= 900;
}

describe('vnMapData.ts', () => {
  it('VN_POINTS đủ 11 điểm, tất cả nằm trong viewBox', () => {
    expect(Object.keys(VN_POINTS)).toHaveLength(11);
    for (const k of PLACE_KEYS) {
      expect(VN_POINTS[k as keyof typeof VN_POINTS]).toBeDefined();
      expect(inViewBox(VN_POINTS[k as keyof typeof VN_POINTS])).toBe(true);
    }
  });

  it('VN_OUTLINE chứa ≥ 5 vòng M (đất liền + đảo ven bờ)', () => {
    const matches = VN_OUTLINE.match(/M/g) ?? [];
    expect(matches.length).toBeGreaterThanOrEqual(5);
  });

  it('VN_ISLANDS.truongsa có điểm ở phía đông không bị cắt', () => {
    const danangX = VN_POINTS.danang[0];
    const ts = VN_ISLANDS.truongsa;
    const east = ts.points.filter(([x]) => x > danangX + 50);
    expect(east.length).toBeGreaterThanOrEqual(5);
    // Mọi điểm Trường Sa phải trong viewBox.
    for (const p of ts.points) expect(inViewBox(p)).toBe(true);
  });

  it('VN_ISLANDS.hoangsa points trong viewBox', () => {
    for (const p of VN_ISLANDS.hoangsa.points) expect(inViewBox(p)).toBe(true);
  });

  it('VN_SEA_LABEL nằm trong viewBox', () => {
    expect(inViewBox(VN_SEA_LABEL)).toBe(true);
  });

  it('placeLabels không đặt nhãn nào ra ngoài viewBox', () => {
    const labels = placeLabels(VN_POINTS as unknown as Record<string, readonly [number, number]>, null, 12.5, 620, 900);
    // Mỗi nhãn có anchor; ước lượng mép phải của nhãn phải ≤ viewBoxW - 4.
    // (anchor='end' thì mép phải = x + pad + width, anchor='start' thì mép trái = x - pad - width.)
    for (const l of labels) {
      const w = l.key.length * l.fontSize * 0.55;
      const pad = 12;
      const rightEdge = l.anchor === 'start' ? l.x + pad + w : l.x + pad;
      const leftEdge = l.anchor === 'end' ? l.x - pad - w : l.x - pad;
      expect(rightEdge).toBeLessThanOrEqual(620);
      expect(leftEdge).toBeGreaterThanOrEqual(0);
    }
  });
});