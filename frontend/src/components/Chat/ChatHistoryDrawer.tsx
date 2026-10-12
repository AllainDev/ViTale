'use client';
import { tr, format } from '../../lib/i18n';
import { UNTITLED_SESSION } from './chatHistory';
import { useEffect, useRef } from 'react';
import { Plus, Trash2, MessageSquare, X } from 'lucide-react';
import { useChat } from '@/context/ChatContext';
import type { StoredSession } from './chatHistory';

interface ChatHistoryDrawerProps {
  isOpen: boolean;
  onClose: () => void;
}

function formatTimestamp(ts: number, lang: 'vi' | 'en' = 'vi'): string {
  const d = new Date(ts);
  const now = new Date();
  const diffMs = now.getTime() - ts;
  const diffMin = Math.floor(diffMs / 60_000);
  const diffHr = Math.floor(diffMs / 3_600_000);
  const diffDay = Math.floor(diffMs / 86_400_000);

  const time = d.toLocaleTimeString(lang === 'vi' ? 'vi-VN' : 'en-US', {
    hour: '2-digit', minute: '2-digit',
  });

  if (diffMin < 1) return tr(lang).chat.justNow;
  if (diffMin < 60) return format(tr(lang).chat.minutesAgo, { n: diffMin });
  if (diffHr < 24) return `${diffHr}h`;
  if (diffDay < 7) return `${diffDay}d`;
  return `${d.getDate()}/${d.getMonth() + 1}`;
}

