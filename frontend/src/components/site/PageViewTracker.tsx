'use client';

import { useEffect } from 'react';
import { usePathname } from 'next/navigation';
import { trackPageView } from '../../lib/analytics';

/** Gửi page_view mỗi khi đổi route. Render `null`. */
export default function PageViewTracker(): null {
  const pathname = usePathname();
  useEffect(() => { if (pathname) trackPageView(pathname); }, [pathname]);
  return null;
}
