// V3-22 abuse: 1 IP kẻ xấu. Kỳ vọng: bị chặn 429 / 413 / 401 sớm, API vẫn phục vụ khách thường (scenario `normal`).
import http from 'k6/http';
import { check, sleep } from 'k6';
import { API, BASE, browse, vuHeaders } from './lib.js';

const BAD = { 'X-Forwarded-For': '203.0.113.66', 'Content-Type': 'application/json' };
const any = http.expectedStatuses({ min: 200, max: 599 }); // abuse: mã nào cũng "đúng", kiểm bằng check

export const options = {
  scenarios: {
    passwordGuess: { executor: 'constant-arrival-rate', exec: 'passwordGuess', rate: 5, timeUnit: '1s', duration: '30s', preAllocatedVUs: 5 },
    formSpam: { executor: 'constant-arrival-rate', exec: 'formSpam', rate: 2, timeUnit: '1s', duration: '30s', preAllocatedVUs: 3 },
    chatSpam: { executor: 'constant-arrival-rate', exec: 'chatSpam', rate: 5, timeUnit: '1s', duration: '30s', preAllocatedVUs: 5 },
    registerSpam: { executor: 'constant-arrival-rate', exec: 'registerSpam', rate: 2, timeUnit: '1s', duration: '30s', preAllocatedVUs: 3 },
    bigBody: { executor: 'per-vu-iterations', exec: 'bigBody', vus: 1, iterations: 3 },
    normal: { executor: 'constant-vus', exec: 'normal', vus: 5, duration: '30s' },
  },
  thresholds: {
    'checks{scenario:normal}': ['rate>0.99'],
    'http_req_duration{scenario:normal}': ['p(95)<800'],
  },
};

export function passwordGuess() {
  const r = http.post(`${API}/auth/login`, JSON.stringify({ email: 'vitale.lt.1@gmail.com', password: `sai${Math.random()}` }),
    { headers: BAD, responseCallback: any, tags: { abuse: 'login' } });
  check(r, { 'login: 401 hoặc 429': x => x.status === 401 || x.status === 429 });
}

export function formSpam() {
  const r = http.post(`${API}/requests`, JSON.stringify({
    type: 'Other', name: 'Spam', email: 'spam.vitale.lt@gmail.com', contactChannel: 'email', language: 'vi', message: 'spam spam spam',
  }), { headers: BAD, responseCallback: any, tags: { abuse: 'requests' } });
  check(r, { 'requests: 201 hoặc 429': x => x.status === 201 || x.status === 429 });
}

export function chatSpam() {
  const r = http.post(`${API}/chat/stream`, JSON.stringify({ message: 'xin chào', language: 'vi' }),
    { headers: BAD, responseCallback: any, tags: { abuse: 'chat' } });
  check(r, { 'chat ẩn danh: 401 hoặc 429': x => x.status === 401 || x.status === 429 });
}

export function registerSpam() {
  const id = `${Date.now()}${Math.floor(Math.random() * 1e6)}`;
  const r = http.post(`${API}/auth/register`, JSON.stringify({ email: `vitale.spam.${id}@gmail.com`, password: 'Spam12345!', fullName: 'Spam' }),
    { headers: BAD, responseCallback: any, tags: { abuse: 'register' } });
  check(r, { 'register: 2xx/400/429': x => x.status < 300 || x.status === 400 || x.status === 409 || x.status === 429 });
}

export function bigBody() {
  // IP riêng + endpoint không có rate limit ⇒ chỉ giới hạn kích thước body mới chặn được.
  const r = http.post(`${API}/auth/register`, JSON.stringify({ email: 'big.vitale.lt@gmail.com', password: 'a'.repeat(5 * 1024 * 1024), fullName: 'Big' }),
    { headers: { 'X-Forwarded-For': '203.0.113.77', 'Content-Type': 'application/json' }, responseCallback: any, tags: { abuse: 'big' }, timeout: '30s' });
  // 0 = server trả 413 rồi đóng kết nối trước khi client gửi xong 5 MB (connection reset) — cũng là bị chặn.
  check(r, { 'body 5 MB: 413 / bị ngắt': x => x.status === 413 || x.status === 0 });
}

export function normal() {
  browse();
  check(http.get(`${BASE}/health`, { headers: vuHeaders() }), { 'health 200': r => r.status === 200 });
  sleep(1);
}
