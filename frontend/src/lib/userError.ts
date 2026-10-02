import { ApiError } from './api';
import type { Messages } from './locales/vi';
import { format } from './i18n';

type ErrorKey = keyof Messages['errors'];

/** Mã tra cứu ngắn cho khách đọc qua điện thoại: 8 ký tự hex đầu của trace id (bỏ tiền tố "00-"). */
export function shortTrace(traceId?: string): string | undefined {
  if (!traceId) return undefined;
  const core = traceId.startsWith('00-') ? traceId.slice(3) : traceId;
  return core.replace(/[^a-zA-Z0-9]/g, '').slice(0, 8).toUpperCase() || undefined;
}

/** Câu thông báo an toàn cho khách. KHÔNG BAO GIỜ trả err.message. */
export function userMessage(err: unknown, t: Messages): string {
  const e = t.errors;
  if (err instanceof ApiError) {
    if (err.code === 'OUT_OF_RANGE') {
      const d = Number((err.details as { distanceMeters?: number } | undefined)?.distanceMeters);
      return Number.isFinite(d) ? format(e.OUT_OF_RANGE, { distance: Math.round(d) }) : e.generic;
    }
    if (err.code && err.code in e && err.code !== 'INTERNAL_ERROR') return e[err.code as ErrorKey] as string;
    const code = shortTrace(err.traceId);
    return err.status >= 500 && code ? format(e.withTrace, { code }) : e.generic;
  }
  if (err instanceof TypeError) return e.network; // fetch lỗi mạng ném TypeError
  return e.generic;
}