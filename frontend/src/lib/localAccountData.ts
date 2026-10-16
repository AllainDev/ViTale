import { clearPendingChat } from './pendingChat';

/**
 * V3-09 / FINDINGS V4-013: dữ liệu cục bộ gắn với tài khoản (lịch sử chat + phiên chat đang mở, mã QR chờ,
 * cache quota, câu chờ, JWT cũ) — xoá khi người dùng chủ động đăng xuất (máy dùng chung).
 * Mọi nút đăng xuất gọi hàm này; hết phiên (401) thì không — tránh mất lịch sử chat của chính người dùng.
 */
export function clearLocalAccountData(): void {
  for (const key of ['vitale_chat_sessions_v1', 'vitale_chat_session_id', 'vitale:pendingClaim', 'vitale_jwt']) {
    try { localStorage.removeItem(key); } catch { /* private mode */ }
  }
  try { sessionStorage.removeItem('vitale:serverQuota'); } catch { /* private mode */ }
  clearPendingChat();
}
