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
): ContactFormState {
  let next = form;
  if (topic === 'ProductQuestion' && form.type !== 'ProductQuestion') next = { ...next, type: 'ProductQuestion' };
  if (topic === 'ProductQuestion' && dollSlug && form.message.trim() === '') {
    const tmpl = askMessageTemplate.replace('{name}', dollDisplayName(dollSlug));
    next = { ...next, message: tmpl };
  }
  return next;
}