import { layoutLabels, fitViewBox, type Box } from '../placeLabelLayout';

const overlap = (a: Box, b: Box) => a.x < b.x + b.w && b.x < a.x + a.w && a.y < b.y + b.h && b.y < a.y + a.h;

describe('layoutLabels', () => {
  // Cụm dày như Hà Nội / Hạ Long / Ninh Bình và Đà Nẵng / Hội An trên viewBox 1000×1100.
  const sample = [
    { id: 'van-mieu', x: 300, y: 205, text: 'Temple of Literature' },
    { id: 'hoan-kiem', x: 304, y: 203, text: 'Hoan Kiem Lake' },
    { id: 'ha-long', x: 420, y: 190, text: 'Ha Long Bay' },
    { id: 'trang-an', x: 295, y: 260, text: 'Trang An' },
    { id: 'da-nang', x: 590, y: 520, text: 'Marble Mountains' },
    { id: 'hoi-an', x: 598, y: 535, text: 'Hoi An Ancient Town' },
  ];
  const bounds = { x: 0, y: 0, w: 1000, h: 1100 };

  it('không 2 nhãn hiển thị nào giao nhau, mọi nhãn trong khung', () => {
    const placed = layoutLabels(sample, 14, bounds);
    expect(placed.length).toBeGreaterThan(0);
    for (const [i, a] of placed.entries()) {
      expect(a.box.x).toBeGreaterThanOrEqual(0);
      expect(a.box.x + a.box.w).toBeLessThanOrEqual(1000);
      for (const b of placed.slice(i + 1)) expect(overlap(a.box, b.box)).toBe(false);
    }
  });

  it('ghim quá sát nhau ⇒ ẩn bớt nhãn thay vì đè', () => {
    const placed = layoutLabels(sample, 40, bounds);
    expect(placed.length).toBeLessThan(sample.length);
  });

  it('tránh vùng cấm (nhãn chủ quyền)', () => {
    const block = { x: 610, y: 480, w: 300, h: 40 };
    const placed = layoutLabels([{ id: 'a', x: 600, y: 500, text: 'Some place' }], 14, bounds, 11, [block]);
    for (const l of placed) expect(overlap(l.box, block)).toBe(false);
  });

  it('ghim sát mép phải ⇒ nhãn lật sang trái', () => {
    const [l] = layoutLabels([{ id: 'a', x: 990, y: 500, text: 'Edge place' }], 14, bounds);
    expect(l.anchor).toBe('end');
  });
});

describe('fitViewBox', () => {
  it('giữ đúng tỉ lệ khung và chứa trọn bbox + lề', () => {
    const vb = fitViewBox([100, 200, 200, 260], 16 / 9);
    expect(vb.w / vb.h).toBeCloseTo(16 / 9, 5);
    expect(vb.x).toBeLessThanOrEqual(100 - 15);
    expect(vb.x + vb.w).toBeGreaterThanOrEqual(200 + 15);
    expect(vb.y).toBeLessThanOrEqual(200);
    expect(vb.y + vb.h).toBeGreaterThanOrEqual(260);
  });

  it('chừa phần phải cho panel: bbox nằm trong 60% bên trái', () => {
    const vb = fitViewBox([100, 100, 300, 400], 1.5, 0.15, 0.4);
    expect(vb.w / vb.h).toBeCloseTo(1.5, 5);
    expect(vb.x + vb.w * 0.6).toBeGreaterThanOrEqual(300);
    expect(vb.x).toBeLessThanOrEqual(100);
  });

  it('chừa phần dưới cho bottom sheet: bbox nằm trong 45% phía trên', () => {
    const vb = fitViewBox([100, 100, 300, 400], 0.8, 0.15, 0, 0.55);
    expect(vb.w / vb.h).toBeCloseTo(0.8, 5);
    expect(vb.y).toBeLessThanOrEqual(100);
    expect(vb.y + vb.h * 0.45).toBeGreaterThanOrEqual(400);
  });
});
