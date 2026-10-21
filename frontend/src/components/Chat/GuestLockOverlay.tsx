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
 * Hết lượt hỏi (thường hoặc Premium): mở QuotaExhaustedModal (Dương) — mở khoá bằng QR búp bê, nâng cấp, hoặc để sau.
 * Câu hỏi cuối (vd câu 3/3) vẫn được trả lời trọn: modal chỉ hiện khi chữ đã stream xong VÀ giọng đọc đã dứt.
 * `onOpenChange`: CompanionPanel tạm dừng vẽ 3D khi modal mở (canvas vẽ liên tục dưới lớp phủ làm Chrome Android nháy đen).
 */
export function GuestLockOverlay({ onOpenChange }: { onOpenChange?: (open: boolean) => void } = {}) {
  const { quota, isStreaming } = useChat();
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

  const open = quota !== null && lockKey !== null && readyFor === lockKey && dismissedAt !== lockKey;
  useEffect(() => { onOpenChange?.(open); }, [open, onOpenChange]);
  if (!open) return null;

  const close = () => setDismissedAt(lockKey);
  return (
    <QuotaExhaustedModal
      status={toQuotaStatus(quota)}
      onClose={close}
      // V4-18: bán Premium online đã bật ⇒ màn Premium; chưa bật / lỗi ⇒ trang Liên hệ như cũ.
      onUpgrade={async () => window.location.assign(pathFor(language, (await getOfferCached())?.enabled ? 'premium' : 'contact'))}
    />
  );
}
