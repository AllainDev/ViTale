'use client';

import { useEffect, useState } from 'react';
import { useLanguage } from '../../context/LanguageContext';
import { tr, format } from '../../lib/i18n';
import { HatMark } from './HatMark';

/** Sau bao lâu thì coi là "tải lâu" và mời thử lại. */
export const SLOW_AFTER_MS = 20_000;
const FACT_EVERY_MS = 4_000;

/** Đổi câu văn hoá mỗi 4 s và bật cờ "chậm" sau 20 s — dùng chung cho màn chờ trang và màn chờ model 3D. */
export function useLoaderTicker(count: number, resetKey: unknown = 0) {
  const [tick, setTick] = useState({ i: 0, slow: false, key: resetKey });
  if (tick.key !== resetKey) setTick({ i: 0, slow: false, key: resetKey });
  useEffect(() => {
    const facts = setInterval(() => setTick((s) => ({ ...s, i: (s.i + 1) % Math.max(count, 1) })), FACT_EVERY_MS);
    const slow = setTimeout(() => setTick((s) => ({ ...s, slow: true })), SLOW_AFTER_MS);
    return () => { clearInterval(facts); clearTimeout(slow); };
  }, [count, resetKey]);
  return tick;
}

/**
 * Màn chờ thương hiệu ViTale — dùng chung cho app/loading.tsx, Suspense fallback và /scan,
 * để các lần chờ nối tiếp nhau trông như MỘT màn. V3-15: nét vẽ nón quai thao + bóng Nàng Tấm,
 * câu văn hoá đổi mỗi 4 s, có `progress` thì hiện % thật; quá 20 s ⇒ thông báo + nút thử lại.
 */
export function BrandLoader({ progress, onRetry }: { progress?: number; onRetry?: () => void }) {
  const { language } = useLanguage();
  const t = tr(language).pageMeta;
  const { i, slow } = useLoaderTicker(t.loadingFacts.length);
  const pct = progress === undefined ? undefined : Math.round(Math.min(100, Math.max(0, progress)));

  return (
    <div role="status" aria-live="polite" aria-label={t.loadingLabel} className="vt-loader">
      <div className="vt-loader-bg" aria-hidden="true" />

      <HatMark size={132} />

      <p className="vt-loader-title">{t.loadingTitle}</p>
      <p key={i} className="vt-loader-fact">{t.loadingFacts[i]}</p>

      <div className="vt-loader-bar" aria-hidden="true">
        {pct === undefined ? <div className="vt-loader-shimmer" /> : <div className="vt-loader-fill" style={{ width: `${pct}%` }} />}
      </div>
      {pct !== undefined && <p className="vt-loader-pct">{format(t.progress, { p: pct })}</p>}

      {slow && (
        <div className="vt-loader-slow">
          <p>{t.slow}</p>
          <button type="button" onClick={onRetry ?? (() => window.location.reload())}>{t.retry}</button>
        </div>
      )}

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

        .vt-loader-title {
          margin: 20px 0 0;
          font-family: var(--font-display), serif; font-weight: 400; font-style: italic;
          font-size: clamp(20px, 1.2rem + 0.6vw, 26px);
          color: #0f3a2c; letter-spacing: 0.01em;
        }
        .vt-loader-fact {
          margin: 8px 0 0; max-width: 36ch; min-height: 3em;
          font-family: var(--font-body), sans-serif; font-size: 14px; line-height: 1.5;
          color: #715B42; animation: vt-fade 0.6s ease-out both;
        }
        .vt-loader-bar {
          margin-top: 18px; width: 160px; height: 2px; border-radius: 999px;
          background: rgba(201,167,109,0.25); overflow: hidden;
        }
        .vt-loader-fill { position: absolute; inset: 0 auto 0 0; background: #B83A72; transition: width .3s ease-out; }
        .vt-loader-shimmer {
          position: absolute; inset: 0;
          background: linear-gradient(90deg, transparent 0%, #B83A72 50%, transparent 100%);
          animation: vt-shimmer 1.8s ease-in-out infinite;
        }
        .vt-loader-pct { margin: 6px 0 0; font-size: 12px; color: #715B42; font-variant-numeric: tabular-nums; }
        .vt-loader-slow { margin-top: 18px; font-size: 14px; color: #2B2723; }
        .vt-loader-slow button {
          margin-top: 10px; min-height: 44px; padding: 0 20px; border-radius: 999px;
          border: 1px solid rgba(43,39,35,0.2); background: #fff; color: #2B2723; font-weight: 600;
        }
        .vt-loader-slow button:focus-visible { outline: 2px solid #B83A72; outline-offset: 2px; }
        @keyframes vt-fade { from { opacity: 0; transform: translateY(4px); } to { opacity: 1; transform: none; } }
        @keyframes vt-shimmer { from { transform: translateX(-100%); } to { transform: translateX(200%); } }

        @media (prefers-reduced-motion: reduce) {
          .vt-loader-fact, .vt-loader-shimmer { animation: none; }
        }
      `}</style>
    </div>
  );
}

export default BrandLoader;
