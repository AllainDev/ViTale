/**
 * P07 — Logic auto-fill form Liên hệ khi vào với ?topic=product&doll=<slug>.
 *
 * Helper `applyAskAutoFill` tách ra trong `contactAutoFill.ts` để test dễ
 * (Canvas.tsx có nhiều provider, mount nặng).
 */
import { applyAskAutoFill, ASK_DOLL_STORAGE_KEY } from './contactAutoFill';
import type { ContactFormState } from './contact/contactForm';
import { en } from '../lib/locales/en';

const ASK_MESSAGE_TEMPLATE = en.dolls.askMessage;

describe('applyAskAutoFill (P07)', () => {
  it('topic=product + doll=nang-tam → type=product, message chứa "Nàng Tấm"', () => {
    const next = applyAskAutoFill(
      { name: '', email: '', phone: '', contactChannel: 'email' as const, message: '', type: 'Other' as const, productSlug: '', quantity: 1, deliveryPlace: '', desiredDate: '', accountEmail: '', website: '' } satisfies ContactFormState,
      'ProductQuestion',
      'nang-tam',
      ASK_MESSAGE_TEMPLATE,
    );
    expect(next.type).toBe('ProductQuestion');
    expect(next.message).toContain('Nàng Tấm');
  });

  it('không có doll → KHÔNG tự động điền message', () => {
    const next = applyAskAutoFill(
      { name: '', email: '', phone: '', contactChannel: 'email' as const, message: '', type: 'Other' as const, productSlug: '', quantity: 1, deliveryPlace: '', desiredDate: '', accountEmail: '', website: '' } satisfies ContactFormState,
      'ProductQuestion',
      null,
      ASK_MESSAGE_TEMPLATE,
    );
    expect(next.type).toBe('ProductQuestion');
    expect(next.message).toBe('');
  });

  it('không có topic=product → KHÔNG đổi type, KHÔNG đổi message', () => {
    const next = applyAskAutoFill(
      { name: '', email: '', phone: '', contactChannel: 'email' as const, message: '', type: 'Other' as const, productSlug: '', quantity: 1, deliveryPlace: '', desiredDate: '', accountEmail: '', website: '' } satisfies ContactFormState,
      'Other',
      'nang-tam',
      ASK_MESSAGE_TEMPLATE,
    );
    expect(next.type).toBe('Other');
    expect(next.message).toBe('');
  });

  it('user đã gõ message rồi → KHÔNG ghi đè', () => {
    const next = applyAskAutoFill(
      { name: '', email: '', phone: '', contactChannel: 'email' as const, message: 'Tôi muốn hỏi về giá', type: 'Other' as const, productSlug: '', quantity: 1, deliveryPlace: '', desiredDate: '', accountEmail: '', website: '' } satisfies ContactFormState,
      'ProductQuestion',
      'nang-tam',
      ASK_MESSAGE_TEMPLATE,
    );
    expect(next.message).toBe('Tôi muốn hỏi về giá');
    expect(next.type).toBe('ProductQuestion'); // type vẫn đổi
  });

  it('V3-15: type=order + doll ⇒ loại Đặt mua, chọn sẵn búp bê, câu đặt mua', () => {
    const next = applyAskAutoFill(
      { name: '', email: '', phone: '', contactChannel: 'email' as const, message: '', type: 'Other' as const, productSlug: '', quantity: 1, deliveryPlace: '', desiredDate: '', accountEmail: '', website: '' } satisfies ContactFormState,
      'Order',
      'nang-tam',
      ASK_MESSAGE_TEMPLATE,
      en.dolls.orderMessage,
    );
    expect(next.type).toBe('Order');
    expect(next.productSlug).toBe('nang-tam');
    expect(next.message).toBe("Hi ViTale, I'd like to order Nàng Tấm.");
  });

  it('sessionStorage lưu key đúng', () => {
    sessionStorage.setItem(ASK_DOLL_STORAGE_KEY, 'nang-tam');
    expect(sessionStorage.getItem(ASK_DOLL_STORAGE_KEY)).toBe('nang-tam');
    sessionStorage.removeItem(ASK_DOLL_STORAGE_KEY);
    expect(sessionStorage.getItem(ASK_DOLL_STORAGE_KEY)).toBeNull();
  });
});

afterEach(() => sessionStorage.clear());