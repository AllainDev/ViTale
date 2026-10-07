export type QuotaStatus = {
  used: number;
  limit: number;
  remaining: number;
  windowStartedAt: string | null;
  windowResetsAt: string | null;
  isPremium: boolean;
  isRegistered: boolean;
  isAnonymous: boolean;
};

export type GreetingResponse = {
  message: string;
  sessionId: string | null;
};

const BASE_URL = process.env.NEXT_PUBLIC_API_URL ?? '';

export async function getQuotaStatus(): Promise<QuotaStatus> {
  const res = await fetch(`${BASE_URL}/api/v1/quota/status`, {
    credentials: 'include',
  });
  if (!res.ok) throw new Error(`Failed to fetch quota status: ${res.status}`);
  return res.json();
}

/**
 * Plan 3 / Task 1: ephemeral upsell greeting when quota exhausted.
 * Backend does NOT persist this conversation; UI should display it as a
 * transient assistant bubble (see ChatContext.requestGreeting).
 */
export async function getQuotaGreeting(): Promise<GreetingResponse> {
  const res = await fetch(`${BASE_URL}/api/v1/quota/greeting`, {
    method: 'POST',
    credentials: 'include',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ language: 'vi' }),
  });
  if (!res.ok) throw new Error(`Failed to fetch greeting: ${res.status}`);
  return res.json();
}