'use client';

import { useEffect } from 'react';
import { reportClientError } from '../../lib/clientLog';

/**
 * Đăng ký `error` + `unhandledrejection` listener ở client, gửi log về POST /api/v1/client-logs.
 * Render `null`. Đặt trong `<body>` ở layout.tsx (ngoài Provider cũng OK).
 */
export default function ClientErrorReporter(): null {
  useEffect(() => {
    const onError = (event: ErrorEvent) => {
      reportClientError({
        message: event.message || 'window error',
        stack: event.error?.stack,
        level: 'error',
      });
    };
    const onRejection = (event: PromiseRejectionEvent) => {
      const reason = event.reason;
      const message = reason instanceof Error ? reason.message : String(reason);
      const stack = reason instanceof Error ? reason.stack : undefined;
      reportClientError({ message, stack, level: 'error' });
    };
    window.addEventListener('error', onError);
    window.addEventListener('unhandledrejection', onRejection);
    return () => {
      window.removeEventListener('error', onError);
      window.removeEventListener('unhandledrejection', onRejection);
    };
  }, []);
  return null;
}