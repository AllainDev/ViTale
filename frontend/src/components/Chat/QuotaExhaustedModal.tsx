'use client';
import { useEffect, useRef } from 'react';
import { createPortal } from 'react-dom';
import { Flower2, Sparkles } from 'lucide-react';
import type { QuotaStatus } from '@/lib/api/quota';
import { useLanguage } from '@/context/LanguageContext';
import { tr } from '@/lib/i18n';
import UnlockGuide from '../dolls/UnlockGuide';

type Props = {
  status: QuotaStatus;
  onClose: () => void;
  onUpgrade: () => void;
};

/**
 * Màn hết lượt (V3-15, làm lại 2026-10-21): nền tối đặc, KHÔNG backdrop-blur — kính mờ đè lên canvas 3D đang vẽ
 * làm Chrome Android nháy ô đen (CompanionPanel còn tạm dừng 3D khi màn này mở).
 * Tài khoản thường ⇒ hình động mở hộp (`UnlockGuide compact`) + Quét mã + Nâng cấp + Để sau.
 * Premium / chủ búp bê ⇒ "Đã mở khoá Premium" + giờ có lượt mới (cửa sổ 24 h từ câu đầu, không reset 0h).
 */
export function QuotaExhaustedModal({ status, onClose, onUpgrade }: Props) {
  // F-044 fix: dùng project i18n (`tr(lang)`) thay vì `useTranslations` từ next-intl.
  const { language } = useLanguage();
  const all = tr(language);
  const t = all.quota.modal;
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

  const resetsAt = status.windowResetsAt ? new Date(status.windowResetsAt).toLocaleString(language, { hour: '2-digit', minute: '2-digit', day: 'numeric', month: 'numeric' }) : '—';
  const title = isPremiumEligible ? t.scanTitle : t.title;
  // V4-004: số câu búp bê mở lấy từ API; chưa có (backend cũ) ⇒ dùng câu chung, không hứa con số.
  const bodyText = (isPremiumEligible ? (status.premiumLimit ? t.scanBody : t.scanBodyGeneric) : t.body)
    .replace('{limit}', String(status.limit))
    .replace('{premiumLimit}', String(status.premiumLimit))
    .replace('{resetsAt}', resetsAt);

  // Portal ra body: khung Trợ lý có transform (screen-enter) làm `fixed` neo theo khung thay vì màn hình.
  // dvh (không phải vh): trên điện thoại 100vh cao hơn phần nhìn thấy ⇒ tiêu đề bị cắt.
  return createPortal(
    <div className="fixed inset-0 z-50 flex items-end justify-center bg-muc/60 p-3 sm:items-center"
      role="dialog" aria-modal="true" aria-labelledby="quota-modal-title">
      <div ref={panelRef} tabIndex={-1} className={`max-h-[calc(100dvh-1.5rem)] w-full ${isPremiumEligible ? 'max-w-xl' : 'max-w-md'} overflow-y-auto focus:outline-none rounded-3xl bg-kem px-4 pb-3 pt-5 text-center font-sans text-muc shadow-[0_24px_60px_-24px_rgba(43,39,35,0.6)] sm:p-6 dark:bg-[#2A2320] dark:text-kem`}>
        {!isPremiumEligible && (
          <>
            <span className="inline-flex items-center gap-1.5 rounded-full bg-vang-non px-3 py-1 text-xs font-bold text-muc">
              <Sparkles className="h-3.5 w-3.5" strokeWidth={1.75} aria-hidden="true" /> {t.unlockedBadge}
            </span>
            <span className="mx-auto mt-3 grid h-16 w-16 place-items-center rounded-full border border-vang-non bg-giay-vang text-hong-sen dark:bg-white/10" aria-hidden="true">
              <Flower2 className="h-7 w-7" strokeWidth={1.25} />
            </span>
          </>
        )}
        <h2 id="quota-modal-title" className={`${isPremiumEligible ? '' : 'mt-3'} font-serif text-xl leading-snug`}>{title}</h2>
        <p className="mt-2 text-sm text-nau-go dark:text-kem/80">{bodyText}</p>

        {isPremiumEligible ? (
          <>
            {/* Bấm "Quét mã ngay" trong hướng dẫn ⇒ đóng lớp khoá để máy quét (z-100) hiện rõ. */}
            <div className="mt-4 text-left" onClickCapture={(e) => { if ((e.target as Element).closest('a')) onClose(); }}>
              <UnlockGuide t={all} language={language} compact />
            </div>
            <div className="mt-2 flex flex-col gap-1">
              <button type="button"
                className="min-h-11 w-full rounded-full border-[1.5px] border-hong-sen px-4 text-sm font-bold text-hong-sen hover:bg-hong-sen/5 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-hong-sen dark:border-hong-phan dark:text-hong-phan"
                onClick={onUpgrade}>
                {t.upgrade}
              </button>
              <button type="button"
                className="min-h-11 w-full rounded-full px-4 text-sm text-chu-phu hover:text-muc focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen dark:text-kem/60"
                onClick={onClose}>
                {t.later}
              </button>
            </div>
          </>
        ) : (
          <button type="button"
            className="mt-5 min-h-11 w-full rounded-full border border-muc/15 bg-white px-4 text-sm font-bold text-muc hover:border-muc/40 focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen dark:bg-white/10 dark:text-kem"
            onClick={onClose}>
            {t.seeYou}
          </button>
        )}
      </div>
    </div>,
    document.body,
  );
}
