'use client';

import { useEffect, useState } from 'react';
import type { Language, Translations } from '../../lib/i18n';
import { pickLang } from './types';
import { useDollRoute } from './useDollRoute';
import { fetchDoll, fetchDolls } from './dollsApi';
import type { DollDetail, DollSummary } from './types';
import DollList from './DollList';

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

  // P05 — goToAsk(slug): điều hướng sang màn Contact với topic=product[&doll=slug].
  // P07 sẽ thay phần setActiveScreen bằng cách đặt ?topic=product&doll=<slug> vào URL.
  const goToAsk = (slug?: string) => {
    if (!onNavigate) return;
    const params: Record<string, string> = { topic: 'product' };
    if (slug) params.doll = slug;
    onNavigate('contact', params);
  };

  // ── Trang danh sách ──────────────────────────────────────────────────
  return (
    <div className="p-6 md:p-10 screen-enter">
      {loading ? (
        <p className="text-stone-400 text-center">…</p>
      ) : (
        <DollList
          dolls={dolls}
          t={t}
          language={language}
          onOpen={(s) => openDoll(s)}
          onAsk={goToAsk}
          onOpenPassport={onNavigate ? () => onNavigate('passport') : undefined}
        />
      )}
    </div>
  );
}