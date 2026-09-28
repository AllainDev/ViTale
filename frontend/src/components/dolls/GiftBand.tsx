'use client';

import type { Translations } from '../../lib/i18n';

type Props = {
  t: Translations;
  language?: 'en' | 'vi';
  onContact?: () => void;
};

/**
 * P05 — Khối "Buying a gift?" CTA (DOLLS-BRIEF mục 4).
 * Nền `hong-nhat`, nút primary → contact (topic=product).
 */
export default function GiftBand({ t, language = 'en', onContact }: Props) {
  return (
    <section
      data-reveal=""
      className="bg-hong-nhat border border-hong-phan/60 rounded-2xl p-6 md:p-10 text-center space-y-4"
      aria-labelledby="gift-band-title"
    >
      <h2
        id="gift-band-title"
        className="font-serif text-2xl md:text-3xl font-black text-muc m-0"
      >
        {t.dolls.giftTitle}
      </h2>
      <p className="text-sm md:text-base text-chu-phu leading-relaxed max-w-xl mx-auto">
        {t.dolls.giftBody}
      </p>
      {onContact && (
        <button
          type="button"
          onClick={onContact}
          className="bg-hong-sen hover:bg-hong-sen/90 text-white px-6 py-3 rounded-full text-sm font-semibold shadow-sm transition-colors focus:outline-none focus-visible:ring-2 focus-visible:ring-vang-non"
        >
          {language === 'vi' ? 'Liên hệ' : 'Contact us'}
        </button>
      )}
    </section>
  );
}