'use client';
import { useEffect } from 'react';

/**
 * Đặt tiêu đề tab từ phía client (D10-P09 — tiêu đề theo EN/VI).
 * Next.js có thể chèn <title> tĩnh của metadata SAU khi trang đã chạy effect (metadata streaming),
 * nên theo dõi <head> và đặt lại khi tiêu đề bị ghi đè. `title = null` ⇒ không làm gì.
 */
export function useDocumentTitle(title: string | null): void {
  useEffect(() => {
    if (!title) return;
    const apply = () => {
      if (document.title !== title) document.title = title;
    };
    apply();
    const observer = new MutationObserver(apply);
    observer.observe(document.head, { childList: true, subtree: true, characterData: true });
    return () => observer.disconnect();
  }, [title]);
}
