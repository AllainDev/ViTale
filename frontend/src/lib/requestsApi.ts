export interface CreateRequestInput {
  type: 'Order' | 'ProductQuestion' | 'AccountSupport' | 'Other';
  name: string;
  email: string;
  phone?: string | null;
  contactChannel: 'email' | 'phone' | 'whatsapp' | 'zalo';
  language: 'en' | 'vi';
  message: string;
  productSlug?: string | null;
  quantity?: number | null;
  deliveryPlace?: string | null;
  desiredDate?: string | null; // ISO 'YYYY-MM-DD'
  accountEmail?: string | null;
  website?: string; // honeypot
}

export interface CreateRequestResponse {
  code: string;
}

const RAW = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
const BASE = RAW.endsWith('/api/v1') ? RAW : `${RAW}/api/v1`;

export class RequestApiError extends Error {
  constructor(public status: number, public code: string, message: string, public details?: Record<string, unknown>) {
    super(message);
    this.name = 'RequestApiError';
  }
}

/** V14: công khai — không cần staff cookie. Backend đã rate-limit 5/600s/IP (V13). */
export const requestsApi = {
  async create(input: CreateRequestInput): Promise<CreateRequestResponse> {
    const res = await fetch(`${BASE}/requests`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(input),
      credentials: 'include',
    });
    if (!res.ok) {
      const err = (await res.json().catch(() => ({}))) as Record<string, unknown>;
      throw new RequestApiError(res.status, (err.errorCode as string) ?? 'UNKNOWN', (err.error as string) ?? 'Request failed', err.details as Record<string, unknown> | undefined);
    }
    return (await res.json()) as CreateRequestResponse;
  },
};