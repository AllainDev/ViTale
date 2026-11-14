/** Traffic dashboard: client cho GET /admin/traffic — phản chiếu Application/DTOs/Admin/TrafficDtos.cs. */
import { adminFetch } from './adminApi';

/** `at` = đầu bucket, giờ VN, không có offset (vd. "2025-03-01T00:00:00") — hiển thị thẳng, không đổi múi giờ. */
export interface TrafficPoint { at: string; values: Record<string, number> }
/** Khoá đã xếp theo tổng giảm dần, "other" cuối — màu theo vị trí khoá. */
export interface TrafficSeries { keys: string[]; points: TrafficPoint[] }
export interface TrafficTotals { visitors: number; pageViews: number; chatQuestions: number; chatters: number; newAccounts: number }
export interface TrafficKeyCount { key: string; count: number }
export type TrafficBucket = 'hour' | 'day';

export interface TrafficResponse {
  from: string; to: string; bucket: TrafficBucket;
  totals: TrafficTotals; previous: TrafficTotals;
  visitors: TrafficSeries; pageViews: TrafficSeries; pages: TrafficSeries; newVsReturning: TrafficSeries;
  devices: TrafficSeries; os: TrafficSeries; browsers: TrafficSeries; countries: TrafficSeries;
  chatByTier: TrafficSeries; chatters: TrafficSeries; limitHits: TrafficSeries; newAccounts: TrafficSeries;
  tokensByDay: { date: string; tokens: number }[]; dailyTokenBudget: number;
  /** Khoá: pages, countries, screens, browsers, os — top 10 cả khoảng. */
  rankings: Record<string, TrafficKeyCount[]>;
}

export interface TrafficParams {
  range?: '24h' | '7d' | '30d'; from?: string; to?: string; device?: string; country?: string; path?: string;
}

export const adminTrafficApi = {
  get(params: TrafficParams) {
    const sp = new URLSearchParams();
    for (const [k, v] of Object.entries(params)) if (v) sp.set(k, v);
    const qs = sp.toString();
    return adminFetch<TrafficResponse>('/admin/traffic' + (qs ? '?' + qs : ''));
  },
};

/** Palette dataviz đã kiểm (5 ô liền kề đạt CVD) — màu thứ i cho khoá thứ i trong `keys`. */
export const SERIES_COLORS = ['#2a78d6', '#eb6834', '#1baf7a', '#eda100', '#e87ba4'];

export const KEY_LABEL: Record<string, string> = {
  mobile: 'Điện thoại', desktop: 'Máy tính', tablet: 'Máy tính bảng',
  ios: 'iOS', android: 'Android', windows: 'Windows', macos: 'macOS', linux: 'Linux',
  safari: 'Safari', chrome: 'Chrome', edge: 'Edge', firefox: 'Firefox', samsung: 'Samsung Internet',
  zalo: 'Zalo (trong app)', facebook: 'Facebook (trong app)', instagram: 'Instagram (trong app)',
  guest: 'Khách', member: 'Tài khoản thường', premium: 'Premium', unknown: 'Không rõ',
  ip: 'Chặn theo mạng (IP)', budget: 'Hết ngân sách AI', new: 'Người mới', returning: 'Quay lại', other: 'Khác',
  visitors: 'Người dùng', views: 'Lượt xem', tokens: 'Token AI', chatters: 'Người chat', accounts: 'Tài khoản mới',
  '/': 'Nàng Tấm (trang chủ)',
};

let regionNames: Intl.DisplayNames | null = null;

/** Nhãn hiển thị của khoá: bảng KEY_LABEL, mã ISO2 ⇒ tên nước tiếng Việt, còn lại giữ nguyên (vd. "/discover"). */
export function keyLabel(key: string): string {
  if (KEY_LABEL[key]) return KEY_LABEL[key];
  if (/^[A-Z]{2}$/.test(key)) {
    try {
      regionNames ??= new Intl.DisplayNames(['vi'], { type: 'region' });
      return regionNames.of(key) ?? key;
    } catch { return key; }
  }
  return key;
}

export type ChartRow = { at: string } & Record<string, number>;

/** Làm phẳng chuỗi cho recharts: mỗi điểm 1 hàng `{ at, [khoá]: số }`, khoá thiếu ⇒ 0. */
export function toChartRows(s: TrafficSeries): ChartRow[] {
  return s.points.map(p => ({ at: p.at, ...Object.fromEntries(s.keys.map(k => [k, p.values[k] ?? 0])) }) as ChartRow);
}

/** Tổng mọi khoá ở từng điểm (sparkline). */
export const pointSums = (s: TrafficSeries) => s.points.map(p => s.keys.reduce((a, k) => a + (p.values[k] ?? 0), 0));

/** % so kỳ trước: kỳ trước 0 ⇒ "—". */
export function deltaText(cur: number, prev: number): string {
  if (prev === 0) return '—';
  const pct = Math.round(((cur - prev) / prev) * 100);
  return pct > 0 ? `↗ ${pct}%` : pct < 0 ? `↘ ${-pct}%` : '0%';
}

/** Nhãn thời điểm: trục (`HH:00` / `dd/MM`) hoặc tooltip (`dd/MM HH:00` / `dd/MM/yyyy`). */
export function formatAt(at: string, bucket: TrafficBucket, long = false): string {
  const dm = `${at.slice(8, 10)}/${at.slice(5, 7)}`;
  if (bucket === 'hour') return long ? `${dm} ${at.slice(11, 13)}:00` : `${at.slice(11, 13)}:00`;
  return long ? `${dm}/${at.slice(0, 4)}` : dm;
}

export const fmtNum = (n: number) => n.toLocaleString('vi-VN', { maximumFractionDigits: 1 });
