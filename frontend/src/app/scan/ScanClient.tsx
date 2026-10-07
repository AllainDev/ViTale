'use client';

import { useCallback, useEffect, useRef, useState } from 'react';
import Image from 'next/image';
import Link from 'next/link';
import { Loader2 } from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import { useLanguage } from '../../context/LanguageContext';
import { AppBackground } from '../../components/AppBackground';
import { BrandLoader } from '../../components/site/BrandLoader';
import UnlockCelebration from '../../components/dolls/UnlockCelebration';
import { claimToken, goToAssistant, navigateTo } from '../../components/dolls/PendingClaimRunner';
import { getPendingClaim, parseClaimInput, savePendingClaim } from '../../lib/pendingClaim';
import { format, tr } from '../../lib/i18n';
import { userMessage } from '../../lib/userError';
import { pathFor } from '../../lib/routes';
import type { OwnedDoll } from '../../lib/api';

type State = 'reading' | 'claiming' | 'success' | 'error' | 'empty';

const CELEBRATION_MS = 1600;

const btnPrimary = 'inline-flex h-11 items-center justify-center rounded-full bg-hong-sen px-6 text-sm font-semibold text-white shadow-md hover:opacity-90';
const btnGhost = 'inline-flex h-11 items-center justify-center rounded-full border border-muc/20 bg-white/70 px-6 text-sm font-semibold text-muc hover:bg-white';

export default function ScanClient() {
  const { isAuthenticated, isLoading } = useAuth();
  const { language } = useLanguage();
  const t = tr(language);
  const lang = language === 'vi' ? 'vi' : 'en';

  const [state, setState] = useState<State>('reading');
  const [token, setToken] = useState<string | null>(null);
  const [doll, setDoll] = useState<OwnedDoll | null>(null);
  const [alreadyOwned, setAlreadyOwned] = useState(false);
  const [errorText, setErrorText] = useState('');
  const [canRetry, setCanRetry] = useState(false);
  const read = useRef(false);
  const started = useRef(false);

  // 1. Đọc mã MỘT lần (StrictMode chạy effect 2 lần) rồi xoá mã khỏi thanh địa chỉ.
  useEffect(() => {
    if (read.current) return;
    read.current = true;
    const fromUrl = parseClaimInput(window.location.href);
    const found = fromUrl ?? getPendingClaim();
    if (window.location.search || window.location.hash) window.history.replaceState(null, '', '/scan');
    if (!found) {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- mã chỉ đọc được từ URL/localStorage sau khi mount
      setState('empty');
      return;
    }
    // Giữ mã chờ ngay — mất mạng / đăng nhập giữa chừng vẫn còn mã.
    savePendingClaim(found);
    setToken(found);
  }, []);

  const run = useCallback(async (tk: string) => {
    setState('claiming');
    const outcome = await claimToken(tk);
    if (outcome.kind === 'login') {
      navigateTo(`${pathFor(lang, 'auth')}?reason=claim`);
      return;
    }
    if (outcome.kind === 'error') {
      setErrorText(userMessage(outcome.err, t));
      setCanRetry(!outcome.terminal);
      setState('error');
      return;
    }
    setDoll(outcome.doll);
    setAlreadyOwned(outcome.alreadyOwned);
    setState('success');
  }, [t, lang]);

  // 2. Có mã + biết trạng thái đăng nhập ⇒ chuyển đăng nhập hoặc mở khoá (đúng một lần).
  useEffect(() => {
    if (!token || isLoading || started.current) return;
    started.current = true;
    if (!isAuthenticated) {
      savePendingClaim(token);
      navigateTo(`${pathFor(lang, 'auth')}?reason=claim`);
      return;
    }
    // eslint-disable-next-line react-hooks/set-state-in-effect -- bắt đầu mở khoá đúng một lần khi đã biết trạng thái đăng nhập
    void run(token);
  }, [token, isLoading, isAuthenticated, run, lang]);

  // 3. Mở khoá xong ⇒ hiệu ứng rồi vào Trợ lý 3D.
  useEffect(() => {
    if (state !== 'success' || !doll) return;
    const id = window.setTimeout(() => goToAssistant(doll.productId), CELEBRATION_MS);
    return () => window.clearTimeout(id);
  }, [state, doll]);

  if (state === 'reading') return <BrandLoader />;

  const dollName = doll ? (lang === 'vi' ? (doll.nameVi ?? doll.nameEn) : doll.nameEn) : '';

  return (
    <main className="relative min-h-screen bg-giay-do">
      <AppBackground />
      <div className="relative z-10 flex min-h-screen items-center justify-center px-4 py-10">
        <section className="w-full max-w-md rounded-3xl border border-white/60 bg-white/70 p-8 text-center shadow-[0_20px_60px_-20px_rgba(15,58,44,0.35)] backdrop-blur-md">
          <Image src="/brand/vitale-logo.png" alt="ViTale" width={64} height={63} className="mx-auto mb-6 h-auto w-16" />

          {state === 'claiming' && (
            <div role="status" aria-live="polite" className="flex flex-col items-center gap-3">
              <Loader2 className="h-8 w-8 animate-spin text-hong-sen" aria-hidden="true" />
              <p className="font-heading text-lg text-muc">{t.scan.claiming}</p>
            </div>
          )}

          {state === 'success' && doll && (
            <div className="space-y-6">
              <UnlockCelebration doll={doll} language={lang} caption={alreadyOwned ? t.scan.alreadyOwned : t.scan.unlocked} />
              <button type="button" className={btnPrimary} onClick={() => goToAssistant(doll.productId)}>
                {format(t.scan.meetNow, { name: dollName })}
              </button>
            </div>
          )}

          {state === 'error' && (
            <div className="space-y-4">
              <h1 className="font-heading text-2xl text-muc">{t.scan.errorTitle}</h1>
              <p role="alert" className="text-sm text-chu-phu">{errorText}</p>
              <div className="flex flex-col items-center gap-2 pt-2">
                {canRetry && token && (
                  <button type="button" className={btnPrimary} onClick={() => void run(token)}>{t.errors.tryAgain}</button>
                )}
                <Link href={`${pathFor(lang, 'contact')}?topic=account`} className={btnGhost}>{t.scan.contact}</Link>
                <Link href="/" className="text-sm text-chu-phu underline-offset-4 hover:underline">{t.errors.backHome}</Link>
              </div>
            </div>
          )}

          {state === 'empty' && (
            <div className="space-y-4">
              <h1 className="font-heading text-2xl text-muc">{t.scan.emptyTitle}</h1>
              <p className="text-sm text-chu-phu">{t.scan.emptyBody}</p>
              <div className="flex flex-col items-center gap-2 pt-2">
                <Link href={`${pathFor(lang, 'assistant')}?scan=1`} className={btnPrimary}>{t.scan.openScanner}</Link>
                <Link href="/" className="text-sm text-chu-phu underline-offset-4 hover:underline">{t.errors.backHome}</Link>
              </div>
            </div>
          )}
        </section>
      </div>
    </main>
  );
}
