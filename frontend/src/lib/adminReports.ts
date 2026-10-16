/** V17: client cho thống kê (Manager) + nhật ký lỗi/audit (Admin). */
import { adminFetch } from './adminApi';

export interface OverviewResponse {
  from: string; to: string;
  tokens: { generated: number; claimed: number; claimRate: number };
  requests: { byType: { type: string; count: number }[]; byStatus: { status: string; count: number }[]; medianFirstResponseHours: number | null };
  checkins: { total: number; byDay: { date: string; count: number }[] };
  newUsers: { total: number; byDay: { date: string; count: number }[] };
  claimsByDay: { date: string; count: number }[];
  claimsByDoll: { productId: string; name: string; count: number }[];
  requestStatusCounts: { status: string; count: number }[];
  topCheckpoints: { id: string; name: string; count: number }[];
  newUsersByDay: { date: string; count: number }[];
  /** V4-20: doanh thu tháng hiện tại (giờ VN), chỉ đơn `paid` — USD (cent) và VND tách riêng. */
  paymentsMonthUsdCents: number; paymentsMonthVnd: number;
}

/** V3-19: số liệu có tác dụng — xem ReportsController.Insights. */
export interface InsightsResponse {
  from: string; to: string;
  sales: {
    claimed: number;
    claimsByDay: { date: string; count: number }[];
    claimsByDoll: { productId: string; name: string; count: number }[];
    batches: { id: string; label: string; doll: string; createdAt: string; issued: number; claimed: number; rate: number; medianDaysToClaim: number | null }[];
  };
  funnel: { step: 'guide_open' | 'demo_question' | 'login' | 'unlock' | 'chat_3'; sessions: number }[];
  requests: {
    byType: { type: string; count: number }[];
    byStatus: { status: string; count: number }[];
    medianFirstResponseHours: number | null;
    over24hRate: number;
    overdue: { id: string; code: string; type: string; createdAt: string; hoursWaiting: number }[];
  };
  checkins: {
    total: number;
    byProvince: { province: string; count: number }[];
    topCheckpoints: { id: string; name: string; count: number }[];
    attempts: number; rejected: number;
    reasons: { reason: string; count: number }[];
  };
  audience: { sessions: number; lang: KeyCount[]; country: KeyCount[]; device: KeyCount[] };
  chat: { byDay: { date: string; member: number; premium: number; tokens: number }[]; dailyTokenBudget: number; injectionFlags: number };
}
export interface KeyCount { key: string; count: number }

export interface HealthResponse {
  status: string;
  database: { status: string; detail: string | null };
  storage: { status: string; detail: string | null };
  email: { status: string; detail: string | null };
  ai: { status: string; detail: string | null };
  version: string;
  uptimeSeconds: number;
  errorsLast24h: number;
}

export interface ErrorLogItem {
  id: string; traceId: string; source: string; level: string;
  method: string | null; path: string | null; statusCode: number | null;
  errorCode: string | null; message: string | null; actor: string | null;
  createdAt: string;
}

export interface AuditLogItem {
  id: string; staffId: string | null; staffUsername: string | null;
  action: string; entityType: string | null; entityId: string | null;
  summary: string | null; success: boolean; ip: string | null;
  userAgent: string | null; createdAt: string;
}

const buildQS = (o: Record<string, unknown>) => {
  const sp = new URLSearchParams();
  for (const [k, v] of Object.entries(o)) if (v !== undefined && v !== null && v !== '') sp.set(k, String(v));
  const qs = sp.toString();
  return qs ? '?' + qs : '';
};

export const adminReportsApi = {
  overview(params: { from?: string; to?: string } = {}) {
    return adminFetch<OverviewResponse>('/admin/reports/overview' + buildQS(params));
  },
  insights(params: { from?: string; to?: string } = {}) {
    return adminFetch<InsightsResponse>('/admin/reports/insights' + buildQS(params));
  },
  exportPath(params: { dataset: 'claims' | 'requests' | 'checkins'; from?: string; to?: string }) {
    return '/admin/reports/export.csv' + buildQS(params);
  },
};

/** V3-21: trang Sức khoẻ hệ thống. */
export type HealthLevel = 'ok' | 'warn' | 'crit' | 'skip';
export interface HealthItem {
  key: string; title: string; status: HealthLevel; summary: string;
  metrics: Record<string, number>; primary?: number | null; note?: string | null; lines?: string[] | null;
}
export interface HealthDetailResponse {
  updatedAt: string | null; overall: HealthLevel | null; items: HealthItem[];
  history: Record<string, { t: string; status: HealthLevel; v: number | null }[]>;
  live: { gcHeapMb: number; workingSetMb: number; threadPoolQueue: number; threadPoolBusy: number; errorsPerMinute: number;
    uptimeSeconds: number; dbLatencyMs: number | null; status: HealthLevel };
}

export const adminSystemApi = {
  health() { return adminFetch<HealthResponse>('/admin/system/health'); },
  healthDetail() { return adminFetch<HealthDetailResponse>('/admin/system/health/detail'); },
  snapshotNow() { return adminFetch<{ createdAt: string; overall: HealthLevel }>('/admin/system/health/snapshot', { method: 'POST' }); },
  errors(params: { traceId?: string; source?: string; from?: string; to?: string; page?: number; pageSize?: number } = {}) {
    return adminFetch<{ items: ErrorLogItem[]; total: number }>('/admin/system/errors' + buildQS(params));
  },
  error(id: string) { return adminFetch<{ item: ErrorLogItem; stack: string | null; userAgent: string | null; exceptionType: { fullName: string } | null }>(`/admin/system/errors/${id}`); },
  audit(params: { staffId?: string; action?: string; from?: string; to?: string; page?: number; pageSize?: number } = {}) {
    return adminFetch<{ items: AuditLogItem[]; total: number }>('/admin/system/audit' + buildQS(params));
  },
};