export function ChatHistoryDrawer({ isOpen, onClose }: ChatHistoryDrawerProps) {
  const { language, sessions, loadSession, removeSessionById, startNewChat, sessionId } = useChat();
  const drawerRef = useRef<HTMLDivElement>(null);
  const closeBtnRef = useRef<HTMLButtonElement>(null);

  // Focus close button when drawer opens (a11y)
  useEffect(() => {
    if (isOpen) {
      // Small delay so the slide-in animation has time to start
      const t = setTimeout(() => closeBtnRef.current?.focus(), 100);
      return () => clearTimeout(t);
    }
  }, [isOpen]);

  // Esc to close
  useEffect(() => {
    if (!isOpen) return;
    const handler = (e: KeyboardEvent) => {
      if (e.key === 'Escape') onClose();
    };
    window.addEventListener('keydown', handler);
    return () => window.removeEventListener('keydown', handler);
  }, [isOpen, onClose]);

  const handleSelect = (s: StoredSession) => {
    loadSession(s.id);
    onClose();
  };

  const handleNew = () => {
    startNewChat();
    onClose();
  };

  const handleDelete = (e: React.MouseEvent, id: string) => {
    e.stopPropagation();
    if (!window.confirm(tr(language).chat.deleteConfirm)) return;
    removeSessionById(id);
  };

  const newLabel = tr(language).chat.newChat;
  const emptyLabel = tr(language).chat.historyEmpty;
  const titleLabel = tr(language).chat.chatHistory;

  return (
    <>
      {/* Backdrop */}
      <div
        onClick={onClose}
        aria-hidden="true"
        className={
          'fixed inset-0 z-40 bg-[#2B2723]/30 backdrop-blur-sm transition-opacity duration-300 ' +
          (isOpen ? 'opacity-100' : 'opacity-0 pointer-events-none')
        }
      />

      {/* Drawer: w-full on mobile (max-w-sm), w-80 on desktop, slides from left */}
      <div
        ref={drawerRef}
        role="dialog"
        aria-label={titleLabel}
        aria-modal="true"
        className={
          'fixed top-0 left-0 z-50 h-full w-full sm:w-80 sm:max-w-[85vw] ' +
          'bg-kem dark:bg-[#1C1714] ' +
          'border-r border-hong-phan/60 dark:border-white/10 ' +
          'shadow-2xl ' +
          'transition-transform duration-300 ease-out ' +
          'flex flex-col ' +
          (isOpen ? 'translate-x-0' : '-translate-x-full')
        }
      >
        {/* Header */}
        <header className="flex items-center justify-between p-3 sm:p-4 border-b border-hong-phan/60 dark:border-white/10">
          <h2 className="font-serif text-base sm:text-lg font-bold text-muc dark:text-kem">
            {titleLabel}
          </h2>
          <button
            ref={closeBtnRef}
            onClick={onClose}
            aria-label={tr(language).chat.close}
            className="w-9 h-9 rounded-full flex items-center justify-center
                       text-stone-600 dark:text-gray-300
                       hover:bg-hong-nhat dark:hover:bg-white/10
                       transition-colors touch-manipulation"
          >
            <X className="w-5 h-5" />
          </button>
        </header>

        {/* New chat button */}
        <div className="p-3 border-b border-hong-phan/60 dark:border-white/10">
          <button
            onClick={handleNew}
            className="w-full flex items-center justify-center gap-2
                       py-2.5 px-4 rounded-xl
                       bg-vang-non hover:bg-[#F2D27A]
                       text-muc font-medium text-sm
                       shadow-sm transition-all active:scale-[0.98] touch-manipulation"
          >
            <Plus className="w-4 h-4" />
            {newLabel}
          </button>
        </div>

        {/* Sessions list */}
        <div className="flex-1 overflow-y-auto p-2 sm:p-3">
          {sessions.length === 0 ? (
            <div className="flex flex-col items-center justify-center text-center py-12 px-4 gap-2">
              <MessageSquare className="w-10 h-10 text-stone-300 dark:text-stone-600" />
              <p className="text-sm text-stone-500 dark:text-gray-400">{emptyLabel}</p>
            </div>
          ) : (
            <ul className="space-y-1">
              {sessions.map((s) => {
                const isActive = s.id === sessionId;
                return (
                  <li key={s.id}>
                    <div
                      role="button"
                      tabIndex={0}
                      onClick={() => handleSelect(s)}
                      onKeyDown={(e) => {
                        // Enter trên nút xoá bên trong không được mở luôn cuộc trò chuyện.
                        if (e.target !== e.currentTarget) return;
                        if (e.key === 'Enter' || e.key === ' ') {
                          e.preventDefault();
                          handleSelect(s);
                        }
                      }}
                      className={
                        'group w-full text-left p-3 rounded-xl cursor-pointer ' +
                        'transition-colors touch-manipulation focus:outline-none ' +
                        'focus:ring-2 focus:ring-hong-sen/40 ' +
                        (isActive
                          ? 'bg-hong-nhat dark:bg-hong-sen/15 border border-hong-phan'
                          : 'hover:bg-vang-nhat/70 dark:hover:bg-white/5 border border-transparent')
                      }
                    >
                      <div className="flex items-start justify-between gap-2">
                        <div className="flex-1 min-w-0">
                          <p className={
                            'font-medium text-sm truncate ' +
                            (isActive
                              ? 'text-hong-sen dark:text-hong-phan'
                              : 'text-muc dark:text-kem')
                          }>
                            {s.title === UNTITLED_SESSION ? newLabel : s.title}
                          </p>
                          <p className="text-xs text-stone-500 dark:text-gray-400 mt-0.5">
                            {s.messages.length} {tr(language).chat.messagesShort} · {formatTimestamp(s.updatedAt, language)}
                          </p>
                        </div>
                        <button
                          onClick={(e) => handleDelete(e, s.id)}
                          aria-label={tr(language).chat.delete}
                          title={tr(language).chat.delete}
                          // Luôn hiện (trước: chỉ hiện khi hover ⇒ điện thoại không bao giờ thấy).
                          className="w-8 h-8 rounded-full flex items-center justify-center
                                     text-stone-400 hover:text-red-500 hover:bg-red-50 dark:hover:bg-red-900/20
                                     transition-all touch-manipulation shrink-0"
                        >
                          <Trash2 className="w-4 h-4" />
                        </button>
                      </div>
                    </div>
                  </li>
                );
              })}
            </ul>
          )}
        </div>
      </div>
    </>
  );
}