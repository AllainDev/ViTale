'use client';
import { useEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { Lock } from 'lucide-react';
import type { QuotaStatus } from '@/lib/api/quota';
import { useLanguage } from '@/context/LanguageContext';
import { tr } from '@/lib/i18n';
import UnlockGuide from '../dolls/UnlockGuide';

type Props = {
  status: QuotaStatus;
  onClose: () => void;
  onUpgrade: () => void;
  onAskGreeting: () => void | Promise<void>;
};

/**
 * Màn khoá khi hết lượt (V3-15): nền kính mờ, ổ khoá nét mảnh, giọng ấm (không chữ đỏ).
 * Tài khoản thường hết lượt (CHAT_MEMBER_DAILY_LIMIT, mặc định 3) ⇒ mời quét QR trên thẻ câu chuyện + `UnlockGuide compact`;
 * Premium / chủ búp bê hết lượt (CHAT_PREMIUM_DAILY_LIMIT) ⇒ hẹn lượt mới.
 */
export function QuotaExhaustedModal({ status, onClose, onUpgrade, onAskGreeting }: Props) {
  // F-044 fix: dùng project i18n (`tr(lang)`) thay vì `useTranslations` từ next-intl.
  const { language } = useLanguage();
  const all = tr(language);
  const t = all.quota.modal;
  const [busy, setBusy] = useState(false);
  const panelRef = useRef<HTMLDivElement>(null);

  // Anonymous users must register before they can buy premium; Premium users have nothing to upgrade
  const isPremiumEligible = !status.isAnonymous && !status.isPremium;

  // Focus vào khung (không vào nút cuối) để khung không tự cuộn mất tiêu đề.
  useEffect(() => { panelRef.current?.focus({ preventScroll: true }); }, []);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') onClose(); };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [onClose]);

  const handleAskGreeting = async () => {
    setBusy(true);
    try {
      await onAskGreeting();
    } finally {
      setBusy(false);
    }
  };

  const resetsAt = status.windowResetsAt ? new Date(status.windowResetsAt).toLocaleString(language, { hour: '2-digit', minute: '2-digit', day: 'numeric', month: 'numeric' }) : '—';
  const title = isPremiumEligible ? t.scanTitle : t.title;
  // V4-004: số câu búp bê mở lấy từ API; chưa có (backend cũ) ⇒ dùng câu chung, không hứa con số.
  const bodyText = (isPremiumEligible && status.premiumLimit ? t.scanBody : t.body)
    .replace('{limit}', String(status.limit))
    .replace('{premiumLimit}', String(status.premiumLimit))
    .replace('{resetsAt}', resetsAt);

  // Portal ra body: khung Trợ lý có transform (screen-enter) làm `fixed` neo theo khung thay vì màn hình.
  return createPortal(
    <div className="fixed inset-0 z-50 flex items-end justify-center bg-muc/20 p-3 pt-20 backdrop-blur-sm sm:items-center"
      role="dialog" aria-modal="true" aria-labelledby="quota-modal-title">
      <div ref={panelRef} tabIndex={-1} className={`max-h-[calc(100vh-7rem)] w-full ${isPremiumEligible ? 'max-w-xl' : 'max-w-md'} overflow-y-auto focus:outline-none rounded-3xl border border-white/60 bg-white/75 p-6 text-center text-muc shadow-[0_24px_60px_-24px_rgba(43,39,35,0.45)] backdrop-blur-xl dark:border-white/10 dark:bg-[#2A2320]/80 dark:text-kem`}>
        <span className="mx-auto grid h-14 w-14 place-items-center rounded-full border border-vang-non/70 text-nau-go dark:text-kem/80" aria-hidden="true">
          <Lock className="h-6 w-6" strokeWidth={1.25} />
        </span>
        <h2 id="quota-modal-title" className="mt-4 font-serif text-xl leading-snug">{title}</h2>
        <p className="mt-2 text-sm text-nau-go dark:text-kem/80">{bodyText}</p>

        {isPremiumEligible && (
          // Bấm "Quét mã ngay" trong hướng dẫn ⇒ đóng lớp khoá để máy quét (z-100) hiện rõ.
          <div className="mt-4 text-left" onClickCapture={(e) => { if ((e.target as Element).closest('a')) onClose(); }}>
            <UnlockGuide t={all} language={language} compact />
          </div>
        )}

        <div className="mt-5 flex flex-col gap-2">
          <button
            type="button"
            className="min-h-11 w-full rounded-full border border-muc/15 bg-white px-4 text-sm font-semibold text-muc hover:border-muc/40 disabled:opacity-50 focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen dark:bg-white/10 dark:text-kem"
            onClick={handleAskGreeting}
            disabled={busy}
          >
            {t.askGreeting}
          </button>
          {isPremiumEligible && (
            <button type="button"
              className="min-h-11 w-full rounded-full px-4 text-sm text-nau-go underline-offset-4 hover:underline focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen dark:text-kem/80"
              onClick={onUpgrade}>
              {t.upgrade}
            </button>
          )}
          <button
            type="button"
            className="min-h-11 w-full rounded-full px-4 text-sm text-chu-phu hover:text-muc focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen dark:text-kem/60"
            onClick={onClose}
          >
            {t.later}
          </button>
        </div>
      </div>
    </div>,
    document.body,
  );
}
