import type { NextConfig } from 'next';
import { REMOTE_IMAGE_HOSTS } from './src/lib/imageHosts';

const nextConfig: NextConfig = {
  // Allow LAN/WiFi devices to access dev server (phone, other machines)
  allowedDevOrigins: ['192.168.1.3', '10.33.60.31', 'localhost'],
  // Proxy /api/v1/* sang backend container. Khi Next.js dev chạy NGOÀI Docker
  // (npm run dev trên host), dùng localhost:5000 — api container đã expose port
  // 5000 ra host (xem docker-compose.yml). Khi chạy TRONG Docker thì dùng
  // http://api:5000 qua vitale_net, nhưng đó là case khác.
  async rewrites() {
    return [
      {
        source: '/api/v1/:path*',
        destination: 'http://localhost:5000/api/v1/:path*',
      },
    ];
  },
  // Allow images from API server
  images: {
    remotePatterns: REMOTE_IMAGE_HOSTS.map(({ protocol, hostname }) => ({ protocol, hostname })),
  },
  // Enable gzip compression
  compress: true,
  // PWA headers
  async headers() {
    return [
      {
        source: '/manifest.json',
        headers: [{ key: 'Cache-Control', value: 'public, max-age=86400' }],
      },
      {
        source: '/(.*)',
        headers: [
          { key: 'X-Content-Type-Options', value: 'nosniff' },
          { key: 'X-Frame-Options', value: 'DENY' },
          { key: 'X-XSS-Protection', value: '1; mode=block' },
          { key: 'Referrer-Policy', value: 'strict-origin-when-cross-origin' },
        ],
      },
    ];
  },
};

export default nextConfig;
