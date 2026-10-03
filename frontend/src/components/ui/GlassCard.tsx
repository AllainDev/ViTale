'use client';

import { type HTMLAttributes } from 'react';

/** V19: thẻ kính mờ (glassmorphism) — đặt nền trong suốt + blur + viền sáng. */
export function GlassCard({ strong, className, ...rest }: HTMLAttributes<HTMLDivElement> & { strong?: boolean }) {
  return <div {...rest} className={`rounded-2xl ${strong ? 'glass-card-strong' : 'glass-card'} ${className ?? ''}`} />;
}