// V3-22: dùng chung cho các kịch bản k6.
import http from 'k6/http';
import { check } from 'k6';

// Mặc định: container API local trong mạng docker `vitale_lt` (xem README). KHÔNG BAO GIỜ trỏ vào *.run.app.
export const BASE = (__ENV.BASE || 'http://vitale_lt_api:5000').replace(/\/+$/, '');
if (/run\.app/i.test(BASE)) throw new Error('Không bắn tải vào *.run.app (TASK-V3-22).');
export const API = `${BASE}/api/v1`;

/** Mỗi VU giả 1 IP khách (local tin header này vì TRUSTED_PROXIES = mạng docker; production thì proxy Cloudflare đặt). */
export function vuHeaders(extra = {}) {
  const n = __VU;
  return { 'X-Forwarded-For': `10.${(n >> 16) & 255}.${(n >> 8) & 255}.${n & 255}`, ...extra };
}

/** 429 / 503 là từ chối gọn — không tính là lỗi khi đo tải (đo riêng bằng check). */
export const okOrShed = http.expectedStatuses({ min: 200, max: 299 }, 429, 503);

/** Một lượt "khách du lịch xem trang": danh mục búp bê, bản đồ tỉnh, 1 tỉnh, quota chat, beacon thống kê. */
export function browse() {
  const h = { headers: vuHeaders(), tags: { type: 'read' }, responseCallback: okOrShed };
  const lang = __VU % 3 === 0 ? 'vi' : 'en';
  const r1 = http.get(`${API}/collections`, h);
  const r2 = http.get(`${API}/destinations/provinces?lang=${lang}`, h);
  let r3 = null;
  try {
    const list = r2.json();
    if (Array.isArray(list) && list.length) {
      const p = list[__ITER % list.length].provinceCode;
      r3 = http.get(`${API}/destinations/provinces/${p}?lang=${lang}`, h);
    }
  } catch { /* danh sách rỗng */ }
  const r4 = http.get(`${API}/chat/quota`, h);
  const r5 = http.post(`${API}/events`, JSON.stringify({ name: 'guide_open', sessionId: `lt-${__VU}`, lang }),
    { headers: vuHeaders({ 'Content-Type': 'text/plain' }), tags: { type: 'write' }, responseCallback: okOrShed });
  check(r1, { 'collections 200': r => r.status === 200 });
  check(r2, { 'provinces 200': r => r.status === 200 });
  if (r3) check(r3, { 'province 200/404': r => r.status === 200 || r.status === 404 });
  check(r4, { 'quota 200': r => r.status === 200 });
  check(r5, { 'event 204/429': r => r.status === 204 || r.status === 429 });
}

export const readThresholds = {
  http_req_failed: ['rate<0.01'],
  'http_req_duration{type:read}': ['p(95)<800'],
};
