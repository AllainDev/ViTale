import { format, tr } from './i18n';

/**
 * V4-03: một nơi duy nhất đổi lỗi auth của API thành câu cho khách, theo ngôn ngữ trang.
 * Lỗi do người dùng ⇒ nói rõ cần làm gì; lỗi server / mã lạ ⇒ một câu chung, KHÔNG hiện `message` của server.
 * Lỗi API: `{ errorCode, message, details? }`; rate limiter: `{ errorCode: "RATE_LIMIT_EXCEEDED", retryAfterSeconds }`.
 * Mã OAuth (`?error=` trên /auth/callback, chữ thường) cũng đi qua đây.
 */
type Lang = 'en' | 'vi';
type Data = Record<string, unknown>;

const asObject = (data: unknown): Data => (data && typeof data === 'object' ? (data as Data) : {});

/** Đọc `errorCode`; dữ liệu cũ dạng `{ code }` vẫn đọc được. */
export function authErrorCode(data: unknown): string | undefined {
  const d = asObject(data);
  const code = d.errorCode ?? d.code;
  return typeof code === 'string' ? code : undefined;
}

/** `status` 0 = fetch ném lỗi (mất mạng). */
export function authErrorMessage(status: number, data: unknown, lang: Lang): string {
  const m = tr(lang).authErrors;
  if (status === 0) return m.NETWORK;
  if (status >= 500) return m.GENERIC;

  const d = asObject(data);
  const code = authErrorCode(d);

  if (code === 'RATE_LIMIT_EXCEEDED') {
    const seconds = d.retryAfterSeconds ?? asObject(d.details).retryAfterSeconds;
    return format(m.RATE_LIMIT_EXCEEDED, { seconds: typeof seconds === 'number' ? seconds : 60 });
  }

  if (code === 'VALIDATION_ERROR') {
    const fields = Object.keys(asObject(asObject(d.details).fields));
    if (fields.includes('email')) return m.AUTH_EMAIL_INVALID;
    if (fields.includes('password') || fields.includes('newPassword')) return m.FIELD_PASSWORD;
    if (fields.includes('fullName')) return m.FIELD_FULLNAME;
    return m.FIELD_OTHER;
  }

  // Mã OAuth luôn chữ thường; mã lạ ⇒ câu chung của đăng nhập Google/Facebook.
  const oauth = tr(lang).authMsg.oauthErrors as Record<string, string>;
  if (code && /^[a-z_]+$/.test(code)) return oauth[code] ?? oauth.generic;

  const byCode = m as unknown as Record<string, string>;
  return code && /^[A-Z_]+$/.test(code) && byCode[code] ? byCode[code] : m.GENERIC;
}
