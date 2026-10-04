'use client';

import { useCallback, useRef, useState } from 'react';

/** Toast nhỏ dùng chung cho trang admin (role="status" để trình đọc màn hình đọc). */
export function useAdminToast() {
  const [toast, setToast] = useState<{ text: string; ok: boolean } | null>(null);
  const timer = useRef<number | undefined>(undefined);
  const show = useCallback((text: string, ok = true) => {
    window.clearTimeout(timer.current);
    setToast({ text, ok });
    timer.current = window.setTimeout(() => setToast(null), 3500);
  }, []);
  const node = (
    <div role="status" aria-live="polite" className="pointer-events-none fixed right-4 top-4 z-[60]">
      {toast && (
        <div className={`rounded-lg px-4 py-2.5 text-sm font-medium text-white shadow-lg ${toast.ok ? 'bg-emerald-600' : 'bg-red-600'}`}>{toast.text}</div>
      )}
    </div>
  );
  return { show, node };
}
