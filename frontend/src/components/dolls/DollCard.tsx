'use client';

import { displayVnd } from '../../lib/formatVnd';
import type { Language, Translations } from '../../lib/i18n';
import { format } from '../../lib/i18n';
import { pickLang } from './types';
import type { DollSummary } from './types';

type Props = {
  doll: DollSummary;
  t: Translations;
  language: Language;
  onOpen: () => void;
  /** 0..2 — chỉ số dùng cho stagger reveal delay. */
  revealIndex?: number;
  /** Tùy chọn: nhãn nổi bật "Featured" (chỉ render khi doll.isHighlight). */
  showFeaturedBadge?: boolean;
};

/**
 * P05 — Thẻ Doll (DOLLS-BRIEF mục 6).
 * - Toàn thẻ là một <a href="?doll=<slug>"> + onClick gọi onOpen. Ctrl/Cmd+click mở tab mới nhờ fallback href.
 * - Ảnh bìa + secondaryImage crossfade khi hover (CSS `.card-img-hover` defined ở globals.css).
 * - HeritageStamp 48px góc trên-phải, "Featured" khi doll.isHighlight.
 * - testid: product-card, product-title, product-price (giữ hợp đồng với e2e/showcase.spec.ts và P04 DollsScreen).
 */
export default function DollCard({ doll, t, language, onOpen, revealIndex = 0, showFeaturedBadge = true }: Props) {
  const name = pickLang(doll.title, doll.vietnameseTitle, language);
  const subtitle = pickLang(doll.subtitleEn, doll.subtitleVi, language);
  const price = displayVnd(doll.price, language) ?? t.dolls.priceOnRequest;

  const handleClick = (e: React.MouseEvent) => {
    // Ctrl/Cmd+click → để trình duyệt mở tab mới, không chặn.
    if (e.ctrlKey || e.metaKey) return;
    e.preventDefault();
    onOpen();
  };

  return (
    <article
      data-testid="product-card"
      data-reveal=""
      style={{ '--reveal-delay': `${(revealIndex % 3) * 120}ms` } as React.CSSProperties}
      className="card-lift bg-white border border-hong-phan/40 rounded-2xl overflow-hidden shadow-sm flex flex-col"
    >
      <a
        href={doll.slug ? `?screen=collections&doll=${encodeURIComponent(doll.slug)}` : '#'}
        onClick={handleClick}
        className="block focus:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen rounded-2xl"
        aria-label={format(t.dolls.meetHer, { name })}
      >
        <div className="relative h-[240px] bg-stone-50 overflow-hidden">
          <img
            src={doll.image || 'https://images.unsplash.com/photo-1558618666-fcd25c85cd64?w=400'}
            alt={name}
            className="card-img w-full h-full object-cover"
            loading="lazy"
          />
          {doll.secondaryImage && doll.secondaryImage !== doll.image && (
            <img
              src={doll.secondaryImage}
              alt=""
              aria-hidden="true"
              className="card-img-hover absolute inset-0 w-full h-full object-cover opacity-0 transition-opacity duration-300"
            />
          )}
          {showFeaturedBadge && doll.isHighlight && (
            <div className="absolute top-3 right-3 bg-hong-sen text-white px-2.5 py-1 rounded-full text-[9px] font-bold uppercase tracking-wider">
              {t.collections.featured}
            </div>
          )}
        </div>
        <div className="p-5">
          <div className="flex justify-between items-start gap-2 mb-1.5">
            <h3 data-testid="product-title" className="font-serif font-bold text-stone-800 text-sm md:text-base leading-tight">
              {name}
            </h3>
            <span
              data-testid="product-price"
              className="text-xs md:text-sm font-bold font-mono text-chu-phu shrink-0"
            >
              {price}
            </span>
          </div>
          {subtitle && (
            <p className="text-xs text-chu-phu leading-relaxed line-clamp-2">{subtitle}</p>
          )}
          <p className="mt-3 text-xs text-hong-sen font-semibold">
            {format(t.dolls.meetHer, { name })}
          </p>
        </div>
      </a>
    </article>
  );
}