/** V14: form Liên hệ — kiểm giống V13 backend (đủ rồi — server validate lần nữa). */

export type RequestType = 'Order' | 'ProductQuestion' | 'AccountSupport' | 'Other';
export type ContactChannel = 'email' | 'phone' | 'whatsapp' | 'zalo';

export interface ContactFormState {
  type: RequestType;
  name: string;
  email: string;
  phone: string;
  contactChannel: ContactChannel;
  message: string;
  productSlug: string;
  quantity: number;
  deliveryPlace: string;
  desiredDate: string; // 'YYYY-MM-DD' hoặc rỗng
  accountEmail: string;
  website: string; // honeypot — luôn rỗng
}

export const emptyContactForm: ContactFormState = {
  type: 'Other', name: '', email: '', phone: '', contactChannel: 'email',
  message: '', productSlug: '', quantity: 1, deliveryPlace: '', desiredDate: '', accountEmail: '', website: '',
};

export type FieldErrors = Partial<Record<keyof ContactFormState, true>>;

/** V3-16: nhận số VN và số quốc tế (+, khoảng trắng, gạch, ngoặc), 7–20 ký tự. */
export const PHONE_RE = /^\+?[\d\s().-]{7,20}$/;

/** VN hôm nay: en-CA trả YYYY-MM-DD theo timezone VN. */
export const todayIsoVN = () =>
  new Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Ho_Chi_Minh' }).format(new Date());

export function validateContact(f: ContactFormState, todayIso: string): FieldErrors {
  const e: FieldErrors = {};
  if (!f.name.trim()) e.name = true;
  if (!f.email.trim() || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(f.email.trim())) e.email = true;
  if (f.contactChannel !== 'email' && !PHONE_RE.test(f.phone.trim())) e.phone = true;
  if (f.message.trim().length < 10 || f.message.length > 4000) e.message = true;

  if (f.type === 'Order') {
    if (!f.productSlug) e.productSlug = true;
    if (!Number.isInteger(f.quantity) || f.quantity < 1 || f.quantity > 50) e.quantity = true;
    if (f.deliveryPlace.trim().length < 5 || f.deliveryPlace.length > 300) e.deliveryPlace = true;
    if (f.desiredDate && f.desiredDate < todayIso) e.desiredDate = true;
  }
  return e;
}

/** Body gửi API: chỉ kèm trường thuộc loại đó. */
export function toRequestBody(f: ContactFormState, language: 'en' | 'vi'): Record<string, unknown> {
  const body: Record<string, unknown> = {
    type: f.type,
    name: f.name.trim(),
    email: f.email.trim().toLowerCase(),
    phone: f.phone.trim() || null,
    contactChannel: f.contactChannel,
    language,
    message: f.message.trim(),
    website: f.website,
  };
  if (f.type === 'Order') {
    body.productSlug = f.productSlug.trim().toLowerCase();
    body.quantity = f.quantity;
    body.deliveryPlace = f.deliveryPlace.trim();
    body.desiredDate = f.desiredDate || null;
  } else if (f.type === 'ProductQuestion') {
    if (f.productSlug.trim()) body.productSlug = f.productSlug.trim().toLowerCase();
  } else if (f.type === 'AccountSupport') {
    body.accountEmail = f.accountEmail.trim() || f.email.trim();
  }
  return body;
}

/** Map ?topic= cũ/mới sang loại mới (V14). */
export function topicToType(topic: string | null): RequestType | null {
  switch (topic) {
    case 'product': return 'ProductQuestion';
    case 'order': return 'Order';
    case 'account': return 'AccountSupport';
    case 'other': return 'Other';
    default: return null;
  }
}