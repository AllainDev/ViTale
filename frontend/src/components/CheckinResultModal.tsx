'use client';
import { tr, format } from '../lib/i18n';
import { useEffect, useState } from 'react';
import { createPortal } from 'react-dom';
import { X, TriangleAlert, Gift, Share2 } from 'lucide-react';
import type { CheckinResult } from '../lib/api';
import { useLanguage } from '../context/LanguageContext';
import { HeritageStamp } from './ui/HeritageStamp';

interface Props {
  result: CheckinResult | null;
  onClose: () => void;
  onShareStory?: () => void;
}

/**
 * Kết quả check-in. Thành công ⇒ dấu son "rơi" xuống (V3-13: scale 1.6 → 1, 260 ms; giảm chuyển động ⇒ hiện ngay),
 * kèm XP / lên cấp / búp bê. Tự đóng sau 8 s khi thành công; Esc hoặc bấm nền để đóng.
 */
export default function CheckinResultModal({ result, onClose, onShareStory }: Props) {
  const { language } = useLanguage();
  const [mounted, setMounted] = useState(false);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- cờ mounted cho portal (document chỉ có sau khi mount)
    setMounted(true);
    if (!result) return;
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') onClose(); };
    window.addEventListener('keydown', onKey);
    const timer = result.success ? setTimeout(onClose, 8000) : null;
    return () => { window.removeEventListener('keydown', onKey); if (timer) clearTimeout(timer); };
  }, [result, onClose]);

  if (!result || !mounted) return null;
  const t = tr(language).checkin;
  const isError = !result.success;
  const title = isError ? t.failedTitle
    : result.leveledUp ? format(t.levelUp, { level: result.currentLevel })
      : !result.isNewStamp && result.hasDollBonus ? t.dollPointsTitle : t.successTitle;

  return createPortal(
    <div onClick={onClose} className="fixed inset-0 z-[9999] flex items-center justify-center bg-muc/70 p-6">
      <div
        role="dialog"
        aria-modal="true"
        aria-label={title}
        onClick={(e) => e.stopPropagation()}
        className="relative w-full max-w-sm rounded-2xl border border-nau-go/20 bg-giay-vang p-7 text-center text-muc shadow-[0_22px_40px_-24px_rgba(43,39,35,.6)]"
      >
        <button type="button" onClick={onClose} aria-label={t.close}
          className="absolute right-2 top-2 inline-flex h-11 w-11 items-center justify-center rounded-full text-nau-go hover:bg-kem focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
          <X className="h-5 w-5" strokeWidth={1.75} />
        </button>

        <div className="mb-4 flex justify-center">
          {isError
            ? <TriangleAlert className="h-12 w-12 text-do-son" strokeWidth={1.5} aria-hidden />
            : <span className="stamp-drop"><HeritageStamp label={result.checkpointName || 'ViTale'} size={120} /></span>}
        </div>

        <h2 className="font-serif text-xl">{title}</h2>
        <p className="mt-1 text-sm text-nau-go">
          {isError ? (result.errorMessage || t.moveCloser) : [result.checkpointName, result.checkpointRegion].filter(Boolean).join(' · ')}
        </p>

        {!isError && (
          <p className="mt-4 inline-flex items-baseline gap-2 rounded-full border border-vang-non/60 bg-kem px-4 py-2">
            <span className="text-lg font-semibold text-do-son">+{result.xpAwarded} XP</span>
            <span className="text-xs text-nau-go">{t.total}: {(result.totalXp || 0).toLocaleString()}</span>
          </p>
        )}

        {!isError && result.dollName && (
          <p className="mt-3 flex items-center justify-center gap-2 text-sm">
            <Gift className="h-4 w-4 text-hong-sen" strokeWidth={1.75} aria-hidden />
            <strong className="font-medium">{result.dollName}</strong>
            {result.dollRegion && <span className="text-nau-go">· {result.dollRegion}</span>}
          </p>
        )}

        {!isError && result.leveledUp && (
          <p className="mt-3 text-sm font-medium text-hong-sen">{t.welcomeToLevel} {result.currentLevel}</p>
        )}

        <div className="mt-6 flex flex-wrap justify-center gap-3">
          {!isError && result.storyAssetUrl && onShareStory && (
            <button type="button" onClick={onShareStory}
              className="inline-flex min-h-11 items-center gap-2 rounded-full bg-vang-non px-5 text-sm font-medium text-muc">
              <Share2 className="h-4 w-4" strokeWidth={1.75} /> {t.shareStory}
            </button>
          )}
          <button type="button" onClick={onClose}
            className="inline-flex min-h-11 items-center rounded-full border border-nau-go/30 px-5 text-sm font-medium hover:bg-kem focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen">
            {t.close}
          </button>
        </div>
      </div>
    </div>,
    document.body,
  );
}
