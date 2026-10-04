'use client';

import { useCallback, useEffect, useState } from 'react';
import { useSearchParams, useRouter, usePathname } from 'next/navigation';

interface UseAdminPagingReturn {
  page: number;
  pageSize: number;
  setPage: (next: number, nextSize?: number) => void;
}

/** V29: đồng bộ page/pageSize với URL ?page=&pageSize=. Không đẩy history mỗi lần đổi. */
export function useAdminPaging(defaultPageSize: number = 20): UseAdminPagingReturn {
  const params = useSearchParams();
  const router = useRouter();
  const pathname = usePathname();

  const rawPage = Number(params.get('page') ?? '1');
  const rawSize = Number(params.get('pageSize') ?? String(defaultPageSize));
  const page = Number.isFinite(rawPage) && rawPage >= 1 ? Math.floor(rawPage) : 1;
  const pageSize = [10, 20, 50, 100].includes(rawSize) ? rawSize : defaultPageSize;

  // Đồng bộ khi URL đổi (back/forward).
  const [urlPage, setUrlPage] = useState(page);
  const [urlSize, setUrlSize] = useState(pageSize);
  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- đồng bộ khi URL đổi (back/forward)
    setUrlPage(page);
    setUrlSize(pageSize);
  }, [page, pageSize]);

  const setPage = useCallback((next: number, nextSize?: number) => {
    const qs = new URLSearchParams(Array.from(params.entries()));
    qs.set('page', String(next));
    if (nextSize !== undefined) qs.set('pageSize', String(nextSize));
    else if (urlSize !== defaultPageSize) qs.set('pageSize', String(urlSize));
    else qs.delete('pageSize');
    router.replace(qs.toString() ? `${pathname}?${qs.toString()}` : pathname, { scroll: false });
  }, [params, pathname, router, urlSize, defaultPageSize]);

  return { page: urlPage, pageSize: urlSize, setPage };
}