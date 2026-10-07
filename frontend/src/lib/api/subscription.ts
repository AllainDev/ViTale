import type { QuotaStatus } from './quota';

export type SubscriptionStatus = {
  isActive: boolean;
  plan: 'Monthly' | 'Yearly' | null;
  status: 'Pending' | 'Active' | 'Expired' | 'Cancelled';
  startedAt: string | null;
  expiresAt: string | null;
  cancelledAt: string | null;
  createdByAdmin: boolean;
};

const BASE_URL = process.env.NEXT_PUBLIC_API_URL ?? '';

export async function getSubscriptionStatus(): Promise<SubscriptionStatus | null> {
  const res = await fetch(`${BASE_URL}/api/v1/subscription/status`, {
    credentials: 'include',
  });
  if (res.status === 404) return null;
  if (!res.ok) throw new Error(`Failed to fetch subscription status: ${res.status}`);
  return res.json();
}

export async function cancelSubscription(): Promise<void> {
  const res = await fetch(`${BASE_URL}/api/v1/subscription/cancel`, {
    method: 'POST',
    credentials: 'include',
  });
  if (!res.ok && res.status !== 204) {
    throw new Error(`Failed to cancel subscription: ${res.status}`);
  }
}

export function isPremiumFromQuota(status: QuotaStatus): boolean {
  return status.isPremium;
}