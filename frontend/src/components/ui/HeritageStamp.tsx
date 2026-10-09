'use client';

import { useId } from 'react';
import { starPoints } from './dongSonGeometry';
import { stableHash, toSvgId } from './svgId';

/**
 * HeritageStamp — con dấu hộ chiếu của từng dân tộc (DESIGN-BRIEF mục 5).
 * Tròn, viền đôi, tên dân tộc chạy vòng (<textPath>), tâm là ngôi sao 14 cánh
 * của trống đồng. Màu đỏ son (`do-son`); trên nền nâu đất dùng tone="onDark" (`do-son-sang`).
 * Góc xoay −8°..+8° lấy từ hash của `label` (ổn định, không lệch hydration).
 * `collected=false` ⇒ mờ 0.25, nét đứt.
 * `animate` ⇒ "đóng dấu" (scale 1.15 → 1, 200ms) khi xuất hiện — chuyển động
 * đặc biệt duy nhất của site. `animateOnHover` ⇒ đóng lại khi hover thẻ cha có
 * class `stamp-press-hover`. Cả hai tự tắt khi prefers-reduced-motion.
 */
export interface HeritageStampProps {
  /** Tên dân tộc, giữ nguyên dấu: "H'Mông", "Ê Đê" */
  label: string;
  size?: number;
  collected?: boolean;
  animate?: boolean;
  animateOnHover?: boolean;
  tone?: 'onLight' | 'onDark';
  /** Có ⇒ con dấu là ảnh có nghĩa (role="img"); không ⇒ trang trí (aria-hidden). */
  ariaLabel?: string;
  className?: string;
  /** Góc xoay cố định (độ); bỏ trống ⇒ lấy từ hash của `label`. */
  rotation?: number;
}

const CENTER_STAR = starPoints(60, 60, 17, 6);
/** Vòng chữ bán kính 41 quanh tâm (60,60); chu vi ≈ 257.6 */
const TEXT_RING = 'M60,60 m-41,0 a41,41 0 1,1 82,0 a41,41 0 1,1 -82,0';
const TEXT_RING_LENGTH = 257;
const RING_CAPACITY = 34;

export function HeritageStamp({
  label,
  size = 96,
  collected = true,
  animate = false,
  animateOnHover = false,
  tone = 'onLight',
  ariaLabel,
  className = '',
  rotation: fixedRotation,
}: HeritageStampProps) {
  const rid = useId();
  const pathId = toSvgId(rid, 'stamp-ring');
  const filterId = toSvgId(rid, 'stamp-ink');

  const hash = stableHash(label);
  const rotation = fixedRotation ?? (hash % 17) - 8; // −8..+8 độ
  const seed = hash % 97;
  // Vòng chữ chứa ~34 ký tự; nhãn ngắn thì lặp lại để chữ không bị giãn thưa.
  const unit = `${label.normalize('NFC').toLocaleUpperCase('vi-VN')} • VITALE • `;
  const ringText = unit.repeat(Math.max(1, Math.round(RING_CAPACITY / unit.length)));
  const dash = collected ? undefined : '5 4';
  const colorClass = tone === 'onDark' ? 'text-do-son-sang' : 'text-do-son';
  const motion = animate ? 'stamp-press' : animateOnHover ? 'stamp-press-target' : '';

  const a11y = ariaLabel ? { role: 'img' as const, 'aria-label': ariaLabel } : { 'aria-hidden': true as const };

  return (
    <span
      className={`inline-block shrink-0 ${colorClass} ${className}`}
      style={{ width: size, height: size, transform: `rotate(${rotation}deg)`, opacity: collected ? 0.92 : 0.25 }}
      {...a11y}
    >
      <svg width={size} height={size} viewBox="0 0 120 120" focusable="false" className={motion} style={{ display: 'block', overflow: 'visible' }}>
        <defs>
          <path id={pathId} d={TEXT_RING} />
          {/* Mực loang nhẹ: làm gồ ghề mép nét bằng nhiễu, biên độ nhỏ */}
          <filter id={filterId} x="-10%" y="-10%" width="120%" height="120%">
            <feTurbulence type="fractalNoise" baseFrequency="0.8" numOctaves={2} seed={seed} result="noise" />
            <feDisplacementMap in="SourceGraphic" in2="noise" scale={1.6} xChannelSelector="R" yChannelSelector="G" />
          </filter>
        </defs>
        <g filter={`url(#${filterId})`} fill="none" stroke="currentColor">
          <circle cx={60} cy={60} r={57} strokeWidth={3} strokeDasharray={dash} />
          <circle cx={60} cy={60} r={51} strokeWidth={1.2} strokeDasharray={dash} />
          <circle cx={60} cy={60} r={29} strokeWidth={1.2} strokeDasharray={dash} />
          <text
            fill="currentColor"
            stroke="none"
            fontSize={10.5}
            fontWeight={700}
            style={{ fontFamily: 'var(--font-body), sans-serif' }}
          >
            <textPath href={`#${pathId}`} textLength={TEXT_RING_LENGTH} lengthAdjust="spacing">
              {ringText}
            </textPath>
          </text>
          <polygon
            points={CENTER_STAR}
            fill={collected ? 'currentColor' : 'none'}
            strokeWidth={collected ? 0 : 1}
            strokeDasharray={dash ? '2 2' : undefined}
          />
        </g>
      </svg>
    </span>
  );
}

export default HeritageStamp;
