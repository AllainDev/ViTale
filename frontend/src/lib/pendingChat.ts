'use client';

/**
 * V3-08 (E3): khách chưa đăng nhập gõ câu hỏi ⇒ lưu vào sessionStorage rồi đi đăng nhập.
 * Sau đăng nhập, ChatContext thấy pending ⇒ gửi 1 lần rồi xoá.
 * Hết hạn 30 phút (token không nên cũ khi tới Trợ lý).
 */
const KEY = 'vitale:pendingChat';
const TTL_MS = 30 * 60 * 1000;

interface Pending {
  text: string;
  createdAt: number;
}

export function savePendingChat(text: string): void {
  try {
    sessionStorage.setItem(KEY, JSON.stringify({ text, createdAt: Date.now() } satisfies Pending));
  } catch { /* private mode */ }
}

export function getPendingChat(): string | null {
  try {
    const raw = sessionStorage.getItem(KEY);
    if (!raw) return null;
    const parsed = JSON.parse(raw) as Pending;
    if (typeof parsed?.text !== 'string' || typeof parsed?.createdAt !== 'number') return null;
    if (Date.now() - parsed.createdAt > TTL_MS) {
      sessionStorage.removeItem(KEY);
      return null;
    }
    return parsed.text;
  } catch {
    return null;
  }
}

export function clearPendingChat(): void {
  try { sessionStorage.removeItem(KEY); } catch { /* private mode */ }
}