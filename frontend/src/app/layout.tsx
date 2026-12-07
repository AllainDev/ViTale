import type { Metadata, Viewport } from 'next';
import { Fraunces, Nunito, Dancing_Script } from 'next/font/google';
import './globals.css';
import { AuthProvider } from '../context/AuthContext';
import { LanguageProvider } from '../context/LanguageContext';
import { ChatProvider } from '../context/ChatContext';
import { ThemeProvider } from '../context/ThemeContext';
import ClientErrorReporter from '../components/site/ClientErrorReporter';
import PageViewTracker from '../components/site/PageViewTracker';
import PendingClaimRunner from '../components/dolls/PendingClaimRunner';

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
  // V3-17: URL tuyệt đối cho canonical / OG.
  metadataBase: new URL('https://vitale.com.vn'),
  title: { default: 'ViTale — Handmade dolls of Vietnam’s peoples', template: '%s | ViTale' },
  description: 'Wool dolls in traditional dress, handmade in Hanoi. Scan the tag to hear her story.',
  keywords: ['ViTale', 'Vietnamese dolls', 'handmade gifts Hanoi', 'ethnic costume dolls', 'búp bê dân tộc', 'quà lưu niệm Hà Nội'],
  manifest: '/manifest.json',
  appleWebApp: {
    capable: true,
    statusBarStyle: 'black-translucent',
    title: 'ViTale',
  },
  openGraph: {
    title: 'ViTale — Handmade dolls of Vietnam’s peoples',
    description: 'Wool dolls in traditional dress, handmade in Hanoi. Scan the tag to hear her story.',
    type: 'website',
    locale: 'en_US',
    alternateLocale: ['vi_VN'],
  },
};

export const viewport: Viewport = {
  themeColor: '#B83A72',
  width: 'device-width',
  initialScale: 1,
  // iPhone tai thỏ / thanh home: nội dung tràn mép, header + ô chat tự chừa env(safe-area-inset-*).
  viewportFit: 'cover',
  // V3-23: không chặn phóng to (WCAG 1.4.4, Lighthouse meta-viewport).
};

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="en" suppressHydrationWarning className={`${fraunces.variable} ${nunito.variable} ${dancingScript.variable}`}>
      <head>
        {/* TASK-07: dọn JWT cũ từng lưu ở localStorage (có thể xoá sau 1–2 tháng). V3-17: trang /vi/* ⇒ <html lang="vi"> trước khi vẽ (root layout tĩnh chỉ ghi được "en"). Chế độ tối (ThemeContext) gắn .dark trước khi vẽ ⇒ không nháy nền sáng. */}
        <script
          dangerouslySetInnerHTML={{
            __html: `try{localStorage.removeItem('vitale_jwt')}catch(e){}var p=location.pathname;if(p==='/vi'||p.indexOf('/vi/')===0)document.documentElement.lang='vi';try{if(localStorage.getItem('vitale_theme')==='dark')document.documentElement.classList.add('dark')}catch(e){}`,
          }}
        />
        {/* Favicon/icon: Next tự sinh thẻ từ src/app/favicon.ico, icon.png, apple-icon.png (logo ViTale) */}
      </head>
      {/* Style của body nằm ở globals.css (ngoài @layer): style inline bị trình duyệt chuẩn hoá lại ("margin: 0px") trước khi hydrate ⇒ React báo lệch. */}
      <body>
        <ClientErrorReporter />
        <PageViewTracker />
        <LanguageProvider>
          <AuthProvider>
            <PendingClaimRunner />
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
