'use client';

import { forwardRef, useEffect, useRef, useSyncExternalStore, type ButtonHTMLAttributes, type ReactNode } from 'react';
import { MorphIcon } from 'morphicons/react';
import { magneticButton } from './motion';

/* ─────────── Giảm chuyển động ─────────── */

const RM_QUERY = '(prefers-reduced-motion: reduce)';
function subscribeRM(cb: () => void) {
  const mq = window.matchMedia(RM_QUERY);
  mq.addEventListener('change', cb);
  return () => mq.removeEventListener('change', cb);
}
/** true khi người dùng bật "giảm chuyển động". Khi render ở server: false. */
export function usePrefersReducedMotion(): boolean {
  return useSyncExternalStore(
    subscribeRM,
    () => window.matchMedia(RM_QUERY).matches,
    () => false,
  );
}

/* ─────────── Nút từ tính ─────────── */

export interface MagneticButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  children: ReactNode;
  variant?: 'solid' | 'line';
  strength?: number;
}

/** CTA chính của trang chủ: viên thuốc hồng cánh sen (hoặc viền mực), nhích theo con trỏ trên desktop. */
export const MagneticButton = forwardRef<HTMLButtonElement, MagneticButtonProps>(function MagneticButton(
  { children, variant = 'solid', strength, className = '', type = 'button', ...rest },
  forwarded,
) {
  const ref = useRef<HTMLButtonElement>(null);
  useEffect(() => {
    if (!ref.current) return;
    return magneticButton(ref.current, strength);
  }, [strength]);
  const look =
    variant === 'solid'
      ? 'bg-hong-sen text-white hover:bg-[color-mix(in_srgb,var(--color-hong-sen),black_10%)]'
      : 'border border-muc/70 text-muc hover:bg-muc hover:text-kem';
  return (
    <button
      ref={(el) => {
        ref.current = el;
        if (typeof forwarded === 'function') forwarded(el);
        else if (forwarded) forwarded.current = el;
      }}
      type={type}
      className={`group inline-flex min-h-12 items-center justify-center gap-3 rounded-full px-7 text-[13px] font-bold uppercase tracking-[0.16em] transition-colors duration-300 ${look} ${className}`}
      {...rest}
    >
      {children}
    </button>
  );
});

/* ─────────── Icon morph (morphicons + dữ liệu lucide) ─────────── */

export { MorphIcon };
