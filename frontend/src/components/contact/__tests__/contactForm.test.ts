import { describe, expect, it } from '@jest/globals';
import { emptyContactForm, toRequestBody, topicToType, todayIsoVN, validateContact, type ContactFormState } from '../contactForm';

const base = (): ContactFormState => ({
  ...emptyContactForm,
  name: 'Anna', email: 'anna@example.com', message: 'Xin chào, mình muốn hỏi về búp bê Nàng Tấm.',
  productSlug: 'nang-tam', quantity: 2, deliveryPlace: 'Hotel X, Hoan Kiem, Hanoi',
  desiredDate: todayIsoVN(), contactChannel: 'email',
});

describe('contactForm.validate', () => {
  it('Order thiếu nơi nhận ⇒ lỗi deliveryPlace', () => {
    const f = base(); f.deliveryPlace = 'ab'; f.type = 'Order';
    const e = validateContact(f, todayIsoVN());
    expect(e.deliveryPlace).toBe(true);
  });

  it('whatsapp thiếu phone ⇒ lỗi phone', () => {
    const f = base(); f.contactChannel = 'whatsapp'; f.phone = '';
    expect(validateContact(f, todayIsoVN()).phone).toBe(true);
    f.phone = '+44 7700 900123';
    expect(validateContact(f, todayIsoVN()).phone).toBeUndefined();
  });

  it('message 9 ký tự ⇒ lỗi', () => {
    const f = base(); f.message = '123456789';
    expect(validateContact(f, todayIsoVN()).message).toBe(true);
  });

  it('ngày quá khứ ⇒ lỗi', () => {
    const f = base(); f.type = 'Order'; f.desiredDate = '2020-01-01';
    expect(validateContact(f, todayIsoVN()).desiredDate).toBe(true);
  });

  it('Order đầy đủ hợp lệ ⇒ rỗng', () => {
    const today = todayIsoVN();
    const f: OrderFormState = { ...base(), type: 'Order', deliveryPlace: 'Khách sạn Hilton Hanoi Opera', desiredDate: today };
    expect(validateContact(f, today)).toEqual({});
  });
});

describe('contactForm.toRequestBody', () => {
  it('ProductQuestion KHÔNG có quantity', () => {
    const f = base(); f.type = 'ProductQuestion'; f.productSlug = 'nang-tam';
    const body = toRequestBody(f, 'vi');
    expect(body).not.toHaveProperty('quantity');
    expect(body).not.toHaveProperty('deliveryPlace');
    expect(body.productSlug).toBe('nang-tam');
  });

  it('AccountSupport dùng email làm accountEmail khi trống', () => {
    const f = base(); f.type = 'AccountSupport'; f.accountEmail = '';
    const body = toRequestBody(f, 'en');
    expect(body.accountEmail).toBe('anna@example.com');
  });
});

describe('topicToType', () => {
  it('map topic cũ sang loại mới', () => {
    expect(topicToType('product')).toBe('ProductQuestion');
    expect(topicToType('order')).toBe('Order');
    expect(topicToType('account')).toBe('AccountSupport');
    expect(topicToType('other')).toBe('Other');
    expect(topicToType(null)).toBeNull();
    expect(topicToType('something')).toBeNull();
  });
});

// Local alias để dùng cho test
type OrderFormState = ContactFormState;