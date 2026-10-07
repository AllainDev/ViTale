'use client';
import { useState } from 'react';
import type { QuotaStatus } from '@/lib/api/quota';
import { useLanguage } from '@/context/LanguageContext';
import { tr } from '@/lib/i18n';

type Props = {
  status: QuotaStatus;
  onClose: () => void;
  onUpgrade: () => void;
  onAskGreeting: () => void | Promise<void>;
};

export function QuotaExhaustedModal({ status, onClose, onUpgrade, onAskGreeting }: Props) {
  // F-044 fix: dùng project i18n (`tr(lang)`) thay vì `useTranslations` từ next-intl.
  const { language } = useLanguage();
  const t = tr(language).quota.modal;
  const [busy, setBusy] = useState(false);

  // Anonymous users must register before they can buy premium; Premium users have nothing to upgrade
  const isPremiumEligible = !status.isAnonymous && !status.isPremium;

  const handleAskGreeting = async () => {
    setBusy(true);
    try {
      await onAskGreeting();
    } finally {
      setBusy(false);
    }
  };

  // Placeholder replacement (thay cho ICU formatter của next-intl)
  const bodyText = t.body
    .replace('{limit}', String(status.limit))
    .replace('{resetsAt}', status.windowResetsAt
      ? new Date(status.windowResetsAt).toLocaleString()
      : '—');

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/40"
      role="dialog"
      aria-labelledby="quota-modal-title"
    >
      <div className="w-full max-w-md rounded-lg bg-white p-6 shadow-xl">
        <h2 id="quota-modal-title" className="text-lg font-semibold">
          {t.title}
        </h2>
        <p className="mt-2 text-sm text-stone-700">
          {bodyText}
        </p>

        {isPremiumEligible && (
          <div className="mt-4 whitespace-pre-line rounded bg-amber-50 p-3 text-xs text-amber-900">
            {t.premiumTeaser}
          </div>
        )}

        <div className="mt-6 flex flex-col gap-2">
          {isPremiumEligible && (
            <button
              type="button"
              className="w-full rounded bg-amber-600 px-4 py-2 text-sm font-semibold text-white hover:bg-amber-700"
              onClick={onUpgrade}
            >
              {t.upgrade}
            </button>
          )}
          <button
            type="button"
            className="w-full rounded border border-stone-300 px-4 py-2 text-sm hover:bg-stone-50 disabled:opacity-50"
            onClick={handleAskGreeting}
            disabled={busy}
          >
            {t.askGreeting}
          </button>
          <button
            type="button"
            className="w-full text-sm text-stone-500 hover:text-stone-700"
            onClick={onClose}
          >
            {t.later}
          </button>
        </div>
      </div>
    </div>
  );
}