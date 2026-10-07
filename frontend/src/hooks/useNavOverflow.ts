'use client';

import { useLayoutEffect, useState, type RefObject } from 'react';

/** Dự phòng để chữ không chạm sát mép cột. */
const SLACK = 8;

/**
 * V3-07: nav có vừa cột giữa không — đo theo độ dài chữ thật (EN/VI, font đã tải), không theo breakpoint.
 * `ref` = khung cột giữa (`overflow:hidden`, `min-width:0`); con đầu tiên là danh sách `white-space:nowrap`.
 * Trả `null` khi chưa đo (SSR / trước hydrate) ⇒ nơi gọi dùng breakpoint CSS làm dự phòng.
 * Có độ trễ: đã thu gọn thì chỉ mở lại khi vừa CẢ khi nút menu còn chiếm chỗ ⇒ không nhấp nháy ở mép.
 */
export function useNavOverflow(ref: RefObject<HTMLElement | null>, deps: unknown[] = []): boolean | null {
  const [collapsed, setCollapsed] = useState<boolean | null>(null);

  useLayoutEffect(() => {
    const box = ref.current;
    const list = box?.firstElementChild as HTMLElement | null;
    if (!box || !list) return;
    const measure = () => {
      const tooWide = list.scrollWidth + SLACK > box.clientWidth;
      setCollapsed(tooWide);
    };
    measure();
    let alive = true;
    document.fonts?.ready.then(() => { if (alive) measure(); });
    if (typeof ResizeObserver === 'undefined') return () => { alive = false; };
    const ro = new ResizeObserver(measure);
    ro.observe(box);
    ro.observe(list);
    return () => { alive = false; ro.disconnect(); };
    // eslint-disable-next-line react-hooks/exhaustive-deps -- deps do nơi gọi truyền (ngôn ngữ, trạng thái đăng nhập)
  }, [ref, ...deps]);

  return collapsed;
}
