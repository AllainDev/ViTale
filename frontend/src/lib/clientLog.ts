import { API_BASE_URL } from './api';

const MAX_PER_PAGE = 10;
let sent = 0;
const seen = new Set<string>();

/** Gửi lỗi về server. Không bao giờ ném. Bỏ query + hash khỏi URL (hash /scan chứa mã QR). */
export function reportClientError(input: {
  message: string;
  stack?: string;
  traceId?: string;
  errorCode?: string;
  level?: 'error' | 'warning';
}): void {
  try {
    if (typeof window === 'undefined' || sent >= MAX_PER_PAGE) return;
    const key = `${input.message}|${input.stack?.slice(0, 200) ?? ''}`;
    if (seen.has(key)) return;
    seen.add(key);
    sent++;
    const body = JSON.stringify({
      level: input.level ?? 'error',
      message: input.message.slice(0, 2000),
      stack: input.stack?.slice(0, 8000),
      url: window.location.origin + window.location.pathname,
      traceId: input.traceId,
      errorCode: input.errorCode,
    });
    fetch(`${API_BASE_URL}/client-logs`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body,
      keepalive: true,
      credentials: 'include',
    }).catch(() => {/* nuốt lỗi */});
  } catch { /* log hỏng không được làm hỏng trang */ }
}

/** Chỉ dùng cho test. */
export function __resetClientLogForTest() {
  sent = 0;
  seen.clear();
}