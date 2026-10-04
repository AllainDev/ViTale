'use client';

import Link from 'next/link';
import { useLanguage } from '../context/LanguageContext';
import { getTranslation } from '../lib/i18n';

export default function NotFound() {
  const { language } = useLanguage();
  const t = getTranslation(language);

  return (
    <main className="page-wrapper" style={{ paddingTop: '8rem', textAlign: 'center' }}>
      <div className="container" style={{ maxWidth: 480 }}>
        <div style={{ fontSize: '3rem', marginBottom: '1rem' }}>404</div>
        <h1 className="font-heading">{t.errors.notFoundTitle}</h1>
        <p style={{ color: 'var(--text-secondary)', margin: '0.75rem 0 1.5rem' }}>
          {t.errors.notFoundBody}
        </p>
        <Link className="btn btn-primary" href="/">
          {t.errors.backHome}
        </Link>
      </div>
    </main>
  );
}