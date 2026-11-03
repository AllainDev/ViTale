'use client';
import { useSyncExternalStore } from 'react';
import { Menu, Sun, Moon, Volume2, VolumeX } from 'lucide-react';
import { useTheme } from '@/context/ThemeContext';
import { isSpeechPlaying, isVoiceMuted, setVoiceMuted, subscribeSpeech } from '@/lib/tts';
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
  const muted = useSyncExternalStore(subscribeSpeech, isVoiceMuted, () => false);
  const speaking = useSyncExternalStore(subscribeSpeech, isSpeechPlaying, () => false);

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

      <div className="flex items-center gap-2">
      {/* Bật / tắt giọng Nàng Tấm: tắt thì chỉ còn chữ (không gọi TTS). 40 px như nút menu (đủ lớn để chạm trên điện thoại);
          đang nói ⇒ vòng sóng nhẹ (biết bấm đây để tắt); đã tắt ⇒ nền hồng + loa gạch. Tailwind 4: hover chỉ áp trên máy có chuột (điện thoại
          chạm xong không bị "dính" màu hover). */}
      <button
        onClick={() => setVoiceMuted(!muted)}
        aria-label={muted ? tc.unmuteVoice : tc.muteVoice}
        aria-pressed={muted}
        title={muted ? tc.unmuteVoice : tc.muteVoice}
        data-testid="voice-toggle"
        className={
          'relative w-10 h-10 rounded-full flex items-center justify-center border shadow-sm backdrop-blur ' +
          'transition-all active:scale-90 touch-manipulation select-none ' +
          'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen/50 ' +
          (muted
            ? 'bg-hong-sen/10 dark:bg-hong-sen/20 border-hong-sen/60 text-hong-sen dark:text-hong-phan'
            : 'bg-white/80 dark:bg-white/10 border-hong-phan/70 dark:border-white/15 text-muc dark:text-kem ' +
              'hover:text-hong-sen hover:border-hong-sen/60 dark:hover:text-hong-phan')
        }
      >
        {speaking && !muted && (
          <span aria-hidden="true" className="pointer-events-none absolute inset-0 rounded-full border-2 border-hong-sen/50 animate-ping motion-reduce:hidden" />
        )}
        {muted ? <VolumeX className="w-[18px] h-[18px]" /> : <Volume2 className="w-[18px] h-[18px]" />}
      </button>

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
    </div>
  );
}
