'use client';

/**
 * Câu hỏi khách gõ khi chưa đăng nhập.
 * V4-05 (F12): KHÔNG tự gửi sau đăng nhập (trang vừa tải lại chưa có thao tác ⇒ trình duyệt chặn âm thanh,
 * mất giọng đọc). Thay bằng thẻ "Hỏi Nàng Tấm" 1 chạm. Lưu localStorage 24 giờ (còn khi đóng tab / tắt máy,
 * đọc được ở tab mở link xác minh); đăng xuất xoá. Bản cũ (V3-08) nằm ở sessionStorage ⇒ tự chuyển sang.
 */
const KEY = 'vitale:pendingChat';
const TTL_MS = 24 * 60 * 60 * 1000;

interface Pending {
  text: string;
  createdAt: number;
}

export function savePendingChat(text: string): void {
  try {
    localStorage.setItem(KEY, JSON.stringify({ text, createdAt: Date.now() } satisfies Pending));
  } catch { /* private mode / bị chặn lưu trữ */ }
}

/** Chuyển bản V3-08 từ sessionStorage (giữ createdAt), rồi xoá bản cũ. */
function migrateFromSession(): void {
  try {
    const old = sessionStorage.getItem(KEY);
    if (!old) return;
    if (!localStorage.getItem(KEY)) localStorage.setItem(KEY, old);
    sessionStorage.removeItem(KEY);
  } catch { /* bị chặn lưu trữ */ }
}

export function getPendingChat(): string | null {
  migrateFromSession();
  try {
    const raw = localStorage.getItem(KEY);
    if (!raw) return null;
    const parsed = JSON.parse(raw) as Pending;
    if (typeof parsed?.text !== 'string' || typeof parsed?.createdAt !== 'number') return null;
    if (Date.now() - parsed.createdAt > TTL_MS) {
      localStorage.removeItem(KEY);
      return null;
    }
    return parsed.text;
  } catch {
    return null;
  }
}

export function clearPendingChat(): void {
  try { localStorage.removeItem(KEY); } catch { /* bị chặn lưu trữ */ }
  try { sessionStorage.removeItem(KEY); } catch { /* bị chặn lưu trữ */ }
}

/** Tab khác lưu / hỏi / bỏ câu chờ ⇒ gọi lại `cb`. Trả hàm huỷ đăng ký. */
export function subscribePendingChat(cb: () => void): () => void {
  if (typeof window === 'undefined') return () => {};
  const onStorage = (e: StorageEvent) => { if (e.key === KEY) cb(); };
  window.addEventListener('storage', onStorage);
  return () => window.removeEventListener('storage', onStorage);
}
