'use client';

import { useCallback, useEffect, useRef, useState } from 'react';

const ACTIVITY_EVENTS = [
  'mousemove',
  'pointermove',
  'pointerdown',
  'touchstart',
  'click',
  'wheel',
  'keydown',
  'focusin',
] as const;

/**
 * V-32.9b — useIdleTimer hook.
 *
 * Trả về `{ isIdle, reset }`:
 *   <list type="bullet">
 *     <item><c>isIdle</c> true khi user không có activity nào trong vòng <c>timeoutMs</c> ms.</item>
 *     <item><c>reset</c> ép timer về 0 (vd. khi server sends message → coi như "active").</item>
 *   </list>
 *
 * <para>Activity events được lắng nghe trên <c>document</c> với <c>capture: true</c>
 * để bắt được mọi bubble target (kể cả textarea focus trong chat input).
 * Mỗi event reset timer; <c>setTimeout</c> fires 1 lần duy nhất khi đủ <c>timeoutMs</c>
 * im lặng.</para>
 *
 * <para>Cleanup trên unmount: remove listeners + clear timer. Không có memory leak.</para>
 */
export function useIdleTimer(timeoutMs: number): { isIdle: boolean; reset: () => void } {
  const [isIdle, setIsIdle] = useState(false);
  const timerRef = useRef<number | null>(null);
  const timeoutMsRef = useRef(timeoutMs);

  // Cập nhật ref nếu timeoutMs đổi — không cần re-register listeners.
  useEffect(() => {
    timeoutMsRef.current = timeoutMs;
  }, [timeoutMs]);

  const reset = useCallback(() => {
    setIsIdle(false);
    if (timerRef.current !== null) {
      window.clearTimeout(timerRef.current);
    }
    timerRef.current = window.setTimeout(() => {
      setIsIdle(true);
      timerRef.current = null;
    }, timeoutMsRef.current);
  }, []);

  useEffect(() => {
    function onActivity() {
      // Reset timer: clear + setTimeout mới.
      if (timerRef.current !== null) {
        window.clearTimeout(timerRef.current);
      }
      // Không set isIdle(false) nếu đang idle — caller có thể check khi event fired,
      // nhưng không cần flip nếu vẫn đang false. Tối ưu nhỏ.
      timerRef.current = window.setTimeout(() => {
        setIsIdle(true);
        timerRef.current = null;
      }, timeoutMsRef.current);
    }

    ACTIVITY_EVENTS.forEach((ev) =>
      document.addEventListener(ev, onActivity, { passive: true, capture: true }),
    );
    // Initial timer — starts countdown from mount.
    timerRef.current = window.setTimeout(() => {
      setIsIdle(true);
      timerRef.current = null;
    }, timeoutMsRef.current);

    return () => {
      ACTIVITY_EVENTS.forEach((ev) =>
        document.removeEventListener(ev, onActivity, { capture: true } as EventListenerOptions),
      );
      if (timerRef.current !== null) {
        window.clearTimeout(timerRef.current);
        timerRef.current = null;
      }
    };
  }, [reset]);

  return { isIdle, reset };
}
