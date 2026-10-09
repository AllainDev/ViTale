'use client';

import { useMemo } from 'react';
import { useDocumentTitle } from '../../lib/useDocumentTitle';
import { HandHeart, Leaf, Gift, MapPin, ArrowLeft, ArrowDown } from 'lucide-react';
import { format, type Language, type Translations } from '../../lib/i18n';
import { displayVnd } from '../../lib/formatVnd';
import { pickLang } from './types';
import type { DollDetail as DollDetailType } from './types';
import DollGallery from './DollGallery';
import DollFacts from './DollFacts';
import DollOutfit from './DollOutfit';
import DollInTheBox from './DollInTheBox';
import UnlockGuide from './UnlockGuide';
import HowSheTalks from './HowSheTalks';
import StickyAskBar from './StickyAskBar';

type Props = {
  doll: DollDetailType;
  t: Translations;
  language: Language;
  onBack: () => void;
  onAsk: () => void;
  onOpenPassport?: () => void;
  /** Màn Búp bê đang hiển thị (để đặt tiêu đề tab). */
  isActive?: boolean;
};

const TRUST_ICONS = [HandHeart, Leaf, Gift, MapPin] as const;

/**
 * P06 — Trang chi tiết Doll (DOLLS-BRIEF mục 5).
 * Thứ tự section:
 *  1. ← All dolls
 *  2. Hero 2 cột (gallery col-span-7 + info col-span-5) — desktop; stack mobile.
 *  3. Trust row 4 icon
 *  4. HER STORY (nếu có story)
 *  5. WHAT SHE WEARS (nếu có outfit)
 *  6. IN THE BOX (nếu có accessories)
 *  7. DETAILS (DollFacts)
 *  8. HOW SHE TALKS
 *  9. CTA band
 * 10. StickyAskBar mobile
 */
