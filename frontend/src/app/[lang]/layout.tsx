import { Suspense } from 'react';
import CanvasWrapper from '../../components/CanvasWrapper';
import { SceneFallback } from '../../components/site/SceneFallback';
import { LANGS } from '../../lib/routes';
import { JsonLd } from '../../components/seo/JsonLd';
import { absUrl } from '../../lib/seo';
import { CONTACT_EMAIL, CONTACT_PHONE_TEL, SOCIAL_LINKS } from '../../lib/contactInfo';

// V3-06 (E1): chỉ sinh /en và /vi; ngôn ngữ khác ⇒ 404.
export const dynamicParams = false;

export function generateStaticParams() {
  return LANGS.map((lang) => ({ lang }));
}

/**
 * Site khách dưới `/{lang}/…`. CanvasWrapper render MỘT lần ở layout — đổi trang con (page.tsx trả null)
 * không unmount layout ⇒ khung 3D + model giữ nguyên.
 */
export default async function LangLayout({ children, params }: { children: React.ReactNode; params: Promise<{ lang: string }> }) {
  const { lang } = await params;
  // V3-17: Organization + WebSite cho mọi trang khách.
  const org = {
    '@context': 'https://schema.org',
    '@type': 'Organization',
    name: 'ViTale',
    url: absUrl('/'),
    logo: absUrl('/brand/vitale-logo.png'),
    email: CONTACT_EMAIL,
    telephone: CONTACT_PHONE_TEL.replace('tel:', ''),
    sameAs: SOCIAL_LINKS.map((l) => l.href),
  };
  const site = { '@context': 'https://schema.org', '@type': 'WebSite', name: 'ViTale', url: absUrl(`/${lang}`), inLanguage: lang === 'vi' ? 'vi-VN' : 'en' };
  return (
    <main>
      <JsonLd data={[org, site]} />
      <Suspense fallback={<SceneFallback />}>
        <CanvasWrapper />
      </Suspense>
      {children}
    </main>
  );
}
