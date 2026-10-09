/**
 * V3-15 — nét vẽ nón quai thao + bóng Nàng Tấm, tự vẽ bằng stroke-dashoffset (class `.vt-draw` trong globals.css).
 * Thay cho vòng quay chung chung ở mọi màn chờ. Trang trí thuần — luôn aria-hidden.
 */
const HAT = [
  'M12 50 Q60 26 108 50',          // mặt nón
  'M12 50 Q60 60 108 50',          // vành nón
  'M44 42 Q60 34 76 42',           // chóp nón
  'M30 54 Q60 94 90 54',           // quai thao buông dưới cằm
];
const GIRL = [
  'M49 56 Q48 75 60 78 Q72 75 71 56', // khuôn mặt
  'M55 79 L55 85 Q36 89 28 114',      // vai trái áo tứ thân
  'M65 79 L65 85 Q84 89 92 114',      // vai phải
  'M55 85 Q60 92 65 85',              // cổ áo
];

export function HatMark({ size = 96, className = '' }: { size?: number; className?: string }) {
  return (
    <svg viewBox="0 0 120 120" width={size} height={size} fill="none" strokeLinecap="round" strokeLinejoin="round"
      aria-hidden="true" className={`vt-draw ${className}`}>
      {HAT.map((d, i) => (
        <path key={d} d={d} pathLength={1} stroke="var(--color-vang-non, #C9A76D)" strokeWidth={2.2} style={{ animationDelay: `${i * 0.18}s` }} />
      ))}
      {GIRL.map((d, i) => (
        <path key={d} d={d} pathLength={1} stroke="var(--color-muc, #0f3a2c)" strokeWidth={1.6} style={{ animationDelay: `${0.7 + i * 0.18}s` }} />
      ))}
    </svg>
  );
}
