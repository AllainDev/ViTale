/**
 * Hình học mặt trống đồng Đông Sơn (cách điệu) trên hệ toạ độ 200×200, tâm (100,100).
 * Dùng chung cho DongSonDrum (hình mờ) và ngôi sao thu nhỏ ở tâm HeritageStamp.
 */

const round1 = (n: number) => Math.round(n * 10) / 10;

/** Ngôi sao 14 cánh: điểm đỉnh ở bán kính `outer`, điểm lõm ở `inner`. */
export function starPoints(cx: number, cy: number, outer: number, inner: number, rays = 14): string {
  const pts: string[] = [];
  for (let i = 0; i < rays * 2; i++) {
    const r = i % 2 === 0 ? outer : inner;
    const a = (Math.PI * i) / rays - Math.PI / 2;
    pts.push(`${round1(cx + r * Math.cos(a))},${round1(cy + r * Math.sin(a))}`);
  }
  return pts.join(' ');
}

export const DRUM = {
  star: starPoints(100, 100, 24, 8),
  rings: [27, 38, 42, 52, 68, 72, 94],
  /** vòng chấm r=32.5, 30 chấm */
  dots: Array.from({ length: 30 }, (_, i) => {
    const a = (2 * Math.PI * i) / 30;
    return { cx: round1(100 + 32.5 * Math.cos(a)), cy: round1(100 + 32.5 * Math.sin(a)) };
  }),
  /** vòng vạch r 44→50, mỗi 5° */
  ticks: Array.from({ length: 72 }, (_, i) => {
    const a = (2 * Math.PI * i) / 72;
    const c = Math.cos(a);
    const s = Math.sin(a);
    return { x1: round1(100 + 44 * c), y1: round1(100 + 44 * s), x2: round1(100 + 50 * c), y2: round1(100 + 50 * s) };
  }),
  /** vòng tròn tiếp tuyến có chấm giữa, r=60, 20 vòng */
  circles: Array.from({ length: 20 }, (_, i) => {
    const a = (2 * Math.PI * i) / 20;
    return { cx: round1(100 + 60 * Math.cos(a)), cy: round1(100 + 60 * Math.sin(a)) };
  }),
  /** 10 chim Lạc cách điệu bay quanh vành ngoài (r≈83) */
  birdAngles: Array.from({ length: 10 }, (_, i) => i * 36),
  birdPath: 'M-12 1 Q-4 -1 2 -3 L10 -8 L6 -1 L14 1 L4 2 Q-4 4 -12 1 Z',
};
