'use client';

import Image from 'next/image';
import { useLanguage } from '../../context/LanguageContext';
import { tr } from '../../lib/i18n';

/**
 * Màn chờ thương hiệu ViTale — dùng chung cho app/loading.tsx và Suspense fallback
 * của trang chủ, để hai lần chờ nối tiếp nhau trông như MỘT màn (không nhảy giao diện).
 * Logo cô gái đội nón lá + lời cảm ơn thay cho câu "đang tải…".
 */
export function BrandLoader() {
  const { language } = useLanguage();
  const t = tr(language).pageMeta;
  return (
    <div role="status" aria-live="polite" aria-label={t.loadingLabel} className="vt-loader">
      <div className="vt-loader-bg" aria-hidden="true" />

      <div className="vt-loader-logo">
        <Image src="/brand/vitale-logo.png" alt="ViTale" width={632} height={624} priority className="vt-loader-img" />
      </div>

      <p className="vt-loader-title">{t.loadingTitle}</p>
      <p className="vt-loader-tagline">{t.loadingTagline}</p>

      <div className="vt-loader-bar" aria-hidden="true">
        <div className="vt-loader-shimmer" />
      </div>

      <style>{`
        .vt-loader {
          position: fixed; inset: 0; z-index: 9999;
          display: flex; flex-direction: column; align-items: center; justify-content: center;
          padding: 24px; text-align: center; background: #FBF8F3;
        }
        .vt-loader-bg { position: absolute; inset: 0; }
        .vt-loader-bg::before {
          content: ''; position: absolute; inset: 0;
          background: radial-gradient(ellipse 70% 55% at 50% 42%, rgba(201,167,109,0.16) 0%, transparent 65%),
                      linear-gradient(160deg, #FBF8F3 0%, #F6EFE2 55%, #F1EADC 100%);
        }
        .vt-loader-bg::after {
          content: ''; position: absolute; inset: 0;
          background: url(/images/new-bg-texture.svg) center / cover;
          opacity: 0.16; mix-blend-mode: multiply;
        }
        .vt-loader > :not(.vt-loader-bg) { position: relative; z-index: 1; }

        .vt-loader-logo {
          width: clamp(128px, 22vw, 176px);
          opacity: 0;
          animation: vt-rise 0.9s cubic-bezier(.2,.7,.2,1) 0.05s forwards, vt-breathe 3.6s ease-in-out 1s infinite;
        }
        .vt-loader-img { width: 100%; height: auto; display: block; }

        .vt-loader-title {
          margin: 28px 0 0;
          font-family: var(--font-display), serif; font-weight: 400; font-style: italic;
          font-size: clamp(20px, 1.2rem + 0.6vw, 26px);
          color: #0f3a2c; letter-spacing: 0.01em;
          opacity: 0; animation: vt-rise 0.7s ease-out 0.45s forwards;
        }
        .vt-loader-tagline {
          margin: 8px 0 0; max-width: 34ch;
          font-family: var(--font-body), sans-serif; font-size: 14px; line-height: 1.5;
          color: #715B42;
          opacity: 0; animation: vt-rise 0.7s ease-out 0.65s forwards;
        }
        .vt-loader-bar {
          margin-top: 22px; width: 120px; height: 2px; border-radius: 999px;
          background: rgba(201,167,109,0.25); overflow: hidden;
          opacity: 0; animation: vt-rise 0.5s ease-out 0.85s forwards;
        }
        .vt-loader-shimmer {
          position: absolute; inset: 0;
          background: linear-gradient(90deg, transparent 0%, #B83A72 50%, transparent 100%);
          animation: vt-shimmer 1.8s ease-in-out infinite;
        }
        @keyframes vt-rise { from { opacity: 0; transform: translateY(10px); } to { opacity: 1; transform: none; } }
        @keyframes vt-breathe { 0%, 100% { transform: translateY(0); } 50% { transform: translateY(-5px); } }
        @keyframes vt-shimmer { from { transform: translateX(-100%); } to { transform: translateX(200%); } }

        @media (prefers-reduced-motion: reduce) {
          .vt-loader-logo, .vt-loader-title, .vt-loader-tagline, .vt-loader-bar { animation: none; opacity: 1; }
          .vt-loader-shimmer { animation: none; }
        }
      `}</style>
    </div>
  );
}

export default BrandLoader;
