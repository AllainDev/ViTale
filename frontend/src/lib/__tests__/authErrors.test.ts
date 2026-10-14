import { authErrorCode, authErrorMessage } from '../authErrors';

const CODES = [
  'AUTH_INVALID_CREDENTIALS', 'AUTH_EMAIL_NOT_VERIFIED', 'AUTH_ACCOUNT_LOCKED', 'AUTH_EMAIL_TAKEN',
  'AUTH_EMAIL_INVALID', 'AUTH_EMAIL_DOMAIN_INVALID', 'AUTH_TOKEN_INVALID', 'AUTH_SOCIAL_ONLY', 'RATE_LIMIT_EXCEEDED',
];
const OAUTH = ['email_required', 'email_unverified', 'access_denied', 'auth_failed', 'remote_failure', 'no_claims', 'missing_id'];

describe('authErrorMessage', () => {
  const generic = { en: authErrorMessage(500, {}, 'en'), vi: authErrorMessage(500, {}, 'vi') };

  it.each([...CODES, ...OAUTH])('%s ⇒ EN và VI khác rỗng, khác nhau, không phải câu chung', (code) => {
    const status = code === 'RATE_LIMIT_EXCEEDED' ? 429 : 400;
    const en = authErrorMessage(status, { errorCode: code }, 'en');
    const vi = authErrorMessage(status, { errorCode: code }, 'vi');
    expect(en).toBeTruthy();
    expect(vi).toBeTruthy();
    expect(en).not.toBe(vi);
    expect(en).not.toBe(generic.en);
    expect(vi).not.toBe(generic.vi);
  });

  it('500 kèm message của server ⇒ câu chung, không lộ chi tiết', () => {
    const data = { errorCode: 'INTERNAL_ERROR', message: 'NullReferenceException at Foo' };
    expect(authErrorMessage(500, data, 'en')).toBe('Something went wrong on our side. Please try again later.');
    expect(authErrorMessage(500, data, 'vi')).toBe('Hệ thống đang bận, vui lòng thử lại sau.');
    expect(authErrorMessage(500, data, 'en')).not.toContain('Null');
  });

  it.each(['AI_SERVICE_UNAVAILABLE', 'SOMETHING_NEW', undefined])('mã lạ %s ⇒ câu chung', (code) => {
    expect(authErrorMessage(400, { errorCode: code }, 'vi')).toBe(generic.vi);
  });

  it('RATE_LIMIT_EXCEEDED ⇒ chèn số giây (thiếu ⇒ 60)', () => {
    expect(authErrorMessage(429, { errorCode: 'RATE_LIMIT_EXCEEDED', retryAfterSeconds: 42 }, 'en')).toContain('42');
    expect(authErrorMessage(429, { errorCode: 'RATE_LIMIT_EXCEEDED', details: { retryAfterSeconds: 7 } }, 'vi')).toContain('7');
    expect(authErrorMessage(429, { errorCode: 'RATE_LIMIT_EXCEEDED' }, 'vi')).toContain('60');
  });

  it('mất mạng (status 0) ⇒ câu kiểm tra kết nối', () => {
    expect(authErrorMessage(0, undefined, 'en')).toBe("Can't connect. Check your internet and try again.");
  });

  it('VALIDATION_ERROR ⇒ câu theo trường, không hiện chuỗi tiếng Anh thô của server', () => {
    const v = (fields: Record<string, string[]>) =>
      authErrorMessage(400, { errorCode: 'VALIDATION_ERROR', details: { fields } }, 'vi');
    expect(v({ email: ['Invalid email format'] })).toBe(authErrorMessage(400, { errorCode: 'AUTH_EMAIL_INVALID' }, 'vi'));
    expect(v({ password: ['Password must contain at least one number'] })).toBe('Mật khẩu chưa đạt các yêu cầu bên dưới.');
    expect(v({ newPassword: ['x'] })).toBe('Mật khẩu chưa đạt các yêu cầu bên dưới.');
    expect(v({ fullName: ['Full name is required'] })).toBe('Vui lòng nhập họ tên (2–100 ký tự).');
    expect(v({ token: ['x'] })).toBe('Thông tin chưa hợp lệ, vui lòng kiểm tra lại.');
    expect(v({ password: ['Password must contain at least one number'] })).not.toContain('Password');
  });
});

describe('authErrorCode', () => {
  it('đọc errorCode, dự phòng dữ liệu cũ dạng { code }', () => {
    expect(authErrorCode({ errorCode: 'A' })).toBe('A');
    expect(authErrorCode({ code: 'B' })).toBe('B');
    expect(authErrorCode(null)).toBeUndefined();
  });
});
