/**
 * V11: mã QR búp bê đang chờ mở khoá (khách quét khi chưa đăng nhập).
 * localStorage + TTL 24 h — KHÔNG dùng sessionStorage vì OAuth / link xác minh email có thể mở tab mới.
 */
const KEY = 'vitale:pendingClaim';
const TTL_MS = 24 * 60 * 60 * 1000;
const TOKEN_RE = /^VID-[0-9A-Z-]{8,120}$/;

/** Lấy mã từ: URL đầy đủ (…/scan#t=VID-…, …/scan?t=VID-…), chuỗi "t=VID-…", hoặc mã thô. Trả null nếu không giống mã. */
export function parseClaimInput(input: string | null | undefined): string | null {
  if (!input) return null;
  let s = input.trim();
  try {
    if (/^https?:\/\//i.test(s)) {
      const u = new URL(s);
      s = new URLSearchParams(u.hash.replace(/^#/, '')).get('t') ?? u.searchParams.get('t') ?? '';
    } else if (s.startsWith('#') || s.startsWith('t=')) {
      s = new URLSearchParams(s.replace(/^#/, '')).get('t') ?? '';
    }
    s = decodeURIComponent(s).trim().toUpperCase();
  } catch { return null; }
  return TOKEN_RE.test(s) ? s : null;
}

export function savePendingClaim(token: string): void {
  try { localStorage.setItem(KEY, JSON.stringify({ token, savedAt: Date.now() })); } catch { /* chế độ riêng tư */ }
}

export function getPendingClaim(): string | null {
  try {
    const raw = localStorage.getItem(KEY);
    if (!raw) return null;
    const v = JSON.parse(raw) as { token?: string; savedAt?: number };
    if (!v.token || !v.savedAt || Date.now() - v.savedAt > TTL_MS) { localStorage.removeItem(KEY); return null; }
    return v.token;
  } catch { return null; }
}

export function hasPendingClaim(): boolean { return getPendingClaim() !== null; }

export function clearPendingClaim(): void { try { localStorage.removeItem(KEY); } catch { /* ignore */ } }

/** Mã lỗi mà thử lại cũng vô ích ⇒ xoá mã chờ. */
export const TERMINAL_CLAIM_ERRORS = new Set(['TOKEN_INVALID', 'TOKEN_CLAIMED_BY_OTHER', 'TOKEN_REVOKED', 'TOKEN_EXPIRED']);
