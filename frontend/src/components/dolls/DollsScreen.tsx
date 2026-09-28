'use client';

import { useEffect, useState } from 'react';
import type { Language, Translations } from '../../lib/i18n';
import { pickLang } from './types';
import { useDollRoute } from './useDollRoute';
import { fetchDoll, fetchDolls } from './dollsApi';
import type { DollDetail as DollDetailData, DollSummary } from './types';
import DollList from './DollList';
import DollDetail from './DollDetail';
import { useDocumentTitle } from '../../lib/useDocumentTitle';

type Props = {
  t: Translations;
  language: Language;
  /** Optional callback để DollsScreen điều hướng sang màn khác (vd contact). */
  onNavigate?: (screen: string, params?: Record<string, string>) => void;
  /** Màn Búp bê đang hiển thị (component vẫn gắn khi ẩn) — dùng cho tiêu đề tab. */
  isActive?: boolean;
};

/**
 * P04 — Màn hình Búp bê (D10).
 * - Không có `slug` ở URL → render lưới thẻ Doll (giữ `data-testid="product-card"` cho e2e).
 * - Có `slug` → render placeholder "Detail coming in P06" + nút back.
 * - Chỉ hiện các sản phẩm `productType === 'Doll'` (DOLLS-BRIEF mục 8 #9).
 */
export default function DollsScreen({ t, language, onNavigate, isActive = true }: Props) {
  const { slug, openDoll, closeDoll } = useDollRoute();
  const [dolls, setDolls] = useState<DollSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [detail, setDetail] = useState<DollDetailData | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);
  const [detailError, setDetailError] = useState<string | null>(null);

  // Tiêu đề tab của danh sách (trang chi tiết tự đặt tên nàng).
  useDocumentTitle(isActive && !(slug && detail) ? t.dolls.pageTitle : null);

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

  // P07 — goToAsk(slug): lưu slug vào sessionStorage (CanvasWrapper xoá ?doll khi rời collections,
// nên cần kênh riêng để form Liên hệ biết đang hỏi về búp bê nào) + điều hướng.
  const goToAsk = (slug?: string) => {
    try {
      if (slug) sessionStorage.setItem('vitale:askDoll', slug);
      else sessionStorage.removeItem('vitale:askDoll');
    } catch {
      // sessionStorage có thể không khả dụng (SSR, private mode) — bỏ qua, vẫn chuyển màn được.
    }
    if (!onNavigate) return;
    const params: Record<string, string> = { topic: 'product' };
    if (slug) params.doll = slug;
    onNavigate('contact', params);
  };

  // ── Trang chi tiết ──────────────────────────────────────────────
  // Skeleton khi đang tải (giay-do-dam, không spinner quay)
  if (slug && detailLoading && !detail) {
    return (
      <div className="p-6 md:p-10 max-w-3xl mx-auto space-y-6 screen-enter">
        <div className="h-6 w-32 bg-giay-do-dam rounded animate-pulse" />
        <div className="h-12 w-3/4 bg-giay-do-dam rounded animate-pulse" />
        <div className="aspect-[4/5] w-full bg-giay-do-dam rounded animate-pulse" />
      </div>
    );
  }

  if (slug && detailError) {
    // Không tìm thấy
    return (
      <div className="p-6 md:p-10 max-w-3xl mx-auto space-y-6 screen-enter text-center">
        <h1 className="font-serif text-3xl font-black text-muc m-0">{t.dolls.notFound}</h1>
        <button
          type="button"
          onClick={closeDoll}
          className="bg-hong-sen hover:bg-hong-sen/90 text-white px-5 py-2.5 rounded-full text-sm font-semibold"
        >
          ← {t.dolls.backToAll}
        </button>
      </div>
    );
  }

  if (slug && detail) {
    return (
      <div className="screen-enter">
        <DollDetail
          doll={detail}
          t={t}
          language={language}
          isActive={isActive}
          onBack={closeDoll}
          onAsk={() => goToAsk(detail.slug)}
          onOpenPassport={onNavigate ? () => onNavigate('passport') : undefined}
        />
      </div>
    );
  }

  // ── Trang danh sách ──────────────────────────────────────────────────
  return (
    <div className="p-6 md:p-10 screen-enter">
      {loading ? (
        <p className="text-chu-phu text-center">…</p>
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