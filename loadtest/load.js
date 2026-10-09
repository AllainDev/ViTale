// V3-22 load: 0 → 30 VU, tổng 5 phút. Khách xem trang (đọc) + (tuỳ chọn) chat với provider giả.
//   Chat: chạy loadtest/prepare-users.sh trước rồi thêm -e CHAT=1.
import http from 'k6/http';
import { check, sleep } from 'k6';
import { API, browse, readThresholds, vuHeaders } from './lib.js';

const CHAT = __ENV.CHAT === '1';

export const options = {
  scenarios: {
    browse: { executor: 'ramping-vus', exec: 'browsing', stages: [
      { duration: '1m', target: 30 }, { duration: '3m', target: 30 }, { duration: '1m', target: 0 },
    ] },
    ...(CHAT ? { chat: { executor: 'constant-vus', exec: 'chatting', vus: 10, duration: '4m', startTime: '30s' } } : {}),
  },
  thresholds: { ...readThresholds, ...(CHAT ? { 'http_req_duration{type:chat}': ['p(95)<5000'] } : {}) },
};

export function browsing() {
  browse();
  sleep(1 + Math.random() * 2);
}

const tokens = {};
export function chatting() {
  const email = `vitale.lt.${(__VU % 20) + 1}@gmail.com`;
  if (!tokens[email]) {
    const r = http.post(`${API}/auth/login`, JSON.stringify({ email, password: 'LoadTest123!' }),
      { headers: vuHeaders({ 'Content-Type': 'application/json' }) });
    if (r.status !== 200) { sleep(5); return; }
    // Cookie `secure` không được k6 gửi lại qua http local ⇒ tự gắn header Cookie.
    const jwt = (r.cookies.vitale_jwt || [])[0];
    if (!jwt) { sleep(5); return; }
    tokens[email] = `vitale_jwt=${jwt.value}`;
  }
  const r = http.post(`${API}/chat/stream`, JSON.stringify({ message: 'Kể mình nghe về phố cổ Hội An', language: 'vi' }),
    { headers: vuHeaders({ 'Content-Type': 'application/json', Cookie: tokens[email] }), tags: { type: 'chat' },
      responseCallback: http.expectedStatuses(200, 403, 429, 503) });
  // 403 = hết lượt của khách, 503 = hết ngân sách AI chung trong ngày (kill switch) — đều là từ chối gọn.
  check(r, { 'chat 200 / 403 hết lượt / 503 hết ngân sách': x => [200, 403, 503].includes(x.status) });
  sleep(3);
}
