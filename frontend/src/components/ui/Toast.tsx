'use client';

import { useEffect } from 'react';
import { CheckCircle, X } from 'lucide-react';

interface ToastProps {
  message: string | null;
  onDismiss: () => void;
  /** Auto-dismiss timeout (default 4000 ms). Set 0 to disable. */
  timeoutMs?: number;
}

/** V23: glass-strong, góc dưới phải (desktop) / dưới giữa (mobile), aria-live. */
export function Toast({ message, onDismiss, timeoutMs = 4000 }: ToastProps) {
  useEffect(() => {
    if (!message || timeoutMs <= 0) return;
    const id = setTimeout(onDismiss, timeoutMs);
    return () => clearTimeout(id);
  }, [message, timeoutMs, onDismiss]);

  if (!message) return null;

  return (
    <div
      role="status"
      aria-live="polite"
      className="fixed bottom-6 left-1/2 -translate-x-1/2 md:left-auto md:right-6 md:translate-x-0 z-40 px-4 py-3 rounded-2xl shadow-2xl flex items-center gap-2 max-w-sm glass-strong text-muc animate-bounce"
    >
      <CheckCircle className="w-5 h-5 text-hong-sen flex-shrink-0" aria-hidden="true" />
      <span className="text-sm font-semibold leading-snug">{message}</span>
      <button
        type="button"
        onClick={onDismiss}
        className="ml-2 text-chu-phu hover:text-muc"
        aria-label="Đóng thông báo"
      >
        <X className="w-4 h-4" aria-hidden="true" />
      </button>
    </div>
  );
}