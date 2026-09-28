'use client';

import { useEffect, useState } from 'react';
import type { Language, Translations } from '../../lib/i18n';
import { format } from '../../lib/i18n';
import { pickLang } from './types';
import { useDollRoute } from './useDollRoute';
import { fetchDoll, fetchDolls } from './dollsApi';
import type { DollDetail, DollSummary } from './types';

type Props = {
  t: Translations;
  language: Language;
  /** Optional callback để DollsScreen điều hướng sang màn khác (vd contact). */
  onNavigate?: (screen: string, params?: Record<string, string>) => void;
};

/**
 * P04 — Màn hình Búp bê (D10).
 * - Không có `slug` ở URL → render lưới thẻ Doll (giữ `data-testid="product-card"` cho e2e).
 * - Có `slug` → render placeholder "Detail coming in P06" + nút back.
 * - Chỉ hiện các sản phẩm `productType === 'Doll'` (DOLLS-BRIEF mục 8 #9).
 */
export default function DollsScreen({ t, language, onNavigate }: Props) {
  const { slug, openDoll, closeDoll } = useDollRoute();
  const [dolls, setDolls] = useState<DollSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [detail, setDetail] = useState<DollDetail | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);
  const [detailError, setDetailError] = useState<string | null>(null);

  // Fetch danh sách Doll khi mount.
  useEffect(() => {
    const ac = new AbortController();
    // eslint-disable-next-line react-hooks/set-state-in-effect -- pattern fetch-data: set loading=true trước khi gọi network để tránh flash dữ liệu cũ.
    setLoading(true);
    fetchDolls(ac.signal)
      .then((list) => {
        setDolls(list.filter((d) => d.productType === 'Doll'));
      })
      .catch((err) => {
        if (err?.name !== 'AbortError') {
          setDolls([]);
        }
      })
      .finally(() => setLoading(false));
    return () => ac.abort();
  }, []);

  // Fetch chi tiết Doll khi slug đổi.
  useEffect(() => {
    if (!slug) {
      /* eslint-disable react-hooks/set-state-in-effect -- reset state khi đóng detail; render sẽ skip phần detail ngay sau. */
      setDetail(null);
      setDetailError(null);
      /* eslint-enable react-hooks/set-state-in-effect */
      return;
    }
    const ac = new AbortController();
    setDetailLoading(true);
    setDetailError(null);
    fetchDoll(slug, ac.signal)
      .then((d) => {
        if (d === null) {
          setDetail(null);
          setDetailError(t.dolls.notFound);
        } else {
          setDetail(d);
        }
      })
      .catch((err) => {
        if (err?.name !== 'AbortError') {
          setDetailError(t.dolls.notFound);
        }
      })
      .finally(() => setDetailLoading(false));
    return () => ac.abort();
  }, [slug, t.dolls.notFound]);

  // ── Trang chi tiết (placeholder cho P06) ─────────────────────────────
  if (slug) {
    return (
      <div className="p-6 md:p-10 max-w-3xl mx-auto space-y-6 screen-enter">
        <button
          type="button"
          onClick={closeDoll}
          className="text-hong-sen hover:underline text-sm"
        >
          ← {t.dolls.backToAll}
        </button>

        <h1
          id="doll-detail-title"
          tabIndex={-1}
          className="font-serif text-3xl md:text-4xl font-black leading-tight text-stone-800 outline-none"
        >
          {detail
            ? pickLang(detail.name, detail.nameVi, language)
            : slug}
        </h1>

        {detailLoading && <p className="text-stone-400 text-sm">…</p>}
        {detailError && (
          <p className="text-red-600 text-sm">{detailError}</p>
        )}
        {detail && (
          <p className="text-stone-500 text-sm leading-relaxed">
            {pickLang(detail.subtitleEn, detail.subtitleVi, language)}
          </p>
        )}

        <p className="text-stone-400 italic text-sm">{t.dolls.detailPlaceholder}</p>

        {onNavigate && (
          <button
            type="button"
            onClick={() => onNavigate('contact', { topic: 'product', doll: slug })}
            className="px-4 py-2 rounded-full bg-hong-sen text-white text-sm font-semibold"
          >
            {t.dolls.askAboutDoll}
          </button>
        )}
      </div>
    );
  }

  // ── Trang danh sách ──────────────────────────────────────────────────
  return (
    <div className="p-6 md:p-10 max-w-5xl mx-auto space-y-8 screen-enter">
      <header className="text-center max-w-2xl mx-auto space-y-3">
        <h1 className="font-serif text-3xl md:text-4xl font-black leading-tight text-stone-800">
          {t.dolls.title}
        </h1>
        {/* scriptLine = câu chào bằng ngôn ngữ còn lại (Dancing Script nếu có font). */}
        <p className="font-script text-lg md:text-xl text-hong-sen">
          {t.dolls.scriptLine}
        </p>
        <p className="text-stone-500 text-sm leading-relaxed">
          {t.dolls.intro}
        </p>
      </header>

      {loading ? (
        <p className="text-stone-400 text-center">…</p>
      ) : dolls.length === 0 ? (
        <p className="text-stone-400 text-center italic">{t.dolls.moreComing}</p>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          {dolls.map((d, idx) => (
            <DollCard
              key={d.id}
              doll={d}
              t={t}
              language={language}
              onOpen={() => d.slug && openDoll(d.slug)}
              revealDelay={(idx % 3) * 120}
            />
          ))}
        </div>
      )}
    </div>
  );
}

