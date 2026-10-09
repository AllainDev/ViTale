import type { MetadataRoute } from 'next';
import { absUrl } from '../lib/seo';

export const dynamic = 'force-static';

/** V3-17: chặn admin, tài khoản, đăng nhập, trang quét mã (cá nhân / không có nội dung cho máy tìm kiếm). */
export default function robots(): MetadataRoute.Robots {
  return {
    rules: {
      userAgent: '*',
      allow: '/',
      disallow: ['/admin', '/en/account', '/vi/account', '/en/login', '/vi/login', '/scan', '/auth/'],
    },
    sitemap: absUrl('/sitemap.xml'),
  };
}
