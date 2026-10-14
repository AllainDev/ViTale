'use client';
import { Sparkles } from 'lucide-react';
import { useChat } from '@/context/ChatContext';
import { tr } from '../../lib/i18n';

const MAX_SHOWN = 200;
const btn = 'min-h-11 rounded-full px-4 text-xs font-semibold touch-manipulation shadow-[0_4px_12px_-6px_rgba(184,58,114,0.4)] ' +
  'disabled:opacity-50 disabled:cursor-not-allowed';

/**
 * V4-05 (F12): câu khách gõ trước khi đăng nhập — hiện thẻ trên ô nhập, KHÔNG tự gửi.
 * Bấm "Hỏi Nàng Tấm" là thao tác của người dùng ⇒ trình duyệt cho phát giọng đọc, chữ chạy theo giọng.
 */
export function PendingQuestionCard() {
  const { pendingQuestion, quota, language, isStreaming, askPendingQuestion, dismissPendingQuestion } = useChat();
  const signedIn = quota?.mode === 'member_trial' || quota?.mode === 'premium';
  const t = tr(language).chat.pending;

  return (
    <div aria-live="polite" className="mx-auto w-full max-w-2xl px-3 sm:px-4">
      {pendingQuestion && signedIn && (
        <div className="mb-2 rounded-2xl bg-white/95 p-3 text-xs text-muc shadow-[0_4px_12px_-6px_rgba(184,58,114,0.4)]">
          <p className="flex items-center gap-1.5 font-semibold">
            <Sparkles className="h-3.5 w-3.5 text-hong-sen" aria-hidden="true" />
            {t.title}
          </p>
          <p className="mt-1 break-words">
            “{pendingQuestion.length > MAX_SHOWN ? pendingQuestion.slice(0, MAX_SHOWN) + '…' : pendingQuestion}”
          </p>
          <div className="mt-2 flex gap-2">
            <button type="button" onClick={() => void askPendingQuestion()} disabled={isStreaming}
              className={btn + ' bg-hong-sen text-white hover:opacity-90'}>
              {t.ask}
            </button>
            <button type="button" onClick={dismissPendingQuestion} className={btn + ' bg-white hover:bg-hong-nhat'}>
              {t.dismiss}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
