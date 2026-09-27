'use client';

import { useEffect } from 'react';

/**
 * Hiện dần các phần tử có thuộc tính data-reveal khi cuộn tới (CSS ở globals.css).
 * Gắn class `reveal-ready` lên <html> chỉ khi chạy được JS — không có JS thì
 * nội dung vẫn hiện đủ. Theo dõi cả phần tử được render sau (đổi màn hình ?screen=).
 * Người dùng bật "giảm chuyển động" thì không ẩn gì cả.
 */
export function RevealObserver() {
  useEffect(() => {
    const root = document.documentElement;
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches || !('IntersectionObserver' in window)) return;

    const io = new IntersectionObserver(
      (entries) => {
        for (const entry of entries) {
          if (entry.isIntersecting) {
            entry.target.classList.add('is-visible');
            io.unobserve(entry.target);
          }
        }
      },
      { rootMargin: '0px 0px -8% 0px', threshold: 0.12 },
    );

    const watch = (scope: ParentNode) => {
      scope.querySelectorAll<HTMLElement>('[data-reveal]:not(.is-visible)').forEach((el) => io.observe(el));
    };
    watch(document);
    root.classList.add('reveal-ready');

    const mo = new MutationObserver((records) => {
      for (const r of records) {
        r.addedNodes.forEach((n) => {
          if (n instanceof HTMLElement) {
            if (n.matches('[data-reveal]')) io.observe(n);
            watch(n);
          }
        });
      }
    });
    mo.observe(document.body, { childList: true, subtree: true });

    return () => {
      mo.disconnect();
      io.disconnect();
      root.classList.remove('reveal-ready');
    };
  }, []);

  return null;
}

export default RevealObserver;
