'use client';

import { useEffect, useState, useSyncExternalStore } from 'react';
import { useChat } from '../../context/ChatContext';
import { useLanguage } from '../../context/LanguageContext';
import { toQuotaStatus } from '@/lib/api/quota';
import { pathFor } from '@/lib/routes';
import { getOfferCached } from '@/lib/payments';
import { isSpeechBusy, subscribeSpeech } from '@/lib/tts';
import { QuotaExhaustedModal } from './QuotaExhaustedModal';

/** Chờ thêm sau khi câu trả lời cuối đã chạy xong chữ + giọng, để khách đọc trọn rồi mới che màn hình. */
export const LOCK_DELAY_MS = 2500;

/**
 * Hết lượt hỏi (thường hoặc Premium): mở QuotaExhaustedModal (Dương) — mở khoá bằng QR búp bê, nâng cấp, xin lời chào, hoặc để sau.
 * Câu hỏi cuối (vd câu 3/3) vẫn được trả lời trọn: modal chỉ hiện khi chữ đã stream xong VÀ giọng đọc đã dứt.
 */
export function GuestLockOverlay() {
  const { quota, requestGreeting, isStreaming } = useChat();
  const { language } = useLanguage();
  const speaking = useSyncExternalStore(subscribeSpeech, isSpeechBusy, () => false);
  const [dismissedAt, setDismissedAt] = useState<string | null>(null);
  const [readyFor, setReadyFor] = useState<string | null>(null);

  // Khách hết lượt: thanh mời đăng nhập ngay trên ô nhập (GuestDemo) là đủ — không mở modal nâng cấp.
  const lockKey = quota && quota.locked && quota.mode !== 'guest_demo' && !isStreaming && !speaking ? (quota.resetAt ?? '') : null;
  useEffect(() => {
    if (lockKey === null) return;
    const t = setTimeout(() => setReadyFor(lockKey), LOCK_DELAY_MS);
    return () => clearTimeout(t);
  }, [lockKey]);

  if (quota === null || lockKey === null || readyFor !== lockKey || dismissedAt === lockKey) return null;

  const close = () => setDismissedAt(lockKey);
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
