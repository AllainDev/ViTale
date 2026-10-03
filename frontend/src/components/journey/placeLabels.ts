/** V22: đặt nhãn điểm đến, mặc định bên phải, flip trái nếu sắp ra ngoài viewBox. */
export function placeLabels<P extends string>(
  points: Record<P, readonly [number, number]>,
  active: P | null,
  fontSize: number = 12.5,
  viewBoxW: number = 620,
  viewBoxH: number = 900,
): Array<{ key: P; x: number; y: number; anchor: 'start' | 'end'; fontSize: number }> {
  const approxWidth = (s: string) => s.length * fontSize * 0.55;
  const pad = 12;
  return (Object.keys(points) as P[]).map((key) => {
    const [x, y] = points[key] as unknown as [number, number];
    const on = key === active;
    const fs = on ? fontSize + 2.5 : fontSize;
    const w = approxWidth(key) * (on ? 1.1 : 1);
    const rightX = x + pad + w;
    const fitsRight = rightX <= viewBoxW - 8;
    return { key, x, y, anchor: fitsRight ? 'start' : 'end', fontSize: fs };
  });
}