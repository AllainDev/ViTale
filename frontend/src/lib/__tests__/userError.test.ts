import { ApiError } from '../api';
import { userMessage, shortTrace } from '../userError';
import { dict } from '../i18n';

describe('shortTrace', () => {
  it('rỉêt 8 ký tự hex đầu của traceId', () => {
    expect(shortTrace('00-4f2a9c1b8e1234567890abcdef-01')).toBe('4F2A9C1B');
  });
  it('trả undefined nếu traceId rỗng', () => {
    expect(shortTrace(undefined)).toBeUndefined();
    expect(shortTrace('')).toBeUndefined();
  });
  it('không có tiền tố 00- vẫn lấy 8 ký tự đầu', () => {
    expect(shortTrace('abcdefgh123')).toBe('ABCDEFGH');
  });
});

describe('userMessage', () => {
  it('ApiError TOKEN_CLAIMED_BY_OTHER → câu VI và EN', () => {
    const e = new ApiError(409, 'x', 'TOKEN_CLAIMED_BY_OTHER');
    expect(userMessage(e, dict.vi)).toBe(dict.vi.errors.TOKEN_CLAIMED_BY_OTHER);
    expect(userMessage(e, dict.en)).toBe(dict.en.errors.TOKEN_CLAIMED_BY_OTHER);
  });

  it('ApiError 500 với INTERNAL_ERROR + traceId → KHÔNG lộ exception gốc', () => {
    const e = new ApiError(500, 'Npgsql exception at ...', 'INTERNAL_ERROR', '00-4f2a9c1b8e1234567890abcdef-01');
    const msg = userMessage(e, dict.vi);
    expect(msg).toContain('4F2A9C1B');
    expect(msg).not.toContain('Npgsql');
  });

  it('ApiError OUT_OF_RANGE với distanceMeters → câu có số đo', () => {
    const e = new ApiError(404, 'x', 'OUT_OF_RANGE', undefined, { distanceMeters: 412.4 });
    const msg = userMessage(e, dict.vi);
    expect(msg).toContain('412');
  });

  it('TypeError (fetch fail) → errors.network', () => {
    expect(userMessage(new TypeError('Failed to fetch'), dict.vi)).toBe(dict.vi.errors.network);
  });

  it('Error bất kỳ → errors.generic', () => {
    expect(userMessage(new Error('boom'), dict.vi)).toBe(dict.vi.errors.generic);
  });
});

describe('i18n errors dictionary', () => {
  // Tất cả mã lỗi trong 01-CONTRACTS A.1 mà khách có thể gặp phải có key ở cả vi và en.
  const codes = [
    'VALIDATION_ERROR', 'UNAUTHORIZED', 'LOGIN_REQUIRED', 'RATE_LIMIT_EXCEEDED', 'NOT_FOUND',
    'TOKEN_INVALID', 'TOKEN_CLAIMED_BY_OTHER', 'TOKEN_REVOKED', 'TOKEN_EXPIRED',
    'DOLL_NOT_READY', 'DOLL_NOT_OWNED', 'GPS_INACCURATE', 'OUT_OF_RANGE', 'MOVING_TOO_FAST',
    'ALREADY_COMPLETED', 'NO_XP_AVAILABLE', 'INVALID_COORDS', 'AI_SERVICE_UNAVAILABLE',
    'INTERNAL_ERROR',
  ];
  for (const code of codes) {
    it(`${code} có key ở vi và en`, () => {
      expect(typeof dict.vi.errors[code as keyof typeof dict.vi.errors]).toBe('string');
      expect(typeof dict.en.errors[code as keyof typeof dict.en.errors]).toBe('string');
    });
  }
});