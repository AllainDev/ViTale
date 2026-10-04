'use client';

import { useEffect } from 'react';
import Link from 'next/link';
import { useLanguage } from '../context/LanguageContext';
import { getTranslation, format } from '../lib/i18n';
import { reportClientError } from '../lib/clientLog';

interface Props {
  error: Error & { digest?: string };
  reset: () => void;
}

export default function ErrorPage({ error, reset }: Props) {
  const { language } = useLanguage();
  const t = getTranslation(language);
  const code = error.digest ? error.digest.slice(0, 8).toUpperCase() : undefined;

  useEffect(() => {
    reportClientError({
      message: error.message,
      stack: error.stack,
      traceId: error.digest,
      level: 'error',
    });
  }, [error]);

  return (
    <main className="page-wrapper" style={{ paddingTop: '8rem', textAlign: 'center' }}>
      <div className="container" style={{ maxWidth: 480 }}>
        <div style={{ fontSize: '3rem', marginBottom: '1rem' }}>⚠️</div>
        <h1 className="font-heading">{t.errors.crashTitle}</h1>
        <p style={{ color: 'var(--text-secondary)', margin: '0.75rem 0 1rem' }}>
          {t.errors.generic}
        </p>
        {code && (
          <p style={{ color: 'var(--text-secondary)', fontSize: '0.875rem', marginBottom: '1.5rem' }}>
            {format(t.errors.withTrace, { code })}
          </p>
        )}
        <div style={{ display: 'flex', gap: '0.75rem', justifyContent: 'center', flexWrap: 'wrap' }}>
          <button className="btn btn-primary" onClick={() => reset()}>
            {t.errors.tryAgain}
          </button>
          <Link className="btn btn-outline" href="/">
            {t.errors.backHome}
          </Link>
        </div>
      </div>
    </main>
  );
}