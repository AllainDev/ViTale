// V3-12 — đặt nhãn điểm đến không đè nhau + tính viewBox khi zoom (hàm thuần, có test).

export interface LabelInput { id: string; x: number; y: number; text: string }
export interface Box { x: number; y: number; w: number; h: number }
export interface PlacedLabel { id: string; x: number; y: number; anchor: 'start' | 'end' | 'middle'; box: Box }

const intersects = (a: Box, b: Box) => a.x < b.x + b.w && b.x < a.x + a.w && a.y < b.y + b.h && b.y < a.y + a.h;

/**
 * Thử 4 vị trí (phải, trái, trên, dưới) quanh ghim; chọn vị trí đầu tiên không giao nhãn/ghim đã đặt
 * và nằm trong khung `bounds`. Không còn chỗ ⇒ bỏ nhãn (ghim vẫn hiện, hover mới thấy tên).
 * `fontSize`/`gap` tính theo đơn vị viewBox hiện tại. Bề rộng chữ ước lượng 0.6 × fontSize / ký tự, hộp nhãn có lề
 * 0.25 × fontSize. `obstacles`: vùng cấm (nhãn Hoàng Sa, Trường Sa, Biển Đông…).
 */
export function layoutLabels(
  items: LabelInput[], fontSize: number, bounds: Box, gap = fontSize * 0.8, obstacles: Box[] = [],
): PlacedLabel[] {
  const placed: PlacedLabel[] = [];
  const pinBoxes: Box[] = items.map((p) => ({ x: p.x - gap / 2, y: p.y - gap / 2, w: gap, h: gap }));
  const fits = (b: Box) =>
    b.x >= bounds.x && b.y >= bounds.y && b.x + b.w <= bounds.x + bounds.w && b.y + b.h <= bounds.y + bounds.h
    && !placed.some((l) => intersects(l.box, b)) && !pinBoxes.some((p) => intersects(p, b))
    && !obstacles.some((o) => intersects(o, b));

  for (const p of items) {
    const pad = fontSize * 0.25;
    const w = p.text.length * fontSize * 0.6 + pad;
    const h = fontSize * 1.2 + pad;
    const candidates: PlacedLabel[] = [
      { id: p.id, x: p.x + gap, y: p.y + fontSize * 0.35, anchor: 'start', box: { x: p.x + gap, y: p.y - h / 2, w, h } },
      { id: p.id, x: p.x - gap, y: p.y + fontSize * 0.35, anchor: 'end', box: { x: p.x - gap - w, y: p.y - h / 2, w, h } },
      { id: p.id, x: p.x, y: p.y - gap, anchor: 'middle', box: { x: p.x - w / 2, y: p.y - gap - h, w, h } },
      { id: p.id, x: p.x, y: p.y + gap + fontSize, anchor: 'middle', box: { x: p.x - w / 2, y: p.y + gap, w, h } },
    ];
    const ok = candidates.find((c) => fits(c.box));
    if (ok) placed.push(ok);
  }
  return placed;
}

/**
 * viewBox ôm `bbox` (+ `pad` mỗi phía, tỉ lệ theo cạnh dài) với tỉ lệ khung `aspect` = rộng/cao.
 * `reserveRight` / `reserveBottom` (0–1): phần bị popup che (panel phải trên desktop, bottom sheet trên mobile)
 * ⇒ tỉnh nằm gọn trong phần còn lại.
 */
export function fitViewBox(
  bbox: [number, number, number, number], aspect: number, pad = 0.15, reserveRight = 0, reserveBottom = 0,
): Box {
  const [x0, y0, x1, y1] = bbox;
  const bw = x1 - x0, bh = y1 - y0;
  const m = Math.max(bw, bh) * pad;
  let w = bw + 2 * m, h = bh + 2 * m;
  const visibleAspect = (aspect * (1 - reserveRight)) / (1 - reserveBottom);
  if (w / h > visibleAspect) h = w / visibleAspect; else w = h * visibleAspect;
  const cx = (x0 + x1) / 2, cy = (y0 + y1) / 2;
  return { x: cx - w / 2, y: cy - h / 2, w: w / (1 - reserveRight), h: h / (1 - reserveBottom) };
}
