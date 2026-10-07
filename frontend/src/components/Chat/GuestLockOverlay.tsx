'use client';

import { Lock } from 'lucide-react';
import { useChat } from '../../context/ChatContext';
import { getTranslation } from '../../lib/i18n';
import { useLanguage } from '../../context/LanguageContext';

interface GuestLockOverlayProps {
  onUnlock?: () => void;
}

/** V26: lớp khoá khi hết câu hỏi miễn phí — mời quét QR hoặc đăng nhập. */
export function GuestLockOverlay({ onUnlock }: GuestLockOverlayProps) {
  const { quota } = useChat();
  const { language: currentLanguage } = useLanguage();
  const t = getTranslation(currentLanguage);

  if (quota === null || !quota.locked) return null;

  return (
    <div role="dialog" aria-modal="true" aria-labelledby="guest-lock-title"
      className="absolute inset-0 z-30 grid place-items-center backdrop-blur-sm bg-trang-nho/80">
      <div className="glass-strong rounded-2xl border border-muc/10 p-6 max-w-sm text-center">
        <Lock className="h-8 w-8 text-hong-sen mx-auto mb-3" aria-hidden="true" />
        <h2 id="guest-lock-title" className="font-heading text-lg text-muc mb-2">
          {t.guest?.lockTitle ?? 'Bạn đã dùng hết câu hỏi miễn phí'}
        </h2>
        <p className="text-sm text-chu-phu mb-4">
          {t.guest?.lockBody ?? 'Quét mã QR trên thiệp búp bê để tiếp tục trò chuyện với Nàng Tấm.'}
        </p>
        {onUnlock && (
          <button
            type="button"
            onClick={onUnlock}
            className="px-4 py-2 bg-hong-sen text-trang-nho rounded-full font-bold text-sm hover:bg-hong-sen/90"
          >
            {t.guest?.lockAction ?? 'Quét QR'}
          </button>
        )}
      </div>
    </div>
  );
}