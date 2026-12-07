'use client';

import { forwardRef, useId } from 'react';
import { STAGE_H, STAGE_W, bandPath, ridgePath, scenesFor } from './journeyScenes';
import { Birds, Mist, NightContext, PropsBehindWater, PropsFront, PropsOnWater } from './JourneyProps';
import { useTheme } from '../../context/ThemeContext';

/**
 * Sân khấu phong cảnh SVG. Vẽ tĩnh đúng cảnh `scene`; khi hoạt hình, GSAP lấy các lớp
 * qua data-l / data-prop và biến đổi trực tiếp (React không vẽ lại).
 * `idPrefix` giữ các id gradient không trùng khi có nhiều sân khấu trên trang
 * (thẻ điểm đến, bản tĩnh khi giảm chuyển động).
 */
export interface LandscapeProps {
  scene?: number;
  className?: string;
  /** Vẽ đèn lồng/cửa sổ ở trạng thái đã thắp (dùng cho bản tĩnh). */
  lit?: boolean;
  /** Cắt khung: 'slice' lấp đầy khung (mặc định), 'meet' hiện đủ. */
  fit?: 'slice' | 'meet';
  align?: string;
  title?: string;
  /** Bản đêm (trăng, sao, đèn thắp). Mặc định theo chế độ sáng/tối của site. */
  night?: boolean;
}

export const Landscape = forwardRef<SVGSVGElement, LandscapeProps>(function Landscape(
  { scene = 0, className = '', lit = false, fit = 'slice', align = 'xMidYMax', title, night: nightProp },
  ref,
) {
  const siteDark = useTheme().theme === 'dark';
  const night = nightProp ?? siteDark;
  const s = scenesFor(night)[scene];
  const uid = useId().replace(/:/g, '');
  const sky = `jn-sky-${uid}`;
  const sunGlow = `jn-sun-${uid}`;
  const water = `jn-water-${uid}`;

  return (
    <svg
      ref={ref}
      viewBox={`0 0 ${STAGE_W} ${STAGE_H}`}
      preserveAspectRatio={`${align} ${fit}`}
      className={`${className} ${lit || night ? 'jn-lit' : ''}`}
      role={title ? 'img' : undefined}
      aria-label={title}
      aria-hidden={title ? undefined : true}
      focusable="false"
    >
      <defs>
        <linearGradient id={sky} x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" stopColor={s.sky[0]} data-l="skyTop" />
          <stop offset="0.72" stopColor={s.sky[1]} data-l="skyBottom" />
        </linearGradient>
        <radialGradient id={sunGlow}>
          <stop offset="0" stopColor={night ? '#E9E6F2' : '#FFF3CF'} stopOpacity={night ? 0.5 : 0.9} />
          <stop offset="1" stopColor={night ? '#E9E6F2' : '#FFF3CF'} stopOpacity="0" />
        </radialGradient>
        <linearGradient id={water} x1="0" y1="0" x2="0" y2="1">
          <stop offset="0" stopColor="#FFFFFF" stopOpacity="0.28" />
          <stop offset="0.35" stopColor="#FFFFFF" stopOpacity="0" />
        </linearGradient>
        {/* id dùng chung cho vật thể — trùng giữa các sân khấu cũng không sao vì nội dung giống nhau */}
        <radialGradient id="jn-lantern-glow">
          <stop offset="0" stopColor="#FFD58A" stopOpacity="0.75" />
          <stop offset="1" stopColor="#FFB45A" stopOpacity="0" />
        </radialGradient>
        <radialGradient id="jn-mist">
          <stop offset="0" stopColor={night ? '#9AA4C4' : '#FFFBEF'} stopOpacity="0.85" />
          <stop offset="1" stopColor={night ? '#9AA4C4' : '#FFFBEF'} stopOpacity="0" />
        </radialGradient>
        <clipPath id={`jn-reveal-${uid}`}>
          <rect x="-100" y="0" width="1800" height="1000" data-l="revealRect" />
        </clipPath>
      </defs>

      <NightContext.Provider value={night}>

      <rect x="-100" y="-50" width="1800" height="1050" fill={`url(#${sky})`} />
      {night ? <Stars /> : null}

      <g data-l="sun">
        <circle cx={s.sun.cx} cy={s.sun.cy} r={s.sun.r * 2.4} fill={`url(#${sunGlow})`} opacity={s.sun.opacity * 0.7} data-l="sunGlow" />
        <circle cx={s.sun.cx} cy={s.sun.cy} r={s.sun.r} fill={s.sun.fill} opacity={s.sun.opacity} data-l="sunDisc" />
        <circle cx={s.sun.cx} cy={s.sun.cy} r={s.sun.r + 16} fill="none" stroke={night ? '#C8C2A8' : '#C9A64E'} strokeWidth={1} opacity={night ? 0.3 : 0.5} data-l="sunRing" />
      </g>

      <g style={night ? { display: 'none' } : undefined}>
        <Birds />
      </g>

      <g clipPath={`url(#jn-reveal-${uid})`} data-l="mountains">
        <path d={ridgePath(s.far.ys)} fill={s.far.fill} data-l="far" />
        <Mist scene={scene} />
        <path d={ridgePath(s.mid.ys)} fill={s.mid.fill} data-l="mid" />
      </g>

      <PropsBehindWater scene={scene} />

      <g data-l="waterGroup">
        <path d={bandPath(s.water.top, s.water.bottom)} fill={s.water.fill} data-l="water" />
        <path d={bandPath(s.water.top, s.water.bottom)} fill={`url(#${water})`} data-l="waterSheen" />
      </g>

      <PropsOnWater scene={scene} />

      <path d={ridgePath(s.near.ys)} fill={s.near.fill} data-l="near" />

      <PropsFront scene={scene} />
      <Mist scene={scene} front />
      </NightContext.Provider>
    </svg>
  );
});

export default Landscape;

/** Sao trên trời đêm (chỉ nửa trên sân khấu), vị trí cố định để SSR và trình duyệt khớp nhau. */
const STAR_POS: [number, number, number, number][] = Array.from({ length: 80 }, (_, i) => {
  const rnd = (k: number) => ((Math.sin(i * 12.9898 + k * 78.233) * 43758.5453) % 1 + 1) % 1;
  return [Math.round(-100 + rnd(1) * 1800), Math.round(rnd(2) * 430), Number((0.8 + rnd(3) * 1.8).toFixed(1)), Number((rnd(4) * 5).toFixed(1))];
});

function Stars() {
  return (
    <g fill="#F6F1E4" aria-hidden="true">
      {STAR_POS.map(([x, y, r, d], i) => (
        <circle key={i} cx={x} cy={y} r={r} className="night-star" style={{ animationDelay: `${d}s` }} />
      ))}
    </g>
  );
}
