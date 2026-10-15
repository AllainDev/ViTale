import { API_BASE_URL } from './apiBase';
import { reportClientError } from './clientLog';
const BASE = API_BASE_URL;

export class AdminApiError extends Error {
  constructor(public status: number, public code: string, message: string, public traceId?: string, public details?: Record<string, unknown>) {
    super(message);
    this.name = 'AdminApiError';
  }
}

export type StaffRole = 'Admin' | 'Manager';
export interface StaffMe {
  id: string; username: string; displayName: string; email: string | null; role: StaffRole;
  mustChangePassword: boolean; totpEnabled: boolean; sessionExpiresAt: string;
}

type Handlers = { onUnauthenticated?: () => void; onPasswordChangeRequired?: () => void };
let handlers: Handlers = {};
/** StaffContext đăng ký cách xử lý 401/403 toàn cục (chuyển trang). */
export function setAdminApiHandlers(h: Handlers) { handlers = h; }

/** Gọi API admin. path bắt đầu bằng "/admin/...". Body là object ⇒ tự JSON; FormData ⇒ để nguyên. */
export async function adminFetch<T = unknown>(path: string, init: RequestInit & { json?: unknown; raw?: boolean } = {}): Promise<T> {
  const headers = new Headers(init.headers);
  headers.set('X-ViTale-Staff', '1');
  let body = init.body;
  if (init.json !== undefined) { headers.set('Content-Type', 'application/json'); body = JSON.stringify(init.json); }
  const res = await fetch(`${BASE}${path}`, { ...init, body, headers, credentials: 'include', cache: 'no-store' });

  if (!res.ok) {
    const err = await res.json().catch(() => ({} as Record<string, unknown>));
    // Endpoint cũ (trước chuẩn lỗi V01) trả { message } — giữ câu đó cho tới khi V09/V16 làm lại.
    const code = (err.errorCode as string) ?? 'UNKNOWN';
    const isAuthStep = path.startsWith('/admin/auth/login') || path.startsWith('/admin/auth/totp') || path.startsWith('/admin/auth/enroll');
    if (res.status === 401 && !isAuthStep) handlers.onUnauthenticated?.();
    if (res.status === 403 && code === 'PASSWORD_CHANGE_REQUIRED') handlers.onPasswordChangeRequired?.();
    throw new AdminApiError(res.status, code, (err.error as string) ?? (err.message as string) ?? res.statusText, err.traceId as string | undefined, err.details as Record<string, unknown> | undefined);
  }
  if (init.raw) return res as unknown as T;
  if (res.status === 204) return undefined as T;
  const ct = res.headers.get('content-type') ?? '';
  return (ct.includes('application/json') ? await res.json() : await res.text()) as T;
}

/** Tải file (CSV…) từ API admin bằng cookie phiên rồi lưu về máy. */
export async function downloadAdminFile(path: string, fallbackName: string): Promise<void> {
  const res = await adminFetch<Response>(path, { raw: true });
  const name = /filename="?([^";]+)"?/.exec(res.headers.get('content-disposition') ?? '')?.[1] ?? fallbackName;
  const url = URL.createObjectURL(await res.blob());
  const a = document.createElement('a');
  a.href = url; a.download = name; a.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

