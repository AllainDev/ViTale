'use client';

import { useEffect, useState } from 'react';
import { ArrowUp } from 'lucide-react';
import { useLanguage } from '../../context/LanguageContext';
import { tr } from '../../lib/i18n';

/** Nút tròn góc dưới bên phải: hiện khi đã cuộn quá ~1 màn hình, bấm để lên đầu trang. */
export function BackToTop() {
  const { language } = useLanguage();
  const label = tr(language).common.backToTop;
  const [show, setShow] = useState(false);

  useEffect(() => {
    let raf = 0;
    const check = () => {
      raf = 0;
      setShow(window.scrollY > window.innerHeight * 0.8);
    };
    const onScroll = () => {
      if (!raf) raf = requestAnimationFrame(check);
    };
    check();
    window.addEventListener('scroll', onScroll, { passive: true });
    window.addEventListener('resize', onScroll);
    return () => {
      if (raf) cancelAnimationFrame(raf);
      window.removeEventListener('scroll', onScroll);
      window.removeEventListener('resize', onScroll);
    };
  }, []);

  const toTop = () => {
    const reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    window.scrollTo({ top: 0, behavior: reduce ? 'auto' : 'smooth' });
  };

  return (
    <button
      type="button"
      onClick={toTop}
      aria-label={label}
      title={label}
      tabIndex={show ? 0 : -1}
      aria-hidden={!show}
      className={`fixed bottom-5 right-5 z-40 grid h-12 w-12 place-items-center rounded-full bg-hong-sen text-white shadow-[0_8px_24px_-8px_rgba(184,58,114,0.55)] ring-1 ring-white/40 transition-all duration-500 ease-[cubic-bezier(.2,.7,.2,1)] hover:-translate-y-0.5 hover:bg-[color-mix(in_srgb,var(--color-hong-sen),black_10%)] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-hong-sen md:bottom-8 md:right-8 ${
        show ? 'pointer-events-auto translate-y-0 opacity-100' : 'pointer-events-none translate-y-4 opacity-0'
      }`}
    >
      <ArrowUp size={20} strokeWidth={2} aria-hidden="true" />
    </button>
  );
}

export default BackToTop;
