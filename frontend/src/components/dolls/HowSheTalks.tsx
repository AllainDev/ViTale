'use client';

import { Gift, QrCode, MessageCircleHeart } from 'lucide-react';
import type { Translations } from '../../lib/i18n';

type Props = {
  t: Translations;
  onOpenPassport?: () => void;
};

const STEPS = [
  { Icon: Gift, key: 'step1' as const },
  { Icon: QrCode, key: 'step2' as const },
  { Icon: MessageCircleHeart, key: 'step3' as const },
];

/**
 * P05 — Khối "How she talks" — 3 bước (DOLLS-BRIEF mục 4).
 * D10-P09: mã QR nằm trên tấm thiệp trong hộp quà (không may trên váy) — chỉ có khi mua búp bê.
 * Số lớn Fraunces màu `hong-sen`, icon nét mảnh lucide.
 */
export default function HowSheTalks({ t, onOpenPassport }: Props) {
  return (
    <section
      data-reveal=""
      className="bg-white border border-hong-phan/40 rounded-2xl p-6 md:p-10 space-y-6"
      aria-labelledby="how-she-talks-title"
    >
      <header className="space-y-2 text-center max-w-xl mx-auto">
        <h2
          id="how-she-talks-title"
          className="font-serif text-2xl md:text-3xl font-black text-muc m-0"
        >
          {t.dolls.howSheTalks}
        </h2>
      </header>

      <ol className="grid grid-cols-1 md:grid-cols-3 gap-6 md:gap-10">
        {STEPS.map(({ Icon, key }, idx) => (
          <li key={key} className="flex flex-col items-center text-center gap-3">
            <div className="w-16 h-16 rounded-full bg-hong-nhat border border-hong-phan/60 flex items-center justify-center text-hong-sen">
              <Icon size={28} strokeWidth={1.5} aria-hidden="true" />
            </div>
            <span className="font-serif text-3xl font-black text-hong-sen leading-none">
              {idx + 1}
            </span>
            <p className="text-sm text-muc leading-relaxed max-w-xs">
              {t.dolls[key]}
            </p>
          </li>
        ))}
      </ol>

      {onOpenPassport && (
        <div className="text-center pt-2">
          <button
            type="button"
            onClick={onOpenPassport}
            className="text-hong-sen hover:underline text-sm font-semibold focus:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen rounded"
          >
            → {t.dolls.openPassport}
          </button>
        </div>
      )}
    </section>
  );
}