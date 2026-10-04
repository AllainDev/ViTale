/** V16: client cho admin người dùng + nhân viên (01-CONTRACTS C.1, C.2). */
import { adminFetch } from './adminApi';

export type UserStatus = 'active' | 'locked' | 'unverified' | 'deleted';
export type UserProvider = 'email' | 'google' | 'facebook';

export interface UserListItem {
  id: string;
  email: string;
  fullName: string | null;
  provider: string | null;
  isEmailVerified: boolean;
  isLocked: boolean;
  isDeleted: boolean;
  lockReason: string | null;
  dollCount: number;
  createdAt: string;
  lastLoginAt: string | null;
}

export interface UserListResponse {
  items: UserListItem[];
  total: number;
  page: number;
  pageSize: number;
}

export interface UserDetail extends UserListItem {
  lockedAt: string | null;
  deletedAt: string | null;
  anonymizedAt: string | null;
  travelerId: string | null;
  xp: number;
  level: number;
  stampCount: number;
  checkinCount: number;
  activeSessionCount: number;
  dolls: { tokenId: string; productId: string; name: string; claimedAt: string }[];
  requests: { id: string; code: string; type: string; status: string; createdAt: string }[];
}

export interface StaffListItem {
  id: string;
  username: string;
  displayName: string;
  email: string | null;
  role: 'Admin' | 'Manager';
  isActive: boolean;
  isLockedOut: boolean;
  totpEnabled: boolean;
  mustChangePassword: boolean;
  createdAt: string;
  lastLoginAt: string | null;
}

export interface StaffSessionItem { id: string; createdAt: string; lastSeenAt: string; expiresAt: string; ip: string | null; userAgent: string | null }

export type UserListParams = { search?: string; status?: UserStatus; provider?: UserProvider; hasDoll?: boolean; from?: string; to?: string; sort?: string; dir?: 'asc' | 'desc'; page?: number; pageSize?: number };

const toQS = (o: Record<string, unknown>) =>
  Object.entries(o).filter(([, v]) => v !== undefined && v !== null && v !== '').map(([k, v]) => `${encodeURIComponent(k)}=${encodeURIComponent(String(v))}`).join('&');

export const adminUsersApi = {
  list(params: UserListParams = {}) {
    const qs = toQS(params);
    return adminFetch<UserListResponse>(`/admin/users${qs ? '?' + qs : ''}`);
  },
  exportPath(params: UserListParams = {}) {
    const { search, status, provider, hasDoll, from, to } = params;
    const qs = toQS({ search, status, provider, hasDoll, from, to });
    return `/admin/users/export.csv${qs ? '?' + qs : ''}`;
  },
  detail(id: string) { return adminFetch<UserDetail>(`/admin/users/${id}`); },
  create(body: { email: string; fullName?: string; sendInvite?: boolean }) {
    return adminFetch<{ id: string; email: string }>('/admin/users', { method: 'POST', json: body });
  },
  update(id: string, body: { fullName?: string; email?: string }) {
    return adminFetch<{ id: string }>(`/admin/users/${id}`, { method: 'PATCH', json: body });
  },
  lock(id: string, reason: string) {
    return adminFetch<{ id: string; revoked: number }>(`/admin/users/${id}/lock`, { method: 'POST', json: { reason } });
  },
  unlock(id: string) { return adminFetch<{ id: string }>(`/admin/users/${id}/unlock`, { method: 'POST' }); },
  delete(id: string) { return adminFetch<{ id: string; revoked: number }>(`/admin/users/${id}`, { method: 'DELETE' }); },
  restore(id: string) { return adminFetch<{ id: string }>(`/admin/users/${id}/restore`, { method: 'POST' }); },
  revokeSessions(id: string) { return adminFetch<{ id: string; revoked: number }>(`/admin/users/${id}/revoke-sessions`, { method: 'POST' }); },
  verifyEmail(id: string) { return adminFetch<{ id: string }>(`/admin/users/${id}/verify-email`, { method: 'PATCH' }); },
  anonymize(id: string) { return adminFetch<{ id: string }>(`/admin/users/${id}/anonymize`, { method: 'POST', json: { confirm: 'XOA VINH VIEN' } }); },
  resendVerification(id: string) { return adminFetch<{ id: string }>(`/admin/users/${id}/resend-verification`, { method: 'POST' }); },
  sendReset(id: string) { return adminFetch<{ id: string }>(`/admin/users/${id}/send-password-reset`, { method: 'POST' }); },
  detachDoll(id: string, tokenId: string, reason: string) {
    return adminFetch<{ id: string; tokenId: string }>(`/admin/users/${id}/dolls/${tokenId}`, { method: 'DELETE', json: { reason } });
  },
  // list API
  listStaff() { return adminFetch<{ items: StaffListItem[]; total: number }>('/admin/staff'); },
  createStaff(body: { username: string; displayName?: string; email?: string; role: 'Admin' | 'Manager' }) {
    return adminFetch<{ id: string; username: string; temporaryPassword: string }>('/admin/staff', { method: 'POST', json: body });
  },
  updateStaff(id: string, body: { displayName?: string; email?: string; role?: 'Admin' | 'Manager'; isActive?: boolean }) {
    return adminFetch<{ id: string }>(`/admin/staff/${id}`, { method: 'PATCH', json: body });
  },
  resetStaffPassword(id: string) {
    return adminFetch<{ id: string; temporaryPassword: string }>(`/admin/staff/${id}/reset-password`, { method: 'POST' });
  },
  resetStaffTotp(id: string) { return adminFetch<{ id: string }>(`/admin/staff/${id}/reset-2fa`, { method: 'POST' }); },
  unlockStaff(id: string) { return adminFetch<{ id: string }>(`/admin/staff/${id}/unlock`, { method: 'POST' }); },
  staffSessions(id: string) { return adminFetch<{ items: StaffSessionItem[]; total: number }>(`/admin/staff/${id}/sessions`); },
  revokeStaffSessions(id: string) { return adminFetch<{ id: string; revoked: number }>(`/admin/staff/${id}/revoke-sessions`, { method: 'POST' }); },
};