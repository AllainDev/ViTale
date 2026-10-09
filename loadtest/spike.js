// V3-22 spike: 0 → 100 VU trong 10 s (đoàn khách cùng quét QR / mở trang), giữ 1 phút, rồi về 0 và đo hồi phục.
import http from 'k6/http';
import { check, sleep } from 'k6';
import { BASE, browse, readThresholds, vuHeaders } from './lib.js';

export const options = {
  stages: [
    { duration: '10s', target: 100 },
    { duration: '1m', target: 100 },
    { duration: '10s', target: 0 },
    { duration: '30s', target: 2 }, // hồi phục: 2 VU phải nhanh như trước spike
  ],
  thresholds: readThresholds,
};

export default function () {
  // Quét QR mở /scan (tĩnh trên Pages) rồi app gọi các API đọc này.
  browse();
  check(http.get(`${BASE}/health`, { headers: vuHeaders() }), { 'health 200 (không sập)': r => r.status === 200 });
  sleep(0.5 + Math.random());
}
