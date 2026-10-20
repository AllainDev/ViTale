'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { useChat } from '../../context/ChatContext';
import { pathFor } from '../../lib/routes';
import { getTranslation } from '../../lib/i18n';
import { useLanguage } from '../../context/LanguageContext';
import { Sparkles } from 'lucide-react';
import { toQuotaStatus } from '@/lib/api/quota';
import { QuotaIndicator } from './QuotaIndicator';

/** V3-08 + freemium: lượt còn lại (thường 5 / Premium hoặc đã quét QR 50) + QuotaIndicator (Dương). */
export function GuestQuotaBanner() {
  const { quota, refreshQuota } = useChat();
  const { language: currentLanguage } = useLanguage();
  const t = getTranslation(currentLanguage);
  const [hidden, setHidden] = useState(false);

  useEffect(() => {
    if (quota === null) void refreshQuota();
  }, [quota, refreshQuota]);

  if (quota === null || hidden || quota.mode === 'guest_demo' || !quota.limit || quota.remaining === null || quota.remaining <= 0) return null;

  const msg = (t.guest?.quotaBanner ?? 'Còn {n}/{total} câu hỏi hôm nay')
    .replace('{n}', String(quota.remaining))
    .replace('{total}', String(quota.limit));

  return (
    <div role="status" aria-live="polite" className="flex items-center gap-2 px-3 py-2 glass-tint-pink rounded-2xl text-xs text-muc">
      <Sparkles className="h-4 w-4 text-hong-sen" aria-hidden="true" />
      <span>{msg}</span>
      <QuotaIndicator status={toQuotaStatus(quota)} />
      {/* Tài khoản thường: chỉ đường tới Premium ngay từ đầu, không đợi hết lượt (20/10, mở bán). */}
      {quota.mode === 'member_trial' && (
        <Link href={pathFor(currentLanguage, 'premium')} className="font-bold text-hong-sen underline underline-offset-2 hover:text-muc">
          {t.guest?.upgrade}
        </Link>
      )}
      <button
        type="button"
        onClick={() => setHidden(true)}
        className="ml-auto text-chu-phu hover:text-muc"
        aria-label={currentLanguage === 'vi' ? 'Đóng thông báo' : 'Dismiss'}
      >
        ×
      </button>
    </div>
  );
}