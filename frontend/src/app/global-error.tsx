'use client';

import { useEffect } from 'react';
import { reportClientError } from '../lib/clientLog';

/**
 * Root-level error boundary trong Next.js — thay cả root layout nên KHÔNG có provider/context.
 * Đọc ngôn ngữ từ localStorage (key `vitale_language`) — fallback EN.
 */
export default function GlobalError({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  useEffect(() => {
    reportClientError({
      message: error.message,
      stack: error.stack,
      traceId: error.digest,
      level: 'error',
    });
  }, [error]);

  // Đọc ngôn ngữ an toàn (try/catch — localStorage có thể tắt).
  let lang: 'vi' | 'en' = 'en';
  try {
    if (typeof window !== 'undefined' && window.localStorage.getItem('vitale_language') === 'vi') {
      lang = 'vi';
    }
  } catch { /* ignore */ }

  const t = lang === 'vi'
    ? {
        crashTitle: 'Trang gặp sự cố',
        generic: 'Có lỗi xảy ra. Vui lòng thử lại.',
        tryAgain: 'Thử lại',
        backHome: 'Về trang chủ',
        withTrace: 'Mã tra cứu: {code}',
      }
    : {
        crashTitle: 'This page ran into a problem',
        generic: 'Something went wrong. Please try again.',
        tryAgain: 'Try again',
        backHome: 'Back to home',
        withTrace: 'Reference: {code}',
      };

  const code = error.digest ? error.digest.slice(0, 8).toUpperCase() : undefined;

  return (
    <html lang={lang}>
      <body style={{
        margin: 0,
        padding: 0,
        minHeight: '100vh',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        background: '#F5F3EF',
        color: '#2B2723',
        fontFamily: 'system-ui, sans-serif',
      }}>
        <div style={{ maxWidth: 480, padding: '2rem', textAlign: 'center' }}>
          <div style={{ fontSize: '3rem', marginBottom: '1rem' }}>⚠️</div>
          <h1 style={{ margin: '0 0 0.75rem', fontSize: '1.5rem' }}>{t.crashTitle}</h1>
          <p style={{ margin: '0 0 0.5rem', color: '#5b554b' }}>{t.generic}</p>
          {code && <p style={{ margin: '0 0 1.5rem', fontSize: '0.875rem', color: '#7a7369' }}>{t.withTrace.replace('{code}', code)}</p>}
          <div style={{ display: 'flex', gap: '0.75rem', justifyContent: 'center', flexWrap: 'wrap' }}>
            <button
              onClick={() => reset()}
              style={{
                background: '#B83A72',
                color: 'white',
                border: 'none',
                borderRadius: 9999,
                padding: '0.625rem 1.5rem',
                fontSize: '0.95rem',
                fontWeight: 600,
                cursor: 'pointer',
              }}
            >
              {t.tryAgain}
            </button>
            {/* eslint-disable-next-line @next/next/no-html-link-for-pages -- root error boundary, layout gốc đã hỏng */}
            <a
              href="/"
              style={{
                border: '1px solid #B83A72',
                color: '#B83A72',
                borderRadius: 9999,
                padding: '0.5rem 1.5rem',
                fontSize: '0.95rem',
                fontWeight: 600,
                textDecoration: 'none',
              }}
            >
              {t.backHome}
            </a>
          </div>
        </div>
      </body>
    </html>
  );
}