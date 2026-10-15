'use client';

import { useState } from 'react';
import { useChat } from '../../context/ChatContext';
import { useLanguage } from '../../context/LanguageContext';
import { toQuotaStatus } from '@/lib/api/quota';
import { pathFor } from '@/lib/routes';
import { getOfferCached } from '@/lib/payments';
import { QuotaExhaustedModal } from './QuotaExhaustedModal';

/** Hết lượt hỏi (thường hoặc Premium): mở QuotaExhaustedModal (Dương) — nâng cấp, xin lời chào, hoặc để sau. */
export function GuestLockOverlay() {
  const { quota, requestGreeting } = useChat();
  const { language } = useLanguage();
  const [dismissedAt, setDismissedAt] = useState<string | null>(null);

  // Khách hết lượt: thanh mời đăng nhập ngay trên ô nhập (GuestDemo) là đủ — không mở modal nâng cấp.
  if (quota === null || !quota.locked || quota.mode === 'guest_demo' || dismissedAt === (quota.resetAt ?? '')) return null;

  const close = () => setDismissedAt(quota.resetAt ?? '');
  return (
    <QuotaExhaustedModal
      status={toQuotaStatus(quota)}
      onClose={close}
      // V4-18: bán Premium online đã bật ⇒ màn Premium; chưa bật / lỗi ⇒ trang Liên hệ như cũ.
      onUpgrade={async () => window.location.assign(pathFor(language, (await getOfferCached())?.enabled ? 'premium' : 'contact'))}
      onAskGreeting={async () => { await requestGreeting(); close(); }}
    />
  );
}
