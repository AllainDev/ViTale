import { DRUM } from './dongSonGeometry';

/**
 * DongSonDrum — mặt trống đồng Đông Sơn cách điệu (DESIGN-BRIEF mục 6).
 * Chỉ dùng làm hình mờ trang trí (opacity 0.07–0.16), tối đa 1 cái mỗi màn hình.
 * Màu lấy qua `currentColor` ⇒ truyền token bằng class, vd `text-vang-dat-dam` / `text-giay-do`.
 */
export interface DongSonDrumProps {
  size?: number;
  opacity?: number;
  className?: string;
}

export function DongSonDrum({ size = 520, opacity = 0.12, className = 'text-vang-dat-dam' }: DongSonDrumProps) {
  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 200 200"
      aria-hidden="true"
      focusable="false"
      className={className}
      style={{ opacity, pointerEvents: 'none' }}
    >
      <polygon points={DRUM.star} fill="currentColor" />
      <g fill="none" stroke="currentColor" strokeWidth={1.2}>
        {DRUM.rings.map((r) => (
          <circle key={r} cx={100} cy={100} r={r} />
        ))}
      </g>
      <g fill="currentColor">
        {DRUM.dots.map((d, i) => (
          <circle key={i} cx={d.cx} cy={d.cy} r={1.5} />
        ))}
      </g>
      <g stroke="currentColor" strokeWidth={1}>
        {DRUM.ticks.map((t, i) => (
          <line key={i} {...t} />
        ))}
      </g>
      <g stroke="currentColor" strokeWidth={1}>
        {DRUM.circles.map((c, i) => (
          <g key={i}>
            <circle cx={c.cx} cy={c.cy} r={5} fill="none" />
            <circle cx={c.cx} cy={c.cy} r={1.4} fill="currentColor" stroke="none" />
          </g>
        ))}
      </g>
      <g fill="currentColor">
        {DRUM.birdAngles.map((deg) => (
          <g key={deg} transform={`rotate(${deg} 100 100) translate(100 17)`}>
            <path d={DRUM.birdPath} />
          </g>
        ))}
      </g>
    </svg>
  );
}

export default DongSonDrum;
