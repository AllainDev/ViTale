'use client';

import { useEffect } from 'react';
import { usePathname } from 'next/navigation';
import { trackPageView } from '../../lib/analytics';

/** Gửi page_view mỗi khi đổi route. Render `null`. */
export default function PageViewTracker(): null {
  const pathname = usePathname();
  // '/' chỉ là điểm vào: trang chuyển hướng sang /vi|/en rồi mới đếm 1 lần.
  useEffect(() => { if (pathname && pathname !== '/') trackPageView(pathname); }, [pathname]);
  return null;
}
