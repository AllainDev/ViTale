/**
 * V14 — Helper thuần: auto-fill form Liên hệ từ DollsPage (?topic= + sessionStorage ASK_DOLL_STORAGE_KEY).
 * Trả form MỚI — không mutate input.
 */

import type { ContactFormState, RequestType } from './contact/contactForm';

export const ASK_DOLL_STORAGE_KEY = 'vitale:askDoll';

/** Map slug → tên hiển thị trong message. Hiện chỉ Nàng Tấm. */
function dollDisplayName(slug: string): string {
  if (slug === 'nang-tam') return 'Nàng Tấm';
  return slug;
}

/** topic cũ ('product') vẫn còn được gọi — đã map sang `ProductQuestion` ở contactForm.ts. */
export function applyAskAutoFill(
  form: ContactFormState,
  topic: RequestType | null,
  dollSlug: string | null,
  askMessageTemplate: string,
  orderMessageTemplate: string = askMessageTemplate,
): ContactFormState {
  // V3-15: "Liên hệ mua" ⇒ ?type=order&doll=<slug> — loại Đặt mua + chọn sẵn búp bê.
  if (topic !== 'ProductQuestion' && topic !== 'Order') return form;
  let next: ContactFormState = form.type === topic ? form : { ...form, type: topic };
  if (dollSlug && !next.productSlug) next = { ...next, productSlug: dollSlug };
  if (dollSlug && form.message.trim() === '') {
    const tmpl = topic === 'Order' ? orderMessageTemplate : askMessageTemplate;
    next = { ...next, message: tmpl.replace('{name}', dollDisplayName(dollSlug)) };
  }
  return next;
}