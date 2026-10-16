'use client';

import type { ReactNode } from 'react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { ArrowLeft } from 'lucide-react';
import { useLanguage } from '../../context/LanguageContext';
import { getTranslation } from '../../lib/i18n';
import { pathFor } from '../../lib/routes';
import { AppBackground } from '../AppBackground';
import { LanguageSwitch } from './LanguageSwitch';
import { SiteFooter } from './SiteFooter';

/** Nội dung 1 trang pháp lý cho 1 ngôn ngữ — không trộn EN/VI trên cùng màn hình. */
export interface LegalContent {
  title: string;
  intro?: ReactNode;
  /** `id` tuỳ chọn = neo `#id` tới mục (vd `/terms#premium`). */
  sections: { id?: string; heading: string; body: ReactNode }[];
}

const PAGES = [
  { href: '/privacy', key: 'privacy' },
  { href: '/terms', key: 'terms' },
  { href: '/data-deletion', key: 'dataDeletion' },
] as const;

/** Khung chung cho /privacy, /terms, /data-deletion: header gọn, thẻ nội dung, footer của site. */
export function LegalPage({ current, updated, en, vi }: {
  current: (typeof PAGES)[number]['href'];
  updated: string;
  en: LegalContent;
  vi: LegalContent;
}) {
  const { language, setLanguage } = useLanguage();
  const router = useRouter();
  const t = getTranslation(language);
  const c = language === 'vi' ? vi : en;
  const isVi = language === 'vi';

  return (
    <div className="relative min-h-screen bg-giay-do text-muc">
      <AppBackground />

      <header className="sticky top-0 z-30 border-b border-stone-200/70 bg-white/90 backdrop-blur">
        <div className="mx-auto flex h-16 max-w-[1200px] items-center justify-between px-5 lg:px-10">
          <Link href="/" className="font-heading text-xl font-semibold uppercase tracking-[0.3em] text-muc">{t.brandName}</Link>
          <LanguageSwitch language={language} onChange={setLanguage} groupLabel={t.site.language}
            labels={{ en: t.site.switchToEn, vi: t.site.switchToVi }} />
        </div>
      </header>

      <main className="relative z-10 mx-auto max-w-3xl px-4 py-10 md:py-14">
        <Link href="/" className="mb-6 inline-flex min-h-11 items-center gap-2 text-sm text-chu-phu hover:text-hong-sen">
          <ArrowLeft size={16} aria-hidden="true" /> {isVi ? 'Về trang chủ' : 'Back to home'}
        </Link>

        <nav aria-label={t.site.footer.legalLabel} className="mb-6 flex flex-wrap gap-2">
          {PAGES.map(p => (
            <Link key={p.href} href={p.href} aria-current={p.href === current ? 'page' : undefined}
              className={`rounded-full border px-4 py-2 text-sm transition-colors ${p.href === current
                ? 'border-hong-sen bg-hong-sen text-white'
                : 'border-hong-phan/60 bg-white/70 text-muc hover:border-hong-sen hover:text-hong-sen'}`}>
              {t.site.footer[p.key]}
            </Link>
          ))}
        </nav>

        <article className="rounded-2xl border border-white/70 bg-white/85 p-6 shadow-[0_20px_60px_-30px_rgba(184,58,114,0.35)] backdrop-blur md:p-10">
          <p className="m-0 text-xs font-extrabold uppercase tracking-[0.14em] text-hong-sen">{t.site.footer.legalLabel}</p>
          <h1 className="mt-2 mb-1 font-heading text-3xl font-bold leading-tight md:text-4xl">{c.title}</h1>
          <p className="m-0 text-sm text-chu-phu">{isVi ? 'Cập nhật lần cuối' : 'Last updated'}: {updated}</p>
          {c.intro && <div className="mt-6 text-[15px] leading-relaxed text-chu-phu">{c.intro}</div>}

          <ol className="m-0 mt-8 list-none space-y-7 p-0">
            {c.sections.map((s, i) => (
              <li key={s.heading} className="flex gap-4">
                <span aria-hidden="true" className="mt-0.5 flex h-7 w-7 shrink-0 items-center justify-center rounded-full bg-hong-nhat text-sm font-bold text-hong-sen">{i + 1}</span>
                <div className="min-w-0">
                  <h2 id={s.id} className="m-0 scroll-mt-24 font-heading text-lg font-bold leading-snug md:text-xl">{s.heading}</h2>
                  <div className="mt-2 space-y-2 text-[15px] leading-relaxed text-chu-phu [&_a]:font-semibold [&_a]:text-hong-sen [&_a]:underline-offset-2 hover:[&_a]:underline">{s.body}</div>
                </div>
              </li>
            ))}
          </ol>
        </article>
      </main>

      <div className="relative z-10">
        <SiteFooter t={t} onNavigate={screen => router.push(pathFor(language, screen))} />
      </div>
    </div>
  );
}

export default LegalPage;
