'use client';

import { useLanguage } from '../../context/LanguageContext';
import { tr } from '../../lib/i18n';

/** Hiện trong lúc tải khung 3D / trang chủ (Suspense fallback của app/page.tsx). */
export function SceneFallback() {
  const { language } = useLanguage();
  return (
    <div
      role="status"
      aria-live="polite"
      className="flex min-h-screen w-full flex-col items-center justify-center gap-4 bg-[#f5f3ef]"
    >
      <div
        className="h-10 w-10 animate-spin rounded-full border-2 border-vang-dat border-t-transparent"
        aria-hidden="true"
      />
      <p className="text-sm text-vang-dat-dam">{tr(language).pageMeta.scene3dLoading}</p>
    </div>
  );
}

export default SceneFallback;
