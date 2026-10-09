// V3-22 soak: 10 VU × 30 phút — tìm rò rỉ RAM / kết nối DB. Song song chạy:
//   docker stats vitale_lt_api --format "{{.MemUsage}}"  (ghi RAM đầu / giữa / cuối vào LOADTEST-REPORT.md)
import { sleep } from 'k6';
import { browse, readThresholds } from './lib.js';

export const options = {
  vus: 10,
  duration: __ENV.DURATION || '30m',
  thresholds: readThresholds,
};

export default function () {
  browse();
  sleep(1);
}
