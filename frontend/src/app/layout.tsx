import type { Metadata, Viewport } from 'next';
import { Fraunces, Nunito, Dancing_Script } from 'next/font/google';
import './globals.css';
import { AuthProvider } from '../context/AuthContext';
import { LanguageProvider } from '../context/LanguageContext';
import { ChatProvider } from '../context/ChatContext';
import { ThemeProvider } from '../context/ThemeContext';

// Redesign R01 — font theo docs/redesign/DESIGN-BRIEF.md mục 4.
// Tiêu đề: Fraunces (variable, trục SOFT + opsz; WONK không tải ⇒ cố định = 0).
const fraunces = Fraunces({
  variable: '--font-display',
  subsets: ['latin', 'vietnamese'],
  axes: ['SOFT', 'opsz'],
  display: 'swap',
});

// Nội dung, nút, form: Nunito (variable — dùng 400/600/700).
const nunito = Nunito({
  variable: '--font-body',
  subsets: ['latin', 'vietnamese'],
  display: 'swap',
});

// Dòng tiếng Việt viết tay dưới tiêu đề section (chỉ dùng 600).
const dancingScript = Dancing_Script({
  variable: '--font-script',
  subsets: ['latin', 'vietnamese'],
  weight: '600',
  display: 'swap',
});

export const metadata: Metadata = {
  title: { default: 'ViTale — Hành trình Văn hoá Việt', template: '%s | ViTale' },
  description: 'Khám phá văn hoá Hà Nội qua bộ sưu tập búp bê dân tộc và nhân vật 3D AI. Check-in tại các điểm lịch sử, nhận tem hộ chiếu và ưu đãi độc quyền.',
  keywords: ['vitale', 'văn hoá việt nam', 'búp bê dân tộc', 'du lịch hà nội', 'AI', '3D'],
  manifest: '/manifest.json',
  appleWebApp: {
    capable: true,
    statusBarStyle: 'black-translucent',
    title: 'ViTale',
  },
  openGraph: {
    title: 'ViTale — Hành trình Văn hoá Việt',
    description: 'Khám phá văn hoá Hà Nội qua bộ sưu tập búp bê dân tộc và nhân vật 3D AI.',
    type: 'website',
    locale: 'vi_VN',
  },
};

export const viewport: Viewport = {
  themeColor: '#1F3552',
  width: 'device-width',
  initialScale: 1,
  maximumScale: 1,
};

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="vi" className={`${fraunces.variable} ${nunito.variable} ${dancingScript.variable}`}>
      <head>
        {/* TASK-07: dọn JWT cũ từng lưu ở localStorage (có thể xoá sau 1–2 tháng) */}
        <script
          dangerouslySetInnerHTML={{
            __html: `try{localStorage.removeItem('vitale_jwt')}catch(e){}`,
          }}
        />
        <link rel="icon" href="/favicon.ico" />
        <link rel="apple-touch-icon" href="/icons/apple-touch-icon.png" />
      </head>
      <body style={{ margin: 0, padding: 0, background: 'transparent', color: 'var(--color-muc)' }}>
        <LanguageProvider>
          <AuthProvider>
            <ThemeProvider>
              <ChatProvider>
                {children}
              </ChatProvider>
            </ThemeProvider>
          </AuthProvider>
        </LanguageProvider>
      </body>
    </html>
  );
}