/** Câu tiếng Việt cho nhân viên (admin chỉ tiếng Việt — D12). Có mã tra cứu khi lỗi máy chủ. */
export function adminErrorText(err: unknown): string {
  if (!(err instanceof AdminApiError)) {
    // V3-02: chỉ lỗi mạng mới là "mất kết nối"; lỗi JS khác phải lộ ra (có mã tra cứu + ghi log) thay vì bị che.
    if (err instanceof TypeError && /fetch|network|load failed/i.test(err.message)) return 'Không kết nối được máy chủ.';
    const ref = Math.random().toString(36).slice(2, 10).toUpperCase();
    const e = err instanceof Error ? err : new Error(String(err));
    reportClientError({ message: `[admin ${ref}] ${e.message}`, stack: e.stack });
    return `Có lỗi hiển thị. Mã tra cứu: ${ref}`;
  }
  const map: Record<string, string> = {
    INVALID_CREDENTIALS: 'Sai tên đăng nhập hoặc mật khẩu.',
    INVALID_2FA_CODE: 'Mã xác thực không đúng.',
    REQUEST_INVALID_TRANSITION: 'Không thể chuyển sang trạng thái này.',
    USER_EMAIL_TAKEN: 'Email đã được dùng.',
    USER_ALREADY_VERIFIED: 'Tài khoản đã xác thực.',
    USER_DELETED: 'Tài khoản đã bị xoá — khôi phục trước.',
    STAFF_USERNAME_TAKEN: 'Tên đăng nhập hoặc email nhân viên đã tồn tại.',
    CANNOT_MODIFY_SELF: 'Không thể tự đổi quyền/khoá/đặt lại cho chính mình.',
    LAST_ADMIN: 'Phải luôn còn ít nhất một Quản trị kỹ thuật đang hoạt động.',
    CHALLENGE_EXPIRED: 'Phiên đăng nhập đã quá hạn. Vui lòng nhập lại mật khẩu.',
    RATE_LIMIT_EXCEEDED: 'Thử quá nhiều lần. Vui lòng đợi một phút.',
    FORBIDDEN_ROLE: 'Tài khoản của bạn không có quyền làm việc này.',
    CSRF_HEADER_MISSING: 'Yêu cầu không hợp lệ. Hãy tải lại trang.',
    PASSWORD_TOO_WEAK: 'Mật khẩu mới phải từ 12 ký tự, không chứa tên đăng nhập và khác mật khẩu cũ.',
    WRONG_CURRENT_PASSWORD: 'Mật khẩu hiện tại không đúng.',
    VALIDATION_ERROR: 'Dữ liệu chưa hợp lệ.',
    CONFLICT: 'Thao tác không hợp lệ với trạng thái hiện tại.',
    NOT_FOUND: 'Không tìm thấy dữ liệu.',
    STORAGE_NOT_CONFIGURED: 'Chưa cấu hình kho lưu trữ R2.',
    DOLL_HAS_NO_MODEL: 'Búp bê chưa có model 3D đã upload file — không thể tạo mã QR.',
    MODEL_IN_USE: 'Model đang gắn với búp bê (hoặc búp bê đã có người sở hữu).',
    MODEL_FILE_INVALID: 'File không phải model .glb hợp lệ.',
    MODEL_FILE_TOO_LARGE: 'File vượt quá 50 MB.',
    IMPORT_FILE_INVALID: 'File không đọc được: cần CSV ≤ 2 MB, ≤ 1000 dòng, có cột token (hoặc url_trong_qr).',
    IMPORT_PREVIEW_EXPIRED: 'Bản xem trước đã hết hạn (15 phút) hoặc đã nhập. Hãy chọn lại file.',
    PAYMENT_ORDER_NOT_FOUND: 'Không tìm thấy đơn thanh toán.',
    PAYMENT_EVENT_NOT_FOUND: 'Không tìm thấy giao dịch.',
    PAYMENT_INVALID_STATE: 'Đơn / giao dịch không ở trạng thái cho phép thao tác này (có thể vừa được xử lý — tải lại trang).',
    PAYMENT_ALREADY_PAID: 'Đơn này đã được thanh toán.',
    ACCOUNT_NOT_FOUND: 'Không tìm thấy tài khoản khách có email này.',
  };
  if (map[err.code]) return map[err.code];
  return err.status >= 500 ? `Lỗi máy chủ. Mã tra cứu: ${(err.traceId ?? '').replace(/^00-/, '').slice(0, 8).toUpperCase()}` : err.message || 'Có lỗi xảy ra.';
}
