// V31: nguồn duy nhất cho URL gốc API. Env đặt `https://api.x` hoặc `https://api.x/api/v1` đều được.
const raw = (process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1').replace(/\/+$/, '');
export const API_BASE_URL = raw.endsWith('/api/v1') ? raw : `${raw}/api/v1`;
