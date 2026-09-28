'use client';

import { useEffect, useState } from 'react';
import type { Translations } from '../../lib/i18n';

type Props = {
  t: Translations;
  /** tên doll để hiển thị ở bar. */
  name: string;
  /** giá để hiển thị ở bar (chuỗi đã format sẵn). */
  price: string;
  /** Bấm → mở màn Contact. */
  onAsk: () => void;
};

/**
 * P06 — StickyAskBar (DOLLS-BRIEF mục 5).
 * Mobile (<768px): hiện thanh dính đáy màn hình với tên + giá + nút "Ask about this doll".
 * Dùng IntersectionObserver theo dõi CTA band chính (`id="ask-cta-band"`); khi CTA chính ra khỏi viewport → hiện bar.
 * `aria-hidden` khi ẩn, không che footer (thêm padding-bottom ở root).
 */
export default function StickyAskBar({ t, name, price, onAsk }: Props) {
  const [visible, setVisible] = useState(false);

  useEffect(() => {
    const target = document.getElementById('ask-cta-band');
    if (!target) {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- không tìm thấy CTA band để theo dõi ⇒ luôn hiện thanh
      setVisible(true);
      return;
    }
    const io = new IntersectionObserver(
      ([entry]) => {
        // Hiện khi CTA band KHÔNG còn trong viewport.
        setVisible(!entry.isIntersecting);
      },
      { rootMargin: '0px 0px -20% 0px', threshold: 0 },
    );
    io.observe(target);
    return () => io.disconnect();
  }, []);

  return (
    <div
      aria-hidden={!visible}
      className={`md:hidden fixed inset-x-0 bottom-0 z-40 border-t border-hong-phan/60 bg-white/95 backdrop-blur px-4 py-3 transition-transform duration-300 ${
        visible ? 'translate-y-0' : 'translate-y-full'
      }`}
      style={{ paddingBottom: 'calc(0.75rem + env(safe-area-inset-bottom, 0px))' }}
    >
      <div className="flex items-center gap-3">
        <div className="flex-1 min-w-0">
          <p className="text-sm font-bold text-muc truncate">{name}</p>
          <p className="text-xs text-chu-phu truncate">{price}</p>
        </div>
        <button
          type="button"
          onClick={onAsk}
          className="bg-hong-sen hover:bg-hong-sen/90 text-white px-4 py-2 rounded-full text-sm font-semibold shadow-sm focus:outline-none focus-visible:ring-2 focus-visible:ring-vang-non"
        >
          {t.dolls.askAboutDoll}
        </button>
      </div>
    </div>
  );
}