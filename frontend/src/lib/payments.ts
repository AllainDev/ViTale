import { ApiError, request } from './api';
import { authErrorMessage } from './authErrors';
import { tr } from './i18n';

/** V4-18: API mua Premium (docs/v4/10-THANH-TOAN-PREMIUM.md mục 6). Lỗi ⇒ ApiError (status + code + details). */
export type OfferReason = 'LOGIN_REQUIRED' | 'EMAIL_UNVERIFIED' | 'OWNS_DOLL' | null;
export interface Offer {
  enabled: boolean;
  priceUsd: string;
  priceVnd: number;
  days: number;
  eligible: boolean;
  reason: OfferReason;
  premiumUntil: string | null;
  premiumDailyLimit: number;
}
export type OrderStatus = 'pending' | 'expired' | 'cancelled' | 'failed' | 'underpaid' | 'paid' | 'refunded' | 'reversed';
export interface OrderState { code: string; provider: 'paypal' | 'sepay'; status: OrderStatus; premiumUntil: string | null }
export interface QrOrder {
  code: string;
  amount: number;
  bankName: string;
  accountNo: string;
  accountName: string | null;
  content: string;
  qrImageUrl: string;
  expiresAt: string;
}
type Lang = 'en' | 'vi';

const post = <T,>(path: string, body?: unknown) =>
  request<T>(path, { method: 'POST', body: body === undefined ? undefined : JSON.stringify(body) });
const enc = encodeURIComponent;

export const getOffer = () => request<Offer>('/payments/offer', { cache: 'no-store' });
export const createPayPalOrder = (consent: boolean, language: Lang) =>
  post<{ code: string; approveUrl: string }>('/payments/paypal/orders', { consent, language });
export const capturePayPal = (code: string) => post<OrderState>(`/payments/paypal/orders/${enc(code)}/capture`);
export const cancelPayPal = (code: string) => post<OrderState>(`/payments/paypal/orders/${enc(code)}/cancel`);
export const createQrOrder = (consent: boolean, language: Lang) => post<QrOrder>('/payments/vietqr/orders', { consent, language });
export const getOrder = (code: string) => request<OrderState>(`/payments/orders/${enc(code)}`, { cache: 'no-store' });
/** 204 ⇒ null (không có đơn đã trả chưa chiếu hiệu ứng). */
export const getUnseen = async () => (await request<OrderState | undefined>('/payments/orders/unseen', { cache: 'no-store' })) ?? null;
export const markSeen = (code: string) => post<void>(`/payments/orders/${enc(code)}/seen`);

/** Offer dùng cho nút "Nâng cấp" — cache trong module 5 phút; lỗi ⇒ null (giữ hành vi cũ). */
let offerCache: { at: number; value: Offer | null } | null = null;
export async function getOfferCached(now = Date.now()): Promise<Offer | null> {
  if (offerCache && now - offerCache.at < 5 * 60_000) return offerCache.value;
  const value = await getOffer().catch(() => null);
  offerCache = { at: now, value };
  return value;
}
export const resetOfferCache = () => { offerCache = null; };

/** Câu cho khách theo bộ thông báo V4-03; PayPal lỗi (502) có câu riêng thay vì câu chung của lỗi server. */
export function paymentErrorMessage(err: unknown, lang: Lang): string {
  if (err instanceof ApiError) {
    if (err.code === 'PAYMENT_PROVIDER_ERROR') return tr(lang).authErrors.PAYMENT_PROVIDER_ERROR;
    return authErrorMessage(err.status, { errorCode: err.code, details: err.details }, lang);
  }
  return authErrorMessage(0, undefined, lang);
}

/** Ngày theo giờ Việt Nam, định dạng theo ngôn ngữ trang (vd. 14/11/2026). */
export const formatPremiumDate = (iso: string, lang: Lang) =>
  new Date(iso).toLocaleDateString(lang === 'vi' ? 'vi-VN' : 'en-GB', { timeZone: 'Asia/Ho_Chi_Minh', day: '2-digit', month: '2-digit', year: 'numeric' });
