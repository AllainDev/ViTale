import type { NextConfig } from 'next';
import { REMOTE_IMAGE_HOSTS } from './src/lib/imageHosts';

const nextConfig: NextConfig = {
  // V31: static export cho Cloudflare Pages (không có server Node). Header bảo mật
  // + cache manifest đặt ở public/_headers (Pages đọc file này), không dùng headers().
  output: 'export',
  // Allow phone to access dev server
  allowedDevOrigins: ['192.168.1.3'],
  images: {
    // Static export không có máy chủ tối ưu ảnh.
    unoptimized: true,
    remotePatterns: REMOTE_IMAGE_HOSTS.map(({ protocol, hostname }) => ({ protocol, hostname })),
  },
};

export default nextConfig;
