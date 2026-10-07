'use client';

import { useEffect } from 'react';
import { useRouter } from 'next/navigation';
import { legacyTarget, preferredLang } from '../../lib/routes';
import { SceneFallback } from './SceneFallback';

/**
 * V3-06 (E1): `/` ⇒ `/{lang}` (Trợ lý 3D). Link cũ `/?screen=xxx&…` ⇒ URL mới, giữ query khác.
 * Không redirect ở edge (`_redirects`) vì cần đọc `?screen=` + ngôn ngữ đã lưu ở trình duyệt.
 */
export function RootRedirect() {
  const router = useRouter();
  useEffect(() => {
    router.replace(legacyTarget(window.location.search, preferredLang()));
  }, [router]);
  return <SceneFallback />;
}

export default RootRedirect;
