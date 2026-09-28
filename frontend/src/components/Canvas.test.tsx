/**
 * P07 — Logic auto-fill form Liên hệ khi vào với ?topic=product&doll=<slug>.
 *
 * Helper `applyAskAutoFill` tách ra trong `contactAutoFill.ts` để test dễ
 * (Canvas.tsx có nhiều provider, mount nặng).
 */
import { applyAskAutoFill, ASK_DOLL_STORAGE_KEY } from './contactAutoFill';
import { en } from '../lib/locales/en';

const ASK_MESSAGE_TEMPLATE = en.dolls.askMessage;

describe('applyAskAutoFill (P07)', () => {
  it('topic=product + doll=nang-tam → type=product, message chứa "Nàng Tấm"', () => {
    const next = applyAskAutoFill(
      { name: '', email: '', type: 'general', message: '' },
      'product',
      'nang-tam',
      ASK_MESSAGE_TEMPLATE,
    );
    expect(next.type).toBe('product');
    expect(next.message).toContain('Nàng Tấm');
  });

  it('không có doll → KHÔNG tự động điền message', () => {
    const next = applyAskAutoFill(
      { name: '', email: '', type: 'general', message: '' },
      'product',
      null,
      ASK_MESSAGE_TEMPLATE,
    );
    expect(next.type).toBe('product');
    expect(next.message).toBe('');
  });

  it('không có topic=product → KHÔNG đổi type, KHÔNG đổi message', () => {
    const next = applyAskAutoFill(
      { name: '', email: '', type: 'general', message: '' },
      'general',
      'nang-tam',
      ASK_MESSAGE_TEMPLATE,
    );
    expect(next.type).toBe('general');
    expect(next.message).toBe('');
  });

  it('user đã gõ message rồi → KHÔNG ghi đè', () => {
    const next = applyAskAutoFill(
      { name: '', email: '', type: 'general', message: 'Tôi muốn hỏi về giá' },
      'product',
      'nang-tam',
      ASK_MESSAGE_TEMPLATE,
    );
    expect(next.message).toBe('Tôi muốn hỏi về giá');
    expect(next.type).toBe('product'); // type vẫn đổi
  });

  it('sessionStorage lưu key đúng', () => {
    sessionStorage.setItem(ASK_DOLL_STORAGE_KEY, 'nang-tam');
    expect(sessionStorage.getItem(ASK_DOLL_STORAGE_KEY)).toBe('nang-tam');
    sessionStorage.removeItem(ASK_DOLL_STORAGE_KEY);
    expect(sessionStorage.getItem(ASK_DOLL_STORAGE_KEY)).toBeNull();
  });
});

afterEach(() => sessionStorage.clear());