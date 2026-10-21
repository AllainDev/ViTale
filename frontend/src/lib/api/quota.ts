import { API_BASE_URL } from '@/lib/apiBase';

export type QuotaStatus = {
  used: number;
  limit: number;
  remaining: number;
  windowStartedAt: string | null;
  windowResetsAt: string | null;
  isPremium: boolean;
  isRegistered: boolean;
  isAnonymous: boolean;
  /** Số câu/ngày khi có búp bê / Premium — chỉ có khi lấy từ /chat/quota (FINDINGS V4-004). */
  premiumLimit?: number;
};




export async function getQuotaStatus(): Promise<QuotaStatus> {
  const res = await fetch(`${API_BASE_URL}/quota/status`, {
    credentials: 'include',
  });
  if (!res.ok) throw new Error(`Failed to fetch quota status: ${res.status}`);
  return res.json();
}

/** Chuyển quota của ChatContext (/chat/quota) sang QuotaStatus cho QuotaIndicator / QuotaExhaustedModal. */
export function toQuotaStatus(q: {
  mode: string; limit: number | null; remaining: number | null; resetAt: string | null; used?: number; isPremium?: boolean; premiumLimit?: number;
}): QuotaStatus {
  const limit = q.limit ?? 0;
  const remaining = q.remaining ?? 0;
  return {
    used: q.used ?? Math.max(0, limit - remaining),
    limit,
    remaining,
    windowStartedAt: null,
    windowResetsAt: q.resetAt,
    isPremium: q.isPremium ?? q.mode === 'premium',
    isRegistered: q.mode !== 'guest_demo',
    isAnonymous: q.mode === 'guest_demo',
    premiumLimit: q.premiumLimit,
  };
}
