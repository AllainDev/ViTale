/**
 * Máy chủ ảnh mà next/image được phép tối ưu. Dùng chung cho next.config.ts
 * (images.remotePatterns) và canOptimizeImage() — một nguồn sự thật.
 */
export interface RemoteImageHost {
  protocol: 'http' | 'https';
  hostname: string;
}

export const REMOTE_IMAGE_HOSTS: RemoteImageHost[] = [
  { protocol: 'http', hostname: 'localhost' },
  { protocol: 'http', hostname: '192.168.1.3' },
  { protocol: 'https', hostname: '*.r2.cloudflarestorage.com' },
  { protocol: 'https', hostname: '*.vitale.com.vn' },
  // Ảnh minh hoạ tạm (R00 mục 7) — thay bằng ảnh búp bê thật khi có
  { protocol: 'https', hostname: 'lh3.googleusercontent.com' },
  { protocol: 'https', hostname: 'images.unsplash.com' },
];

function hostMatches(pattern: string, host: string): boolean {
  if (pattern.startsWith('*.')) return host.endsWith(pattern.slice(1)) && host.length > pattern.length - 1;
  return host === pattern;
}

/**
 * true nếu src là ảnh nội bộ (/...) hoặc thuộc host đã khai báo.
 * Host lạ (vd ảnh admin tải lên từ nơi khác) ⇒ false ⇒ dùng `unoptimized`
 * để next/image không báo lỗi "hostname is not configured".
 */
export function canOptimizeImage(src: string): boolean {
  if (src.startsWith('/')) return true;
  try {
    const url = new URL(src);
    const protocol = url.protocol.replace(':', '');
    return REMOTE_IMAGE_HOSTS.some((h) => h.protocol === protocol && hostMatches(h.hostname, url.hostname));
  } catch {
    return false;
  }
}
