import { adminFetch } from './adminApi';

/** V4-20: API trang "Thanh toán" của Manager (backend AdminPaymentsController). */
export interface AdminPaymentOrder {
  code: string; provider: 'paypal' | 'sepay'; status: string; currency: string; amountMinor: number; paidAmountMinor: number | null;
  email: string; createdAt: string; paidAt: string | null; refundedAt: string | null; premiumUntil: string | null; managerNote: string | null;
  /** Gói Premium của đơn còn hiệu lực — đơn đã hoàn (webhook PayPal) vẫn thu hồi được (FINDINGS V4-015). */
  premiumActive: boolean;
}
export interface AdminPaymentEvent {
  id: string; provider: 'paypal' | 'sepay'; providerEventId: string; eventType: string; outcome: string;
  amountMinor: number | null; currency: string | null; content: string | null; orderCode: string | null; receivedAt: string;
}
export interface Paged<T> { items: T[]; total: number; page: number; pageSize: number }
export interface RefundQuote { daysUsed: number; amountMinor: number; currency: string; within14Days: boolean }
export interface OrderFilter { status?: string; provider?: string; from?: string; to?: string; q?: string; page?: number; pageSize?: number }

export const ORDER_STATUS_LABEL: Record<string, string> = {
  pending: 'Chờ trả', expired: 'Hết hạn', cancelled: 'Đã huỷ', failed: 'Lỗi', underpaid: 'Thiếu tiền',
  paid: 'Đã trả', refunded: 'Đã hoàn tiền', reversed: 'Bị rút lại',
};
export const PROVIDER_LABEL: Record<string, string> = { paypal: 'PayPal', sepay: 'Chuyển khoản' };
export const OUTCOME_LABEL: Record<string, string> = {
  unmatched: 'Chưa khớp', underpaid: 'Thiếu tiền', duplicate_payment: 'Chuyển trùng', resolved: 'Đã xử lý',
};
/** Kích hoạt tay được (mục 4.3). */
export const GRANTABLE = ['pending', 'expired', 'underpaid'];

/** 499 USD-cent ⇒ "4.99 USD"; 100000 VND ⇒ "100.000 đ". */
export function formatMinor(minor: number, currency: string): string {
  return currency === 'USD' ? `${(minor / 100).toFixed(2)} USD` : `${new Intl.NumberFormat('vi-VN').format(minor)} đ`;
}

const qs = (params: object) => {
  const p = new URLSearchParams();
  for (const [k, v] of Object.entries(params)) if (v !== undefined && v !== '' && v !== null) p.set(k, String(v));
  const s = p.toString();
  return s ? `?${s}` : '';
};
const enc = encodeURIComponent;

export const adminPaymentsApi = {
  orders: (f: OrderFilter) => adminFetch<Paged<AdminPaymentOrder>>(`/admin/payments/orders${qs(f)}`),
  events: (status: 'open' | 'all', page: number, pageSize: number) =>
    adminFetch<Paged<AdminPaymentEvent>>(`/admin/payments/events${qs({ status, page, pageSize })}`),
  grant: (code: string, note: string) => adminFetch(`/admin/payments/orders/${enc(code)}/grant`, { method: 'POST', json: { note } }),
  assign: (id: string, body: { code?: string; email?: string; note: string }) =>
    adminFetch(`/admin/payments/events/${enc(id)}/assign`, { method: 'POST', json: body }),
  refundQuote: (code: string) => adminFetch<RefundQuote>(`/admin/payments/orders/${enc(code)}/refund-quote`),
  refunded: (code: string, note: string, revokePremium: boolean) =>
    adminFetch(`/admin/payments/orders/${enc(code)}/refunded`, { method: 'POST', json: { note, revokePremium } }),
  resolve: (id: string, note: string) => adminFetch(`/admin/payments/events/${enc(id)}/resolve`, { method: 'POST', json: { note } }),
};
