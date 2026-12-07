'use client';
import { createContext, useContext, useState, useEffect, useCallback } from 'react';

type Theme = 'light' | 'dark';

interface ThemeContextValue {
  theme: Theme;
  toggleTheme: () => void;
  /** true sau khi người dùng bấm công tắc (khác với lúc đọc lựa chọn cũ khi mở trang). */
  toggledByUser: boolean;
}

const ThemeContext = createContext<ThemeContextValue>({
  theme: 'light',
  toggleTheme: () => {},
  toggledByUser: false,
});

/** Khoá này cũng được đọc bởi script <head> trong app/layout.tsx (gắn .dark trước khi vẽ). */
const STORAGE_KEY = 'vitale_theme';

export function ThemeProvider({ children }: { children: React.ReactNode }) {
  const [theme, setTheme] = useState<Theme>('light');
  const [toggledByUser, setToggledByUser] = useState(false);

  // Lớp .dark đã được script trong <head> gắn sẵn — chỉ đồng bộ state (đọc sau mount để khớp SSR).
  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- đọc lớp .dark do script <head> gắn; đưa vào render sẽ lệch hydration SSR
    if (document.documentElement.classList.contains('dark')) setTheme('dark');
  }, []);

  const toggleTheme = useCallback(() => {
    const next: Theme = document.documentElement.classList.contains('dark') ? 'light' : 'dark';
    document.documentElement.classList.toggle('dark', next === 'dark');
    try { localStorage.setItem(STORAGE_KEY, next); } catch { /* chế độ riêng tư */ }
    setTheme(next);
    setToggledByUser(true);
  }, []);

  return (
    <ThemeContext.Provider value={{ theme, toggleTheme, toggledByUser }}>
      {children}
    </ThemeContext.Provider>
  );
}

export const useTheme = () => useContext(ThemeContext);
