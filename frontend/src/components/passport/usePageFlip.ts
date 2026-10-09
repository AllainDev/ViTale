'use client';

import { useCallback, useRef, useState } from 'react';

export interface Turning { from: number; to: number; dir: 1 | -1 }

/**
 * V3-13: trạng thái lật trang của cuốn hộ chiếu. `count` = số mặt (trang đôi trên desktop, trang đơn trên mobile).
 * Lật = đặt `turning` rồi cuốn sổ chạy animation và gọi `finish()`; giảm chuyển động ⇒ đổi trang ngay.
 * Kéo tay (pointer) quá 30% bề rộng ⇒ lật; kéo ít hơn ⇒ trả về.
 */
export function usePageFlip(count: number, reducedMotion: boolean) {
  const [index, setIndex] = useState(0);
  const [turning, setTurning] = useState<Turning | null>(null);
  const [dragDx, setDragDx] = useState(0);
  const start = useRef<{ x: number; y: number; w: number } | null>(null);
  const dragged = useRef(false);

  const safe = Math.min(index, Math.max(0, count - 1));

  const go = useCallback((dir: 1 | -1) => {
    if (turning) return;
    const to = safe + dir;
    if (to < 0 || to >= count) return;
    if (reducedMotion) setIndex(to);
    else setTurning({ from: safe, to, dir });
  }, [turning, safe, count, reducedMotion]);

  const finish = useCallback(() => {
    if (turning) setIndex(turning.to);
    setTurning(null);
  }, [turning]);

  const onKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'ArrowRight') { e.preventDefault(); go(1); }
    else if (e.key === 'ArrowLeft') { e.preventDefault(); go(-1); }
  };

  const onPointerDown = (e: React.PointerEvent<HTMLElement>) => {
    if (e.pointerType === 'mouse') return; // chuột dùng nút/phím, kéo chỉ cho cảm ứng
    start.current = { x: e.clientX, y: e.clientY, w: e.currentTarget.clientWidth };
    dragged.current = false;
  };
  const onPointerMove = (e: React.PointerEvent<HTMLElement>) => {
    const s = start.current;
    if (!s) return;
    const dx = e.clientX - s.x;
    if (!dragged.current && Math.abs(dx) > 10 && Math.abs(dx) > Math.abs(e.clientY - s.y)) dragged.current = true;
    if (dragged.current) setDragDx(dx);
  };
  const onPointerEnd = () => {
    const s = start.current;
    start.current = null;
    if (s && dragged.current && Math.abs(dragDx) > s.w * 0.3) go(dragDx < 0 ? 1 : -1);
    setDragDx(0);
  };
  /** Vừa kéo xong ⇒ nuốt cú click để không mở ô tỉnh ngoài ý muốn. */
  const onClickCapture = (e: React.MouseEvent) => {
    if (dragged.current) { e.stopPropagation(); e.preventDefault(); dragged.current = false; }
  };

  return {
    index: safe, turning, dragDx, go, finish,
    bind: { onKeyDown, onPointerDown, onPointerMove, onPointerUp: onPointerEnd, onPointerCancel: onPointerEnd, onClickCapture },
  };
}
