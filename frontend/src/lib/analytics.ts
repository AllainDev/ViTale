// V3-19: sự kiện hành vi ẩn danh cho thống kê (phễu, khách, check-in bị từ chối). Không gửi PII:
// chỉ tên sự kiện + vài mã ngắn. Server bỏ khoá props lạ. Không bao giờ ném.
import { API_BASE_URL } from './apiBase';

export type AnalyticsName =
  | 'guide_open' | 'demo_question' | 'login' | 'unlock' | 'chat_message' | 'destination_open' | 'checkin_attempt' | 'page_view';

const SID_KEY = 'vitale_sid';

function sessionId(): string {
  try {
    let id = sessionStorage.getItem(SID_KEY);
    if (!id) { id = crypto.randomUUID(); sessionStorage.setItem(SID_KEY, id); }
    return id;
  } catch { return 'nostorage'; }
}

/** Mã khách ẩn danh dài hạn (localStorage). Storage ném ⇒ null. */
export function visitorId(): string | null {
  try {
    let id = localStorage.getItem('vitale_vid');
    if (!id) { id = crypto.randomUUID(); localStorage.setItem('vitale_vid', id); }
    return id;
  } catch { return null; }
}

/** Chỉ pathname (không query/hash — token QR nằm ở /scan#t=…); bỏ /vi|/en; admin ⇒ null. */
export function normalizePath(pathname: string): string | null {
  const p = pathname.split(/[?#]/)[0].replace(/^\/(vi|en)(?=\/|$)/, '').replace(/\/+$/, '') || '/';
  if (p === '/admin' || p.startsWith('/admin/')) return null;
  return p.slice(0, 40);
}

export function trackPageView(pathname: string): void {
  const path = normalizePath(pathname);
  if (path === null) return;
  track('page_view', { path, screen: `${screen.width}x${screen.height}` });
}

/** Gửi 1 lần mỗi phiên tab (vd. `login`). */
export function trackOnce(name: AnalyticsName, props: Record<string, string> = {}): void {
  try {
    const k = `vitale_ev_${name}`;
    if (sessionStorage.getItem(k)) return;
    sessionStorage.setItem(k, '1');
  } catch { /* private mode: vẫn gửi */ }
  track(name, props);
}

export function track(name: AnalyticsName, props: Record<string, string> = {}): void {
  if (typeof window === 'undefined') return;
  try {
    const lang = location.pathname.startsWith('/vi') ? 'vi' : 'en';
    const body = JSON.stringify({ name, sessionId: sessionId(), visitorId: name === 'page_view' ? visitorId() : null, lang, props });
    const url = `${API_BASE_URL}/events`;
    // text/plain: beacon khác domain không cần preflight.
    const blob = new Blob([body], { type: 'text/plain;charset=UTF-8' });
    if (!(navigator.sendBeacon && navigator.sendBeacon(url, blob))) {
      void fetch(url, { method: 'POST', body, keepalive: true, credentials: 'include', headers: { 'Content-Type': 'text/plain' } }).catch(() => {});
    }
  } catch { /* không để thống kê làm hỏng app */ }
}
