// Central API client — calls ViTale REST API
import { API_BASE_URL as BASE_URL } from './apiBase';
// Re-export cho clientLog và nơi khác cần URL gốc.
export { BASE_URL as API_BASE_URL };

export class ApiError extends Error {
  constructor(
    public status: number,
    message: string,
    public code?: string,
    public traceId?: string,
    public details?: Record<string, unknown>,
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

// OWASP A02 + A07: token KHÔNG BAO GIỜ chạm vào JavaScript.
// Access token nằm trong cookie HttpOnly `vitale_jwt`, refresh token nằm trong
// cookie HttpOnly `vitale_refresh_token`. Trình duyệt tự gửi kèm nhờ
// `credentials: 'include'`. Không có token phía client ⇒ XSS không trộm được gì.

/** Đảm bảo nhiều request 401 cùng lúc chỉ kích hoạt MỘT lần gọi refresh. */
let refreshInFlight: Promise<boolean> | null = null;

export async function refreshSession(): Promise<boolean> {
  if (!refreshInFlight) {
    refreshInFlight = fetch(`${BASE_URL}/auth/refresh`, {
      method: 'POST',
      credentials: 'include',
    })
      .then((r) => r.ok)
      .catch(() => false)
      .finally(() => {
        // Nhả khoá ở tick sau để các caller đang chờ đọc được kết quả
        setTimeout(() => { refreshInFlight = null; }, 0);
      });
  }
  return refreshInFlight;
}

async function rawRequest(path: string, init?: RequestInit): Promise<Response> {
  const headers: HeadersInit = {
    'Content-Type': 'application/json',
    ...(init?.headers as Record<string, string> | undefined),
  };
  return fetch(`${BASE_URL}${path}`, {
    ...init,
    credentials: 'include', // gửi vitale_jwt + vitale_session
    headers,
  });
}

export async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let res = await rawRequest(path, init);

  // Access token hết hạn → thử refresh đúng MỘT lần rồi gọi lại.
  // Không refresh cho chính endpoint refresh/logout để tránh vòng lặp vô hạn.
  const isAuthEndpoint = path.startsWith('/auth/refresh') || path.startsWith('/auth/logout');
  if (res.status === 401 && !isAuthEndpoint) {
    const ok = await refreshSession();
    if (ok) {
      res = await rawRequest(path, init);
    }
  }

  if (!res.ok) {
    const err = await res.json().catch(() => ({ error: res.statusText })) as Record<string, unknown>;
    throw new ApiError(
      res.status,
      (err.error as string) ?? (err.errorMessage as string) ?? 'Request failed',
      (err.errorCode as string) ?? undefined,
      (err.traceId as string) ?? res.headers.get('X-Trace-Id') ?? undefined,
      (err.details as Record<string, unknown>) ?? undefined,
    );
  }
  if (res.status === 204) return undefined as T;
  return res.json();
}

// ─── Auth ───────────────────────────────────────────────────────────────────
export const authApi = {
  linkAccount: (provider: 'google' | 'facebook', idToken: string) =>
    request<{ token: string; isNewAccount: boolean }>('/auth/link-account', {
      method: 'POST',
      body: JSON.stringify({ provider, idToken }),
    }),
  // Refresh reads the vitale_jwt cookie server-side — no body token needed
  refresh: () =>
    request<{ expiresAt: string }>('/auth/refresh', { method: 'POST' }),
};


// ─── Chat ─────────────────────────────────────────────────────────────────────
export interface ChatResponse {
  message: string;
  action: string | null;
  audioUrl: string | null;
  sessionId: string;
  turnCount: number;
}
export const chatApi = {
  sendMessage: (message: string, sessionId?: string, languageCode = 'vi-VN') =>
    request<ChatResponse>('/chat/message', {
      method: 'POST',
      body: JSON.stringify({ message, sessionId, languageCode }),
    }),
};


// ─── Partners ────────────────────────────────────────────────────────────────
export interface Partner {
  id: string;
  name: string;
  type: string;
  address: string | null;
  latitude: number | null;
  longitude: number | null;
  distanceMeters: number | null;
  availableVouchersCount: number;
  priorityScore: number;
}
export const partnersApi = {
  getRecommendations: (lat?: number, lng?: number, type?: string) => {
    const params = new URLSearchParams();
    if (lat != null) params.set('lat', lat.toString());
    if (lng != null) params.set('lng', lng.toString());
    if (type) params.set('type', type);
    return request<{ partners: Partner[] }>(`/partners/recommendations?${params}`);
  },
  getVouchers: (partnerId: string) =>
    request<Array<{ id: string; title: string; discountType: string; discountValue: number; validUntil: string }>>(
      `/partners/${partnerId}/vouchers`
    ),
};

// ─── Gamification ─────────────────────────────────────────────────────────────

export interface GamificationStamp {
  checkpointId: string;
  checkpointName: string | null;
  unlockedAt: string;
  hasDollBonus: boolean;
}

export interface DollDetail {
  id: string;
  region: string;
  sku?: string;
  imageUrl?: string;
  claimedAt: string;
}

export interface GamificationStatus {
  totalXp: number;
  currentLevel: number;
  checkinsCount: number;
  stampsUnlocked: number;
  badgesEarned: number;
  nextLevelXp: number;
  stamps: GamificationStamp[];
  ownedDolls: DollDetail[];
  /** V3-13: ngày cấp hộ chiếu (tạo tài khoản). */
  memberSince?: string;
  /** V3-13: lần chat đầu — null nếu chưa chat. */
  firstChatAt?: string | null;
}

export interface CheckinResult {
  success: boolean;
  checkpointId?: string;
  checkpointName?: string;
  checkpointRegion?: string;
  storyAssetUrl?: string | null;
  xpAwarded?: number;
  totalXp?: number;
  currentLevel?: number;
  nextLevelXp?: number;
  leveledUp?: boolean;
  isNewStamp?: boolean;
  hasDollBonus?: boolean;
  dollName?: string | null;
  dollRegion?: string | null;
  errorCode?: string;
  errorMessage?: string;
}

export interface GamificationCheckpoint {
  id: string;
  name: string;
  /** P10: bản tiếng Việt của tên điểm. */
  nameVi?: string | null;
  region: string;
  latitude: number;
  longitude: number;
  distanceMeters?: number;
  storyAssetUrl: string | null;
  isVisited: boolean;
  hasDollBonus: boolean;
  regionDollOwned: boolean;
  /** V21: mã tỉnh 34 đơn vị (HN/HCM/DN/KH/…) để ghim điểm đúng tỉnh trên bản đồ. */
  provinceCode?: string | null;
  /** Bán kính check-in (m). */
  radiusMeters?: number;
}

// V10: búp bê khách sở hữu (01-CONTRACTS mục D — OwnedDoll).
export interface OwnedDoll { productId: string; slug: string | null; nameEn: string; nameVi: string | null; coverImageUrl: string | null; claimedAt: string; model: { url: string; scale: number; positionY: number } | null }
/** V4-17/18: Premium mua online hiện như "bản online" của Nàng Tấm (chỉ khi chưa có búp bê QR). */
export interface OnlinePass { productId: string | null; status: 'active' | 'expired'; expiresAt: string }
export interface ClaimDollResponse { alreadyOwned: boolean; doll: OwnedDoll; retroactiveBonusXp: number }
export const dollsApi = {
  claim: (token: string) => request<ClaimDollResponse>('/me/dolls/claim', { method: 'POST', body: JSON.stringify({ token }) }),
  mine: () =>
    request<{
      activeDollId: string | null;
      dolls: OwnedDoll[];
      onlinePass?: OnlinePass | null;
    }>('/me/dolls', { cache: 'no-store' }),
  setActive: (productId: string) => request<void>('/me/active-doll', { method: 'PUT', body: JSON.stringify({ productId }) }),
};

export const gamificationApi = {
  getStatus: async () => request<GamificationStatus>('/gamification/status', { cache: 'no-store' }),

  checkin: (params: {
    latitude: number;
    longitude: number;
    accuracyMeters?: number;
    checkpointId?: string;
  }) =>
    request<CheckinResult>('/gamification/checkin', {
      method: 'POST',
      body: JSON.stringify(params),
    }),

  getNearbyCheckpoints: (lat: number, lng: number) =>
    request<{ checkpoints: GamificationCheckpoint[]; count: number }>(
      `/gamification/checkpoints/nearby?lat=${lat}&lng=${lng}`
    ),

  getCheckpoints: async () => request<{ checkpoints: GamificationCheckpoint[], count: number }>('/gamification/all-checkpoints', { cache: 'no-store' }),
};
