// V3-22 smoke: 2 VU × 30 s — kiểm nhanh sau deploy. Production: CHỈ chạy file này, ≤ 5 VU ≤ 1 phút, hỏi chủ dự án trước.
//   Lệnh chạy: loadtest/README.md.
import http from 'k6/http';
import { check, sleep } from 'k6';
import { BASE, browse, readThresholds, vuHeaders } from './lib.js';

export const options = { vus: 2, duration: '30s', thresholds: readThresholds };

export default function () {
  check(http.get(`${BASE}/health`, { headers: vuHeaders() }), { 'health 200': r => r.status === 200 });
  browse();
  sleep(1);
}
