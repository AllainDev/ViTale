'use client';

import { useEffect, useState } from 'react';
import { useChat } from '../../context/ChatContext';
import { getTranslation } from '../../lib/i18n';
import { useLanguage } from '../../context/LanguageContext';
import { Sparkles } from 'lucide-react';

/** V26: hiển thị "Còn N câu hỏi miễn phí" cho khách chưa sở hữu búp bê. */
export function GuestQuotaBanner() {
  const { quota, refreshQuota } = useChat();
  const { language: currentLanguage } = useLanguage();
  const t = getTranslation(currentLanguage);
  const [hidden, setHidden] = useState(false);

  useEffect(() => {
    if (quota === null) void refreshQuota();
  }, [quota, refreshQuota]);

  if (quota === null || hidden || quota.isOwner || quota.remaining <= 0) return null;

  const msg = (t.guest?.quotaBanner ?? 'Còn {n}/{total} câu hỏi miễn phí')
    .replace('{n}', String(quota.remaining))
    .replace('{total}', String(quota.limit));

  return (
    <div role="status" aria-live="polite" className="flex items-center gap-2 px-3 py-2 glass-tint-pink rounded-2xl text-xs text-muc">
      <Sparkles className="h-4 w-4 text-hong-sen" aria-hidden="true" />
      <span>{msg}</span>
      <button
        type="button"
        onClick={() => setHidden(true)}
        className="ml-auto text-chu-phu hover:text-muc"
        aria-label="Đóng thông báo"
      >
        ×
      </button>
    </div>
  );
}