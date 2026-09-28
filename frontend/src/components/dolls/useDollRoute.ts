// P04 — Hook đồng bộ ?doll=<slug> với state UI theo DOLLS-BRIEF mục 3.
// - openDoll(slug): pushState thêm ?doll=<slug>, set state.
// - closeDoll(): history.back() nếu URL trước là danh sách; ngược lại replaceState xoá doll.
// - popstate: đồng bộ state với URL.
// SSR-safe: chỉ đọc window trong effect.

'use client';

import { useCallback, useEffect, useState } from 'react';

const QUERY_KEY = 'doll';

function readSlugFromUrl(): string | null {
  if (typeof window === 'undefined') return null;
  return new URLSearchParams(window.location.search).get(QUERY_KEY);
}

function pushSlugToUrl(slug: string) {
  const url = new URL(window.location.href);
  url.searchParams.set(QUERY_KEY, slug);
  // pushState để nút Back quay lại danh sách.
  window.history.pushState({ doll: slug }, '', url.toString());
}

function clearSlugFromUrl(method: 'replace' | 'pop' = 'replace') {
  const url = new URL(window.location.href);
  url.searchParams.delete(QUERY_KEY);
  if (method === 'pop') {
    // Không gọi history API — trình duyệt đã popstate.
    return;
  }
  window.history.replaceState({}, '', url.toString());
}

export function useDollRoute(): {
  slug: string | null;
  openDoll: (slug: string) => void;
  closeDoll: () => void;
} {
  const [slug, setSlug] = useState<string | null>(null);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- hydrate từ URL sau khi mount; đọc window chỉ có ở trình duyệt; chạy 1 lần lúc mount.
    setSlug(readSlugFromUrl());

    const onPop = () => setSlug(readSlugFromUrl());
    window.addEventListener('popstate', onPop);
    return () => window.removeEventListener('popstate', onPop);
  }, []);

  const openDoll = useCallback((newSlug: string) => {
    setSlug(newSlug);
    pushSlugToUrl(newSlug);
    // Cuộn lên đầu trang (tôn trọng reduced-motion).
    const reduce = typeof window !== 'undefined' &&
      window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;
    window.scrollTo({ top: 0, behavior: reduce ? 'auto' : 'smooth' });
    // Focus vào h1 của trang chi tiết — caller chịu trách nhiệm đặt id `doll-detail-title`.
    requestAnimationFrame(() => {
      const h1 = document.getElementById('doll-detail-title');
      h1?.focus({ preventScroll: true });
    });
  }, []);

  const closeDoll = useCallback(() => {
    setSlug(null);
    // Nếu trang trước có trong history stack (length > 1) thì back() — nút Back của trình duyệt
    // tự nhiên quay về danh sách. Ngược lại (vd trang vào thẳng ?doll=…) dùng replaceState.
    if (window.history.length > 1) {
      window.history.back();
    } else {
      clearSlugFromUrl('replace');
    }
  }, []);

  return { slug, openDoll, closeDoll };
}