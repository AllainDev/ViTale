'use client';
import { Menu, Sun, Moon } from 'lucide-react';
import { useTheme } from '@/context/ThemeContext';
import { tr } from '../../lib/i18n';
import { useChat } from '@/context/ChatContext';
import { DollSwitcher } from './DollSwitcher';
import { navigateTo } from '../dolls/PendingClaimRunner';
import { pathFor } from '../../lib/routes';

interface CompanionTopBarProps {
  onHistoryClick: () => void;
}

export function CompanionTopBar({ onHistoryClick }: CompanionTopBarProps) {
  const { theme, toggleTheme } = useTheme();
  const { language } = useChat();
  const tc = tr(language).chat;
  const isDark = theme === 'dark';

  const roundBtn =
    'w-10 h-10 rounded-full flex items-center justify-center ' +
    'bg-white/80 dark:bg-white/10 border border-hong-phan/70 dark:border-white/15 ' +
    'text-muc dark:text-kem shadow-sm backdrop-blur ' +
    'hover:text-hong-sen hover:border-hong-sen/60 dark:hover:text-hong-phan ' +
    'transition-all active:scale-95 touch-manipulation ' +
    'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen/50';

  return (
    <div className="absolute top-0 left-0 right-0 h-16 z-30 px-3 sm:px-5
                    flex items-center justify-between pointer-events-none
                    [&>*]:pointer-events-auto">
      <div className="flex items-center gap-2">
        <button
          onClick={onHistoryClick}
          aria-label={tc.chatHistory}
          data-testid="hamburger-button"
          className={roundBtn}
        >
          <Menu className="w-5 h-5" />
        </button>
        {/* V12: chọn búp bê; "mở khoá thêm" ⇒ máy quét (?scan=1, V11) */}
        <DollSwitcher onScanMore={() => navigateTo(`${pathFor(language, 'assistant')}?scan=1`)} />
      </div>

      {/* Công tắc sáng/tối */}
      <button
        onClick={toggleTheme}
        aria-label={isDark ? tc.lightMode : tc.darkMode}
        aria-pressed={isDark}
        data-testid="theme-toggle"
        className="relative w-14 h-8 rounded-full border shadow-sm
                   bg-vang-nhat border-vang-non/60
                   dark:bg-[#3A2E28] dark:border-white/15
                   transition-colors duration-300 touch-manipulation
                   focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen/50"
      >
        <span
          className="absolute top-[3px] left-[3px] w-6 h-6 rounded-full
                     bg-white dark:bg-kem shadow
                     transition-transform duration-300 ease-out
                     flex items-center justify-center text-hong-sen"
          style={{ transform: isDark ? 'translateX(24px)' : 'translateX(0)' }}
        >
          {isDark ? <Moon className="w-3.5 h-3.5" /> : <Sun className="w-3.5 h-3.5" />}
        </span>
      </button>
    </div>
  );
}