function DollCard({
  doll,
  t,
  language,
  onOpen,
  revealDelay,
}: {
  doll: DollSummary;
  t: Translations;
  language: Language;
  onOpen: () => void;
  revealDelay: number;
}) {
  const name = pickLang(doll.title, doll.vietnameseTitle, language);
  const subtitle = pickLang(doll.subtitleEn, doll.subtitleVi, language);
  const price = doll.price || t.dolls.priceOnRequest;
  const showSecondary = doll.secondaryImage && doll.secondaryImage !== doll.image;

  return (
    <article
      data-testid="product-card" /* hợp đồng với e2e/showcase.spec.ts */
      data-reveal=""
      style={{ '--reveal-delay': `${revealDelay}ms` } as React.CSSProperties}
      className="card-lift bg-white border border-hong-phan/40 rounded-2xl overflow-hidden shadow-sm flex flex-col cursor-pointer focus:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen"
      tabIndex={0}
      role="button"
      onClick={onOpen}
      onKeyDown={(e) => {
        if (e.key === 'Enter' || e.key === ' ') {
          e.preventDefault();
          onOpen();
        }
      }}
    >
      <div className="relative h-[240px] bg-stone-50 overflow-hidden">
        {/* Ảnh chính */}
        <img
          src={doll.image || 'https://images.unsplash.com/photo-1558618666-fcd25c85cd64?w=400'}
          alt={name}
          className="card-img w-full h-full object-cover"
        />
        {/* Hover crossfade sang secondaryImage */}
        {showSecondary && (
          <img
            src={doll.secondaryImage!}
            alt=""
            aria-hidden="true"
            className="card-img-hover absolute inset-0 w-full h-full object-cover opacity-0 transition-opacity duration-300"
          />
        )}
        {doll.isHighlight && (
          <div className="absolute top-3 right-3 bg-hong-sen text-white px-2.5 py-1 rounded-full text-[9px] font-bold">
            {t.collections.featured}
          </div>
        )}
      </div>
      <div className="p-5">
        <div className="flex justify-between items-start gap-2 mb-1.5">
          <h3 data-testid="product-title" className="font-serif font-bold text-stone-800 text-sm md:text-base leading-tight">
            {name}
          </h3>
          <span data-testid="product-price" className="text-xs md:text-sm font-bold font-mono text-stone-600 shrink-0">
            {price}
          </span>
        </div>
        {subtitle && (
          <p className="text-xs text-stone-500 leading-relaxed line-clamp-2">{subtitle}</p>
        )}
        <p className="mt-3 text-xs text-hong-sen font-semibold">
          {format(t.dolls.meetHer, { name })}
        </p>
      </div>
    </article>
  );
}