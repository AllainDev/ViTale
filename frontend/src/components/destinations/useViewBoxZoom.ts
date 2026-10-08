'use client';

import { useCallback, useEffect, useRef, useState } from 'react';
import type { Box } from './placeLabelLayout';

const ease = (t: number) => 1 - Math.pow(1 - t, 3);

/**
 * V3-12: nội suy `viewBox` của <svg> bằng requestAnimationFrame (ghi thẳng thuộc tính, không render React
 * mỗi khung). Xong mới cập nhật state `box` ⇒ nhãn tính lại 1 lần sau mỗi lần zoom.
 */
export function useViewBoxZoom(initial: Box, durationMs = 450) {
  const svgRef = useRef<SVGSVGElement>(null);
  const current = useRef<Box>(initial);
  const frame = useRef(0);
  const [box, setBox] = useState<Box>(initial);

  const apply = (b: Box) => svgRef.current?.setAttribute('viewBox', `${b.x} ${b.y} ${b.w} ${b.h}`);

  const zoomTo = useCallback((target: Box, instant = false) => {
    cancelAnimationFrame(frame.current);
    const from = { ...current.current };
    if (instant || durationMs <= 0) {
      current.current = target;
      apply(target);
      setBox(target);
      return;
    }
    const start = performance.now();
    const step = (now: number) => {
      const t = Math.min(1, (now - start) / durationMs);
      const k = ease(t);
      const b = {
        x: from.x + (target.x - from.x) * k, y: from.y + (target.y - from.y) * k,
        w: from.w + (target.w - from.w) * k, h: from.h + (target.h - from.h) * k,
      };
      current.current = b;
      apply(b);
      if (t < 1) frame.current = requestAnimationFrame(step);
      else setBox(target);
    };
    frame.current = requestAnimationFrame(step);
  }, [durationMs]);

  useEffect(() => () => cancelAnimationFrame(frame.current), []);

  return { svgRef, box, zoomTo };
}