export default function DollDetail({ doll, t, language, onBack, onAsk, onOpenPassport, isActive = true }: Props) {
  const name = pickLang(doll.name, doll.nameVi, language);
  const subtitle = pickLang(doll.subtitleEn, doll.subtitleVi, language);
  const story = pickLang(doll.storyEn, doll.storyVi, language);
  const description = pickLang(doll.descriptionEn, doll.descriptionVi, language);
  const hasStory = !!(story && story.trim());

  // document.title: "<tên nàng> — ViTale" — chỉ khi màn Búp bê đang hiển thị.
  useDocumentTitle(isActive ? `${name} — ViTale` : null);

  const price = displayVnd(doll.price, language) ?? t.dolls.priceOnRequest;

  // Ảnh Her story (D10-P09): nang-tam → tấm thiệp minh hoạ theo NGÔN NGỮ đang chọn
  // (chỉ để trang trí — mã QR thật chỉ có trong hộp khi mua); búp bê khác → ảnh gallery thứ 2.
  const isStoryCard = doll.slug === 'nang-tam';
  const herStoryImg = useMemo(() => {
    if (isStoryCard) return `/images/dolls/nang-tam/nang-tam-card-${language === 'vi' ? 'vi' : 'en'}.webp`;
    return doll.images[1]?.url ?? doll.images[0]?.url ?? null;
  }, [isStoryCard, language, doll.images]);
  const herStoryAlt = isStoryCard
    ? format(t.dolls.storyCardAlt, { name })
    : pickLang(doll.images[1]?.altEn ?? doll.images[0]?.altEn ?? name, doll.images[1]?.altVi ?? doll.images[0]?.altVi ?? name, language);

  return (
    <div className="max-w-[1100px] mx-auto px-4 md:px-6 py-6 md:py-10 space-y-10">
      {/* 1. ← All dolls */}
      <button
        type="button"
        onClick={onBack}
        className="inline-flex min-h-11 items-center gap-1.5 text-hong-sen hover:underline text-sm focus:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen rounded"
      >
        <ArrowLeft className="h-4 w-4" strokeWidth={1.75} aria-hidden /> {t.dolls.backToAll}
      </button>

      {/* 2. Hero 2 cột */}
      <section className="grid grid-cols-1 lg:grid-cols-12 gap-6 lg:gap-10 items-start">
        <div className="lg:col-span-7 lg:sticky lg:top-[88px]">
          <DollGallery images={doll.images} language={language} />
        </div>
        <div className="lg:col-span-5 space-y-4">
          <h1
            tabIndex={-1}
            className="font-serif text-3xl md:text-4xl font-black text-muc m-0 outline-none focus-visible:ring-2 focus-visible:ring-hong-sen rounded"
          >
            {name}
          </h1>
          {subtitle && <p className="text-sm md:text-base text-chu-phu italic">{subtitle}</p>}
          <p data-testid="product-price" className="text-base font-bold text-muc m-0">{price}</p>
          {description && (
            <p className="text-sm text-muc leading-relaxed max-w-prose">{description}</p>
          )}
          <button
            type="button"
            onClick={() => {
              const el = document.getElementById('how-she-talks');
              if (!el) return;
              const reduce = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;
              el.scrollIntoView({ behavior: reduce ? 'auto' : 'smooth', block: 'start' });
            }}
            className="inline-flex min-h-11 items-center gap-1.5 text-hong-sen hover:underline text-sm font-semibold focus:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen rounded"
          >
            <ArrowDown className="h-4 w-4" strokeWidth={1.75} aria-hidden /> {t.dolls.howSheTalks}
          </button>

          <div className="flex flex-wrap gap-3 pt-2">
            <button
              type="button"
              onClick={onAsk}
              className="bg-hong-sen hover:bg-hong-sen/90 text-white px-5 py-2.5 rounded-full text-sm font-semibold shadow-sm focus:outline-none focus-visible:ring-2 focus-visible:ring-vang-non"
            >
              {t.dolls.askAboutDoll}
            </button>
          </div>
        </div>
      </section>

      {/* 3. Trust row */}
      <section
        data-reveal=""
        aria-label={t.dolls.trust}
        className="flex flex-wrap items-center justify-center gap-x-6 gap-y-2 text-xs md:text-sm text-chu-phu"
      >
        {t.dolls.trust.split(' · ').map((item, idx) => {
          const Icon = TRUST_ICONS[idx % TRUST_ICONS.length]!;
          return (
            <span key={item} className="flex items-center gap-1.5">
              <Icon size={16} strokeWidth={1.5} className="text-hong-sen" aria-hidden="true" />
              <span>{item}</span>
            </span>
          );
        })}
      </section>

      {/* 4. HER STORY */}
      {hasStory && (
        <section
          data-reveal=""
          aria-labelledby="doll-story-title"
          className="grid grid-cols-1 md:grid-cols-2 gap-6 md:gap-10 items-start"
        >
          <div>
            <h2 id="doll-story-title" className="font-serif text-xl md:text-2xl font-black text-muc m-0 mb-4">
              {t.dolls.herStory}
            </h2>
            <p
              className="text-muc leading-relaxed"
              style={{ maxWidth: '60ch', lineHeight: 1.65 }}
            >
              {story}
            </p>
          </div>
          {herStoryImg && (
            <figure className="m-0 mx-auto w-full max-w-[340px] space-y-2">
              <img
                src={herStoryImg}
                alt={herStoryAlt}
                width={770}
                height={1662}
                className="w-full h-auto rotate-1 drop-shadow-md"
                loading="lazy"
              />
              {isStoryCard && (
                <figcaption className="text-xs text-chu-phu italic text-center">{t.dolls.storyCardNote}</figcaption>
              )}
            </figure>
          )}
        </section>
      )}

      {/* 5. WHAT SHE WEARS */}
      <DollOutfit doll={doll} t={t} language={language} />

      {/* 6. IN THE BOX */}
      <DollInTheBox doll={doll} t={t} language={language} />

      {/* V3-14: hướng dẫn mở khoá (hộp → thẻ → quét QR → 3D) */}
      <UnlockGuide t={t} language={language} />

      {/* 7. DETAILS */}
      <DollFacts doll={doll} t={t} language={language} />

      {/* 8. HOW SHE TALKS */}
      <div id="how-she-talks">
        <HowSheTalks t={t} onOpenPassport={onOpenPassport} />
      </div>

      {/* 9. CTA band */}
      <section
        id="ask-cta-band"
        data-reveal=""
        className="bg-hong-nhat border border-hong-phan/60 rounded-2xl p-6 md:p-10 text-center space-y-4"
      >
        <p className="font-serif text-xl md:text-2xl text-muc font-bold m-0">
          {t.dolls.takeHome.replace('{name}', name)}
        </p>
        <button
          type="button"
          onClick={onAsk}
          className="bg-hong-sen hover:bg-hong-sen/90 text-white px-6 py-3 rounded-full text-sm font-semibold shadow-sm focus:outline-none focus-visible:ring-2 focus-visible:ring-vang-non"
        >
          {t.dolls.askAboutDoll}
        </button>
      </section>

      {/* 10. Sticky bar mobile */}
      <StickyAskBar t={t} name={name} price={price} onAsk={onAsk} />

      {/* padding-bottom cho sticky bar không che nội dung cuối */}
      <div className="md:hidden h-20" aria-hidden="true" />
    </div>
  );
}