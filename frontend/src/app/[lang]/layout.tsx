import { Suspense } from 'react';
import CanvasWrapper from '../../components/CanvasWrapper';
import { SceneFallback } from '../../components/site/SceneFallback';
import { LANGS } from '../../lib/routes';

// V3-06 (E1): chỉ sinh /en và /vi; ngôn ngữ khác ⇒ 404.
export const dynamicParams = false;

export function generateStaticParams() {
  return LANGS.map((lang) => ({ lang }));
}

/**
 * Site khách dưới `/{lang}/…`. CanvasWrapper render MỘT lần ở layout — đổi trang con (page.tsx trả null)
 * không unmount layout ⇒ khung 3D + model giữ nguyên.
 */
export default function LangLayout({ children }: { children: React.ReactNode }) {
  return (
    <main>
      <Suspense fallback={<SceneFallback />}>
        <CanvasWrapper />
      </Suspense>
      {children}
    </main>
  );
}
