'use client';

import React, { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { usePathname, useRouter } from 'next/navigation';
import { DEFAULT_LANGUAGE, type Language } from '../lib/i18n';
import { LANG_SCROLL_KEY, LANG_STORAGE_KEY, langFromPath, swapLang } from '../lib/routes';

interface LanguageContextType {
  language: Language;
  setLanguage: (lang: Language) => void;
  isLoaded: boolean; // To prevent hydration mismatch when reading from localStorage
}

const LanguageContext = createContext<LanguageContextType>({
  language: DEFAULT_LANGUAGE,
  setLanguage: () => {},
  isLoaded: false,
});

function save(lang: Language) {
  try { localStorage.setItem(LANG_STORAGE_KEY, lang); } catch { /* private mode */ }
}

/**
 * Ngôn ngữ của toàn site (và khung chat). Khách mới: tiếng Anh (DEFAULT_LANGUAGE).
 * V3-06: trong `/{lang}/…` ngôn ngữ = tiền tố URL (HTML tĩnh đúng ngôn ngữ ngay khi tải); đổi ngôn ngữ
 * = chuyển sang cùng màn ở ngôn ngữ kia. Trang ngoài `[lang]` (/scan, /privacy…) dùng lựa chọn đã lưu.
 */
export function LanguageProvider({ children }: { children: React.ReactNode }) {
  const pathname = usePathname();
  const router = useRouter();
  const pathLang = langFromPath(pathname);
  const [stored, setStored] = useState<Language>(DEFAULT_LANGUAGE);
  const [isLoaded, setIsLoaded] = useState(false);
  const language = pathLang ?? stored;

  useEffect(() => {
    let saved: string | null = null;
    try { saved = localStorage.getItem(LANG_STORAGE_KEY); } catch { /* private mode */ }
    if (saved === 'vi' || saved === 'en') {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- đọc ngôn ngữ từ localStorage — đọc dữ liệu chỉ có ở trình duyệt sau khi mount; đưa vào render sẽ lệch hydration SSR
      setStored(saved);
    }
    setIsLoaded(true);
  }, []);

  // Vào thẳng /vi/... ⇒ nhớ lựa chọn VI (lần sau vào "/" sẽ tới /vi).
  useEffect(() => {
    if (pathLang) save(pathLang);
  }, [pathLang]);

  useEffect(() => {
    document.documentElement.lang = language;
  }, [language]);

  const setLanguage = useCallback((lang: Language) => {
    setStored(lang);
    save(lang);
    if (pathLang && lang !== pathLang) {
      try { sessionStorage.setItem(LANG_SCROLL_KEY, JSON.stringify({ y: window.scrollY, t: Date.now() })); } catch { /* chế độ riêng tư */ }
      router.push(swapLang(window.location.pathname + window.location.search, lang), { scroll: false });
    }
  }, [pathLang, router]);

  return (
    <LanguageContext.Provider value={{ language, setLanguage, isLoaded }}>
      {children}
    </LanguageContext.Provider>
  );
}

export function useLanguage() {
  return useContext(LanguageContext);
}
