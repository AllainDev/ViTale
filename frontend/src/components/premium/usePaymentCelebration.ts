'use client';

import { useCallback, useEffect, useState } from 'react';
import { getUnseen, markSeen, type OrderState } from '../../lib/payments';

export const UNSEEN_CHECKED_KEY = 'vitale:unseenChecked';

/**
 * V4-18 (mục 1.6): khách trả xong rồi đóng tab ⇒ lần sau mở site khi đã đăng nhập, chiếu hiệu ứng 1 lần.
 * Kiểm 1 lần mỗi phiên tab (sessionStorage); thấy đơn ⇒ ghi `seen` ngay; lỗi ⇒ im lặng.
 */
export function usePaymentCelebration(enabled: boolean) {
  const [order, setOrder] = useState<OrderState | null>(null);

  useEffect(() => {
    if (!enabled) return;
    try {
      if (sessionStorage.getItem(UNSEEN_CHECKED_KEY)) return;
      sessionStorage.setItem(UNSEEN_CHECKED_KEY, '1');
    } catch { /* private mode ⇒ vẫn kiểm */ }
    // Không huỷ khi unmount: StrictMode chạy effect 2 lần, lần 2 đã bị khoá phiên ở trên.
    getUnseen()
      .then((o) => {
        if (!o) return;
        setOrder(o);
        void markSeen(o.code).catch(() => {});
      })
      .catch(() => {});
  }, [enabled]);

  const dismiss = useCallback(() => setOrder(null), []);
  return { order, dismiss };
}
