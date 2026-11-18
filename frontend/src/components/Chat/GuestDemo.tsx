'use client';

import { Lock } from 'lucide-react';
import { pathFor } from '../../lib/routes';
import { useChat } from '../../context/ChatContext';
import { useLanguage } from '../../context/LanguageContext';
import { getTranslation } from '../../lib/i18n';

/**
 * Khách chưa đăng nhập hết lượt hỏi (theo IP) ⇒ thanh mời đăng nhập trên ô nhập.
 * Chủ dự án 18/11: bỏ 4 chip demo + thanh đếm "Còn n/10" — còn lượt thì không hiện gì.
 */
export function GuestDemo() {
  const { quota } = useChat();
  const { language: siteLanguage } = useLanguage();
  const t = getTranslation(siteLanguage);

  if (!quota || quota.mode !== 'guest_demo' || !quota.locked || quota.limit == null) return null;
  const loginHref = () => `${pathFor(siteLanguage, 'auth')}?returnTo=${encodeURIComponent(window.location.pathname + window.location.search)}`;

  return (
    // Cùng cột với khung chat + ô nhập (max-w-2xl, căn giữa).
    <div className="mx-auto w-full max-w-2xl px-3 sm:px-4">
      <div role="status" aria-live="polite" data-testid="guest-quota-bar"
           className="mb-2 flex items-center gap-2.5 rounded-2xl border border-white/60 bg-white/75 py-1.5 pl-3 pr-1.5 text-xs text-muc backdrop-blur-md sm:text-sm dark:border-white/10 dark:bg-[#2A2320]/75 dark:text-kem">
        <Lock className="h-4 w-4 shrink-0 text-nau-go dark:text-kem/70" strokeWidth={1.5} aria-hidden="true" />
        <span className="flex-1 leading-snug">
          {t.chat.guestLimitReached.replace('{total}', String(quota.limit))}
        </span>
        <button type="button" onClick={() => window.location.assign(loginHref())}
          className="min-h-11 shrink-0 rounded-full bg-vang-non px-4 font-semibold text-muc hover:bg-[#F2D27A] focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
          {t.chat.signIn}
        </button>
      </div>
    </div>
  );
}
