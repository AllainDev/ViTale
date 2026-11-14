'use client';
import { tr } from '../../lib/i18n';
import { useState, useRef, useEffect } from 'react';
import { Send, Lock } from 'lucide-react';
import { useChat } from '@/context/ChatContext';
import { useLanguage } from '@/context/LanguageContext';
import { savePendingChat } from '@/lib/pendingChat';
import { pathFor } from '../../lib/routes';

interface CompanionInputProps {
  onSend: (text: string) => void;
  /** When provided, input auto-fills (used for voice transcript). */
  initialValue?: string;
}

export function CompanionInput({ onSend, initialValue = '' }: CompanionInputProps) {
  const { isStreaming, language, quota } = useChat();
  const { language: siteLanguage } = useLanguage();
  const [text, setText] = useState(initialValue);
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    if (initialValue) {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- điền sẵn ô nhập khi prop initialValue đổi (gợi ý được chọn)
      setText(initialValue);
      inputRef.current?.focus({ preventScroll: true });
    }
  }, [initialValue]);

  // Khách hết lượt hỏi thật: nút gửi / Enter ⇒ lưu câu đang gõ (nếu có) + sang đăng nhập;
  // đăng nhập xong quay lại đây thấy thẻ "Hỏi Nàng Tấm" (V4-05, PendingQuestionCard) — không tự gửi.
  const guestLocked = quota?.mode === 'guest_demo' && quota.locked;
  const handleSend = () => {
    const trimmed = text.trim();
    if (isStreaming || (!trimmed && !guestLocked)) return;
    if (guestLocked) {
      if (trimmed) savePendingChat(trimmed);
      const returnTo = typeof window !== 'undefined' ? window.location.pathname + window.location.search : pathFor(siteLanguage, 'assistant');
      window.location.assign(`${pathFor(siteLanguage, 'auth')}?returnTo=${encodeURIComponent(returnTo)}`);
      return;
    }
    onSend(trimmed);
    setText('');
  };

  const handleKeyDown = (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Enter' && !e.shiftKey) {
      e.preventDefault();
      handleSend();
    }
  };

  const placeholder = guestLocked
    ? (tr(language).chat.inputPlaceholderLocked ?? tr(language).chat.inputPlaceholder)
    : tr(language).chat.inputPlaceholder;
  const sendLabel = tr(language).chat.send;
  const inputLabel = tr(language).chat.inputLabel;

  return (
    <div className="w-full px-3 sm:px-4 pb-[max(1rem,env(safe-area-inset-bottom))] pt-6 z-30
                    bg-gradient-to-t from-hong-nhat via-hong-nhat/80 to-transparent
                    dark:from-[#26191E] dark:via-[#26191E]/80">
      <div className="flex items-center gap-2 max-w-2xl mx-auto p-1.5 pl-2 rounded-full
                      bg-white dark:bg-[#2A2320]
                      border border-hong-phan dark:border-white/10
                      shadow-[0_10px_30px_-12px_rgba(113,91,66,0.5)]
                      focus-within:border-hong-sen/70 focus-within:ring-4 focus-within:ring-hong-phan/40
                      dark:focus-within:ring-hong-sen/20
                      transition-all">
        <label htmlFor="chat-input" className="sr-only">
          {inputLabel}
        </label>
        {guestLocked && (
          <span className="grid h-7 w-7 place-items-center text-chu-phu" aria-hidden="true">
            <Lock className="h-4 w-4" />
          </span>
        )}
        <input
          id="chat-input"
          ref={inputRef}
          type="text"
          value={text}
          onChange={(e) => setText(e.target.value)}
          onKeyDown={handleKeyDown}
          placeholder={placeholder}
          disabled={isStreaming}
          aria-label={inputLabel}
          // Điện thoại 16 px: chữ < 16 px ⇒ iPhone tự phóng to trang khi chạm ô nhập và không thu lại sau khi đóng bàn phím.
          className="flex-1 min-w-0 px-3 py-2.5 bg-transparent
                     text-muc dark:text-kem
                     placeholder:text-chu-phu/70 dark:placeholder:text-kem/40
                     focus:outline-none disabled:opacity-50 text-base sm:text-sm"
        />
        <button
          onClick={handleSend}
          disabled={isStreaming || (!guestLocked && !text.trim())}
          aria-label={guestLocked ? placeholder : sendLabel}
          className="w-11 h-11 shrink-0 rounded-full
                     bg-vang-non text-muc
                     hover:bg-[#F2D27A] hover:-translate-y-0.5 hover:shadow-md
                     disabled:opacity-40 disabled:cursor-not-allowed disabled:hover:translate-y-0 disabled:hover:shadow-none
                     flex items-center justify-center
                     transition-all active:scale-95 touch-manipulation
                     focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen/60"
        >
          <Send className="w-[18px] h-[18px] -ml-0.5" />
        </button>
      </div>
    </div>
  );
}
