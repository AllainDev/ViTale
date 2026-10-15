'use client';

import { useEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { format, tr } from '../../lib/i18n';
import { formatPremiumDate } from '../../lib/payments';
import { HeritageStamp } from '../ui/HeritageStamp';

export type CelebrationVariant = 'qr' | 'qr-owned' | 'online';

/** Mốc kịch bản (docs/v4/TASK-V4-19 bước 1): chữ hiện ở 1,4 s, nút ở 3,0 s. */
const TEXT_AT = 1400;
const DONE_AT = 3000;

/** 15 mảnh rơi (cánh sen / giấy dó) — cố định để không lệch giữa các lần render. */
const PIECES = [
  [6, 1.2, 1.5, 30, 220, 'sen'], [14, 1.45, 1.4, -24, -180, 'do'], [22, 1.3, 1.6, 18, 260, 'sen'],
  [30, 1.6, 1.3, -36, 200, 'do'], [38, 1.25, 1.7, 26, -240, 'sen'], [46, 1.5, 1.5, -18, 180, 'sen'],
  [54, 1.35, 1.6, 34, -200, 'do'], [62, 1.65, 1.35, -28, 240, 'sen'], [70, 1.2, 1.55, 22, -260, 'do'],
  [78, 1.55, 1.45, -32, 210, 'sen'], [86, 1.3, 1.65, 28, -190, 'sen'], [94, 1.7, 1.3, -20, 230, 'do'],
  [10, 1.75, 1.4, 16, -220, 'sen'], [50, 1.8, 1.35, -14, 250, 'do'], [90, 1.4, 1.5, -26, -210, 'sen'],
] as const;

const prefersReducedMotion = () =>
  typeof window !== 'undefined' && !!window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;

/**
 * V4-19: hiệu ứng mở khoá & chúc mừng dùng chung (quét QR, mua Premium online). ≈ 3 giây:
 * thẻ búp bê trượt lên → con dấu "đã mở khoá" đóng xuống → cánh sen / giấy dó rơi → "Chúc mừng!" → nút trò chuyện.
 * Chạm / bấm / Esc ⇒ nhảy tới khung cuối; giảm chuyển động ⇒ hiện thẳng khung cuối. Không thư viện mới (CSS keyframes).
 */
export default function UnlockCelebration({ variant, language, imageUrl, name, premiumUntil, onContinue, onClose }: {
  variant: CelebrationVariant;
  language: 'en' | 'vi';
  imageUrl?: string | null;
  name: string;
  /** Biến thể `online`: hạn Premium (ISO). */
  premiumUntil?: string | null;
  onContinue: () => void;
  /** Có ⇒ thêm nút "Đóng" (Esc ở khung cuối cũng đóng). */
  onClose?: () => void;
}) {
  const all = tr(language);
  const t = all.celebrate;
  const [reduce] = useState(prefersReducedMotion);
  const [done, setDone] = useState(reduce);
  const [textReady, setTextReady] = useState(false);
  const rootRef = useRef<HTMLDivElement>(null);
  const continueRef = useRef<HTMLButtonElement>(null);

  // Lịch chữ + nút. Chữ luôn chèn SAU khi mở (kể cả giảm chuyển động) để vùng role="status" được đọc.
  useEffect(() => {
    const timers = [window.setTimeout(() => setTextReady(true), reduce ? 50 : TEXT_AT)];
    if (!reduce) timers.push(window.setTimeout(() => setDone(true), DONE_AT));
    return () => timers.forEach((id) => window.clearTimeout(id));
  }, [reduce]);

  useEffect(() => { rootRef.current?.focus({ preventScroll: true }); }, []);
  useEffect(() => { if (done) continueRef.current?.focus({ preventScroll: true }); }, [done]);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.key !== 'Escape') return;
      if (!done) setDone(true);
      else onClose?.();
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [done, onClose]);

  const subline = variant === 'online'
    ? (premiumUntil ? format(t.online, { date: formatPremiumDate(premiumUntil, language) }) : '')
    : variant === 'qr-owned' ? all.scan.alreadyOwned : t.qr;
  const showText = textReady || done;

  if (typeof document === 'undefined') return null;
  // Portal ra body: màn có transform (screen-enter) làm `fixed` neo theo khung thay vì màn hình.
  return createPortal(
    <div ref={rootRef} tabIndex={-1} role="dialog" aria-modal="true" aria-label={t.title} data-testid="unlock-celebration"
      className={`celebrate fixed inset-0 z-[90] flex items-center justify-center overflow-hidden p-4 focus:outline-none ${done ? 'celebrate-done' : ''}`}
      onClick={() => { if (!done) setDone(true); }}>
      <div className="celebrate-backdrop absolute inset-0 bg-giay-do/90 backdrop-blur-sm" aria-hidden />
      {!done && (
        <div className="pointer-events-none absolute inset-0" aria-hidden>
          {PIECES.map(([left, delay, dur, drift, spin, kind], i) => (
            <span key={i} className={`celebrate-piece ${kind === 'sen' ? 'celebrate-piece-sen' : 'celebrate-piece-do'}`}
              style={{ left: `${left}%`, animationDelay: `${delay}s`, animationDuration: `${dur}s`, ['--drift' as string]: `${drift}px`, ['--spin' as string]: `${spin}deg` }} />
          ))}
        </div>
      )}

      <div className="relative flex w-full max-w-sm flex-col items-center text-center">
        <div className="celebrate-card relative rounded-2xl border-[6px] border-kem bg-white p-2 shadow-[0_24px_60px_-24px_rgba(43,39,35,0.45)]">
          {imageUrl
            // eslint-disable-next-line @next/next/no-img-element -- ảnh búp bê (R2 hoặc tĩnh), khung cố định
            ? <img src={imageUrl} alt="" width={176} height={220} className="h-[220px] w-44 rounded-lg bg-giay-do-dam object-cover" />
            : <div className="h-[220px] w-44 rounded-lg bg-hong-nhat" />}
          <p className="pt-2 font-heading text-lg text-muc">{name}</p>
          <div className="celebrate-stamp absolute -right-9 -top-7">
            <HeritageStamp label={t.stamp} size={92} ariaLabel={t.stamp} rotation={-10} />
          </div>
        </div>

        <div role="status" aria-live="polite" className="mt-6 min-h-[4.5rem]">
          {showText && (
            <div className="celebrate-up">
              <h2 className="font-heading text-3xl text-hong-sen">{t.title}</h2>
              {subline && <p className="mt-1 text-sm text-chu-phu">{subline}</p>}
            </div>
          )}
        </div>

        <div className="mt-4 flex min-h-11 w-full flex-col items-center gap-2">
          {done ? (
            <>
              <button ref={continueRef} type="button" onClick={(e) => { e.stopPropagation(); onContinue(); }}
                className="celebrate-up inline-flex min-h-11 items-center justify-center rounded-full bg-hong-sen px-6 text-sm font-semibold text-white shadow-md hover:bg-hong-sen/90 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-vang-non">
                {format(t.chatWith, { name })}
              </button>
              {onClose && (
                <button type="button" onClick={(e) => { e.stopPropagation(); onClose(); }}
                  className="inline-flex min-h-11 items-center justify-center rounded-full px-5 text-sm text-chu-phu hover:text-muc focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
                  {all.ui.close}
                </button>
              )}
            </>
          ) : (
            <p className="text-xs text-chu-phu">{t.skipHint}</p>
          )}
        </div>
      </div>
    </div>,
    document.body,
  );
}
