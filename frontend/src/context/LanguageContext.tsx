'use client';

import React, { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { DEFAULT_LANGUAGE, type Language } from '../lib/i18n';

interface LanguageContextType {
  language: Language;
  setLanguage: (lang: Language) => void;
  isLoaded: boolean; // To prevent hydration mismatch when reading from localStorage
}

const STORAGE_KEY = 'vitale_language';

const LanguageContext = createContext<LanguageContextType>({
  language: DEFAULT_LANGUAGE,
  setLanguage: () => {},
  isLoaded: false,
});

/**
 * Ngôn ngữ của toàn site (và khung chat). Khách mới: tiếng Anh (DEFAULT_LANGUAGE).
 * Lựa chọn EN/VI được nhớ trong localStorage; <html lang> đổi theo.
 */
export function LanguageProvider({ children }: { children: React.ReactNode }) {
  const [language, setLanguageState] = useState<Language>(DEFAULT_LANGUAGE);
  const [isLoaded, setIsLoaded] = useState(false);

  useEffect(() => {
    let saved: string | null = null;
    try { saved = localStorage.getItem(STORAGE_KEY); } catch { /* private mode */ }
    if (saved === 'vi' || saved === 'en') {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- đọc ngôn ngữ từ localStorage — đọc dữ liệu chỉ có ở trình duyệt sau khi mount; đưa vào render sẽ lệch hydration SSR
      setLanguageState(saved);
    }
    setIsLoaded(true);
  }, []);

  useEffect(() => {
    document.documentElement.lang = language;
  }, [language]);

  const setLanguage = useCallback((lang: Language) => {
    setLanguageState(lang);
    try { localStorage.setItem(STORAGE_KEY, lang); } catch { /* private mode */ }
  }, []);

  return (
    <LanguageContext.Provider value={{ language, setLanguage, isLoaded }}>
      {children}
    </LanguageContext.Provider>
  );
}

export function useLanguage() {
  return useContext(LanguageContext);
}
