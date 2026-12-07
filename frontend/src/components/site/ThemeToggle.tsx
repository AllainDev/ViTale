'use client';
import { Moon, Sun } from 'lucide-react';
import { useTheme } from '../../context/ThemeContext';

/** Công tắc sáng/tối dạng viên thuốc (mẫu từ trang Nàng Tấm) — đổi lớp .dark trên <html> ⇒ áp cho cả site. */
export function ThemeToggle({ lightLabel, darkLabel }: { lightLabel: string; darkLabel: string }) {
  const { theme, toggleTheme } = useTheme();
  const isDark = theme === 'dark';
  return (
    <button
      type="button"
      onClick={toggleTheme}
      aria-label={isDark ? lightLabel : darkLabel}
      aria-pressed={isDark}
      title={isDark ? lightLabel : darkLabel}
      data-testid="theme-toggle"
      className="relative h-8 w-14 shrink-0 touch-manipulation rounded-full border border-vang-non/60 bg-vang-nhat shadow-sm transition-colors duration-300 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-hong-sen/50"
    >
      <span
        className="absolute left-[3px] top-[3px] flex h-6 w-6 items-center justify-center rounded-full bg-white text-hong-sen shadow dark:bg-[#FFF7E3] dark:text-[#B83A72] transition-transform duration-300 ease-out"
        style={{ transform: isDark ? 'translateX(24px)' : 'translateX(0)' }}
      >
        {isDark ? <Moon className="h-3.5 w-3.5" /> : <Sun className="h-3.5 w-3.5" />}
      </span>
    </button>
  );
}
