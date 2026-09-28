'use client';

import { displayVnd } from '../../lib/formatVnd';
import type { Language, Translations } from '../../lib/i18n';
import { format } from '../../lib/i18n';
import { pickLang } from './types';
import type { DollSummary } from './types';
import HeritageStamp from '../ui/HeritageStamp';
import BrocadeBand from '../ui/BrocadeBand';

type Props = {
  doll: DollSummary;
  t: Translations;
  language: Language;
  onOpen: () => void;
  onAsk: () => void;
};

/**
 * P05 — Hero card cho doll nổi bật (DOLLS-BRIEF mục 4).
 * Desktop: 7/12 ảnh + DongSonDrum mờ + BrocadeBand 'kinh' + HeritageStamp "QUAN HỌ" góc trên-phải ảnh | 5/12 info.
 * Mobile: stack — ảnh trên, info dưới.
 */
export default function FeaturedDoll({ doll, t, language, onOpen, onAsk }: Props) {
  const name = pickLang(doll.title, doll.vietnameseTitle, language);
  const subtitle = pickLang(doll.subtitleEn, doll.subtitleVi, language);
  const price = displayVnd(doll.price, language) ?? t.dolls.priceOnRequest;
  const stampText = (doll.stampText ?? '').trim() || 'VIETNAM';

  return (
    <article
      data-testid="product-card"
      data-reveal=""
      className="grid grid-cols-1 md:grid-cols-12 gap-6 md:gap-10 items-center bg-white border border-hong-phan/40 rounded-2xl overflow-hidden shadow-sm"
    >
      {/* Ảnh */}
      <div className="relative md:col-span-7 bg-giay-do-dam aspect-[4/5] md:aspect-auto md:min-h-[440px] overflow-hidden">
        <img
          src={doll.image || 'https://images.unsplash.com/photo-1558618666-fcd25c85cd64?w=400'}
          alt={name}
          className="absolute inset-0 w-full h-full object-cover"
          loading="eager"
        />
        <div className="absolute inset-0 pointer-events-none text-hong-sen" aria-hidden="true">
          <BrocadeBand palette="kinh" cell={2} className="absolute bottom-0 left-0 right-0 h-[10px] opacity-90" />
        </div>
        <div className="absolute top-3 right-3 pointer-events-none">
          <HeritageStamp label={stampText} size={64} ariaLabel={stampText} />
        </div>
      </div>

      {/* Thông tin */}
      <div className="md:col-span-5 p-6 md:p-8 space-y-4">
        <span className="inline-block px-3 py-1 border border-hong-phan bg-hong-nhat text-hong-sen rounded-full text-[10px] font-bold uppercase tracking-widest">
          {t.collections.featured}
        </span>
        <h2 className="font-serif text-2xl md:text-3xl font-black leading-tight text-muc m-0">
          {name}
        </h2>
        <p className="text-xs md:text-sm text-chu-phu italic">
          {format(t.dolls.meetHer, { name })}
        </p>
        {subtitle && (
          <p className="text-sm md:text-base text-chu-phu leading-relaxed">{subtitle}</p>
        )}
        <div className="text-sm font-bold font-mono text-muc">{price}</div>

        <div className="flex flex-wrap gap-3 pt-2">
          <button
            type="button"
            onClick={onOpen}
            className="bg-hong-sen hover:bg-hong-sen/90 text-white px-5 py-2.5 rounded-full text-sm font-semibold shadow-sm transition-colors focus:outline-none focus-visible:ring-2 focus-visible:ring-vang-non"
          >
            {format(t.dolls.meetHer, { name })}
          </button>
          <button
            type="button"
            onClick={onAsk}
            className="bg-transparent border border-hong-sen text-hong-sen hover:bg-hong-nhat px-5 py-2.5 rounded-full text-sm font-semibold transition-colors focus:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen"
          >
            {t.dolls.askAboutHer}
          </button>
        </div>
      </div>
    </article>
  );
}