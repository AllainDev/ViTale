// V3-19: sự kiện hành vi ẩn danh cho thống kê (phễu, khách, check-in bị từ chối). Không gửi PII:
// chỉ tên sự kiện + vài mã ngắn. Server bỏ khoá props lạ. Không bao giờ ném.
import { API_BASE_URL } from './apiBase';

export type AnalyticsName =
  | 'guide_open' | 'demo_question' | 'login' | 'unlock' | 'chat_message' | 'destination_open' | 'checkin_attempt';

const SID_KEY = 'vitale_sid';

function sessionId(): string {
  try {
    let id = sessionStorage.getItem(SID_KEY);
    if (!id) { id = crypto.randomUUID(); sessionStorage.setItem(SID_KEY, id); }
    return id;
  } catch { return 'nostorage'; }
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
    const body = JSON.stringify({ name, sessionId: sessionId(), lang, props });
    const url = `${API_BASE_URL}/events`;
    // text/plain: beacon khác domain không cần preflight.
    const blob = new Blob([body], { type: 'text/plain;charset=UTF-8' });
    if (!(navigator.sendBeacon && navigator.sendBeacon(url, blob))) {
      void fetch(url, { method: 'POST', body, keepalive: true, credentials: 'include', headers: { 'Content-Type': 'text/plain' } }).catch(() => {});
    }
  } catch { /* không để thống kê làm hỏng app */ }
}
