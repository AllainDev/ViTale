'use client';

import { BrandLoader } from './BrandLoader';

/**
 * Suspense fallback của app/page.tsx (trong lúc tải trang chủ / khung 3D).
 * Dùng chung màn chờ với app/loading.tsx để hai lần chờ trông như một.
 */
export function SceneFallback() {
  return <BrandLoader />;
}

export default SceneFallback;
