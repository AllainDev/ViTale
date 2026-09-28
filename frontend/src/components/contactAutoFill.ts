/**
 * P07 — Helper thuần: auto-fill form Liên hệ khi user bấm "Ask about this doll" từ trang DollDetail.
 * Tách ra khỏi Canvas.tsx để test dễ (Canvas có nhiều provider).
 *
 * Quy ước:
 *  - topic='product' → đổi type thành 'product' (nếu chưa phải).
 *  - dollSlug có + message hiện đang rỗng → điền template askMessage với tên doll.
 *  - User đã gõ message → KHÔNG ghi đè.
 */

export type ContactForm = {
  name: string;
  email: string;
  type: string;
  message: string;
};

/** Map slug → tên hiển thị trong message. Hiện chỉ Nàng Tấm. */
function dollDisplayName(slug: string): string {
  if (slug === 'nang-tam') return 'Nàng Tấm';
  return slug;
}

export const ASK_DOLL_STORAGE_KEY = 'vitale:askDoll';

/**
 * Trả form MỚI — không mutate input. Gọi sau khi user đã vào màn Liên hệ.
 *
 * @param form Form hiện tại.
 * @param topic Lấy từ `?topic=` (vd 'product').
 * @param dollSlug Lấy từ `sessionStorage[ASK_DOLL_STORAGE_KEY]`.
 * @param askMessageTemplate `t.dolls.askMessage` (chuỗi có chứa `{name}`).
 */
export function applyAskAutoFill(
  form: ContactForm,
  topic: string | null,
  dollSlug: string | null,
  askMessageTemplate: string,
): ContactForm {
  let next = form;

  if (topic === 'product' && form.type !== 'product') {
    next = { ...next, type: 'product' };
  }

  if (topic === 'product' && dollSlug && form.message.trim() === '') {
    const tmpl = askMessageTemplate.replace('{name}', dollDisplayName(dollSlug));
    next = { ...next, message: tmpl };
  }

  return next;
}