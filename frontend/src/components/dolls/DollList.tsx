'use client';

import { useMemo, useState } from 'react';
import SectionTitle from '../ui/SectionTitle';
import BrocadeBand from '../ui/BrocadeBand';
import type { Language, Translations } from '../../lib/i18n';
import type { DollSummary } from './types';
import DollCard from './DollCard';
import FeaturedDoll from './FeaturedDoll';
import HowSheTalks from './HowSheTalks';
import GiftBand from './GiftBand';
import UnlockGuide from './UnlockGuide';

type Props = {
  dolls: DollSummary[];
  t: Translations;
  language: Language;
  /** Click vào DollCard / Featured → mở trang chi tiết. */
  onOpen: (slug: string) => void;
  /** Click "Ask about her" / "Contact us" → điều hướng màn Contact (topic=product[&doll=slug]). */
  onAsk: (slug?: string) => void;
  /** Click "Open Digital Passport" trong HowSheTalks. */
  onOpenPassport?: () => void;
};

/**
 * P05 — Trang DANH SÁCH Doll (DOLLS-BRIEF mục 4):
 * 1. INTRO (h1 + script + intro + chip lọc vùng nếu ≥2 vùng)
 * 2. FEATURED DOLL (isHighlight, hoặc Doll đầu)
 * 3. BrocadeBand 'brand' phân cách
 * 4. GRID "All dolls" (≥2 dolls) HOẶC "More dolls are on the way" (1 doll)
 * 5. HOW SHE TALKS (3 bước)
 * 6. GIFT BAND (CTA contact)
 */
export default function DollList({ dolls, t, language, onOpen, onAsk, onOpenPassport }: Props) {
  const featured = useMemo<DollSummary | null>(() => {
    if (dolls.length === 0) return null;
    return dolls.find((d) => d.isHighlight) ?? dolls[0]!;
  }, [dolls]);

  const restDolls = useMemo(() => {
    if (!featured) return dolls;
    return dolls.filter((d) => d.id !== featured.id);
  }, [dolls, featured]);

  const regions = useMemo(() => {
    const set = new Set<string>();
    dolls.forEach((d) => d.region && set.add(d.region));
    return Array.from(set);
  }, [dolls]);

  const [activeRegion, setActiveRegion] = useState<string | null>(null);
  const filteredDolls = activeRegion
    ? restDolls.filter((d) => d.region === activeRegion)
    : restDolls;

  return (
    <div className="max-w-[1200px] mx-auto space-y-10">
      {/* INTRO */}
      <div data-reveal="">
        <SectionTitle
          as="h1"
          id="dolls-list-title"
          align="center"
          title={t.dolls.title}
          script={t.dolls.scriptLine}
          description={t.dolls.intro}
        />
      </div>

      {/* Chip lọc vùng: chỉ hiện khi ≥2 vùng có doll */}
      {regions.length >= 2 && (
        <div
          role="group"
          aria-label={t.dolls.filterAll}
          className="flex flex-wrap items-center justify-center gap-2"
        >
          <button
            type="button"
            aria-pressed={activeRegion === null}
            onClick={() => setActiveRegion(null)}
            className={`px-4 py-1.5 rounded-full text-xs font-semibold border transition-colors focus:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen ${
              activeRegion === null
                ? 'bg-hong-sen text-white border-hong-sen'
                : 'bg-white text-hong-sen border-hong-phan hover:bg-hong-nhat'
            }`}
          >
            {t.dolls.filterAll}
          </button>
          {regions.map((r) => (
            <button
              key={r}
              type="button"
              aria-pressed={activeRegion === r}
              onClick={() => setActiveRegion(r)}
              className={`px-4 py-1.5 rounded-full text-xs font-semibold border transition-colors focus:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen ${
                activeRegion === r
                  ? 'bg-hong-sen text-white border-hong-sen'
                  : 'bg-white text-hong-sen border-hong-phan hover:bg-hong-nhat'
              }`}
            >
              {r}
            </button>
          ))}
        </div>
      )}

      {/* FEATURED DOLL */}
      {featured && (
        <FeaturedDoll
          doll={featured}
          t={t}
          language={language}
          onOpen={() => featured.slug && onOpen(featured.slug)}
          onAsk={() => onAsk(featured.slug ?? undefined)}
        />
      )}

      {/* V3-14: hướng dẫn mở khoá ngay dưới búp bê nổi bật */}
      <UnlockGuide t={t} language={language} />

      {/* Phân cách */}
      <BrocadeBand palette="brand" cell={3} className="h-3 opacity-90" />

      {/* GRID hoặc "More dolls on the way" */}
      {dolls.length >= 2 ? (
        <section
          data-reveal=""
          className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6"
          aria-label={t.dolls.title}
        >
          {filteredDolls.map((d, idx) => (
            <DollCard
              key={d.id}
              doll={d}
              t={t}
              language={language}
              onOpen={() => d.slug && onOpen(d.slug)}
              revealIndex={idx}
            />
          ))}
        </section>
      ) : (
        <p
          data-reveal=""
          aria-hidden="true"
          className="text-center text-chu-phu italic text-sm py-6"
        >
          {t.dolls.moreComing}
        </p>
      )}

      {/* HOW SHE TALKS */}
      <HowSheTalks t={t} onOpenPassport={onOpenPassport} />

      {/* GIFT BAND */}
      <GiftBand t={t} language={language} onContact={() => onAsk(undefined)} />
    </div>
  );
}