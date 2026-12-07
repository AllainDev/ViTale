'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { useLanguage } from '../../context/LanguageContext';
import { tr } from '../../lib/i18n';
import { useAuth } from '../../context/AuthContext';
import GoogleLoginButton from './GoogleLoginButton';
import FacebookLoginButton from './FacebookLoginButton';
import { hasPendingClaim } from '../../lib/pendingClaim';
import { safeReturnTo } from '../../lib/routes';
import type { ActiveScreen, BrandTheme } from '../../types';
import { API_BASE_URL } from '@/lib/apiBase';
import { authErrorCode, authErrorMessage } from '../../lib/authErrors';
import { isPasswordValid } from '../../lib/passwordPolicy';
import { PasswordChecklist } from './PasswordChecklist';

/** V4-03: chống bấm liên tục nút gửi lại email xác minh. */
const RESEND_COOLDOWN_MS = 60_000;

interface AuthScreenProps {
  brandTheme: BrandTheme;
  setActiveScreen: (s: ActiveScreen) => void;
  setAuthMode?: (m: 'login' | 'register') => void;
  claimNotice?: boolean;
  onLoginSuccess?: (user: { fullName?: string; hasPassword?: boolean }) => void;
}

export default function AuthScreen({ brandTheme, setActiveScreen, claimNotice, onLoginSuccess }: AuthScreenProps) {
  const router = useRouter();
  const { language: currentLanguage } = useLanguage();
  const t = tr(currentLanguage);
  const lang = currentLanguage === 'vi' ? 'vi' : 'en';
  const { refreshProfile } = useAuth();

  const [mode, setMode] = useState<'login' | 'register'>('login');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [fullName, setFullName] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  // Mã lỗi của lần gửi gần nhất — quyết định nút phụ (gửi lại email xác minh / đăng nhập / quên mật khẩu).
  const [errorCode, setErrorCode] = useState<string | undefined>();
  const [success, setSuccess] = useState('');
  const [resendMsg, setResendMsg] = useState('');
  const [resendLocked, setResendLocked] = useState(false);

  const reset = (next: 'login' | 'register') => {
    setMode(next);
    setError('');
    setErrorCode(undefined);
    setResendMsg('');
    setSuccess('');
    setEmail('');
    setPassword('');
    setFullName('');
  };

  const onSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (mode === 'register' && !fullName.trim()) {
      setError(t.authMsg.nameRequired);
      return;
    }
    if (!email) { setError(t.authMsg.emailRequired); return; }
    if (!password) { setError(t.authMsg.passwordRequired); return; }

    setLoading(true);
    try {
      const baseUrl = API_BASE_URL;
      const endpoint = mode === 'login' ? '/auth/login' : '/auth/register';
      const body = mode === 'login'
        ? { email: email.trim(), password }
        : { email: email.trim(), password, fullName: fullName.trim() };

      const res = await fetch(`${baseUrl}${endpoint}`, {
        method: 'POST',
        credentials: 'include',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body),
      });
      const data = (await res.json().catch(() => ({}))) as Record<string, unknown>;

      if (!res.ok) {
        setError(authErrorMessage(res.status, data, lang));
        setErrorCode(authErrorCode(data));
        setResendMsg('');
        setLoading(false);
        return;
      }

      if (mode === 'login') {
        await refreshProfile();
        if (data.user && typeof data.user === 'object') {
          onLoginSuccess?.(data.user as { fullName?: string; hasPassword?: boolean });
        }
        setSuccess(t.authMsg.loginSuccess);
        setEmail('');
        setPassword('');
        setError('');
        // V3-06 (E1): quay lại trang trước khi đăng nhập (returnTo nội bộ), không có ⇒ Trợ lý 3D.
        if (!hasPendingClaim()) {
          const back = safeReturnTo(new URLSearchParams(window.location.search).get('returnTo'));
          if (back) router.push(back); else setActiveScreen('assistant');
        }
      } else {
        setSuccess(hasPendingClaim() ? `${t.auth.registerSuccess} ${t.scan.verifyThenLogin}` : t.auth.registerSuccess);
        reset('login');
      }
    } catch {
      setError(authErrorMessage(0, undefined, lang));
      setErrorCode(undefined);
    } finally {
      setLoading(false);
    }
  };

  const resendVerification = async () => {
    setResendLocked(true);
    setTimeout(() => setResendLocked(false), RESEND_COOLDOWN_MS);
    try {
      const res = await fetch(`${API_BASE_URL}/auth/resend-verification`, {
        method: 'POST',
        credentials: 'include',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ email: email.trim() }),
      });
      if (res.ok) setResendMsg(t.authErrors.resendSent);
      else setError(authErrorMessage(res.status, await res.json().catch(() => ({})), lang));
    } catch {
      setError(authErrorMessage(0, undefined, lang));
    }
  };

  const loginWithSameEmail = () => {
    setMode('login');
    setError('');
    setPassword('');
  };

  return (
    <div className="min-h-[480px] flex items-center justify-center p-6 relative">
      <div
        className="absolute inset-0 bg-cover bg-center opacity-10"
        style={{
          backgroundImage:
            "url('https://lh3.googleusercontent.com/aida-public/AB6AXuArR9QwkuswMHklXS9n8-WJ1AQv0c94IkOPyayApl-YSNbz29fX4c01Ta_K-hK4D1ffFz0kH6I6zOkflvdUF_ouqnwlaOE3YvDN5S5G6n_EB3yStIEd9nRc38-K5SyXkxwvA2dIGCnuw6S-RmXbgTJTGxO8itgGOCFIT5-VP6ZRzEDqBLu19Uk0yQ0V2uAvQ4fZQ1ysS7ls0DeB8MCdCkaiCRshzJ0QtWDCMIUZFJp3VsehH-Jh3xhvBA')",
        }}
      />

      <div className="bg-white rounded-2xl border border-stone-200/80 p-8 max-w-sm w-full shadow-2xl relative z-10 transition-all text-xs text-stone-600 space-y-6">
        <div className="flex border-b border-stone-100 pb-2">
          <button
            onClick={() => reset('login')}
            className={`flex-1 text-center font-bold pb-2 transition-colors ${mode === 'login' ? 'text-amber-800 border-b-2 border-amber-800' : 'text-stone-400'}`}
            style={{ color: mode === 'login' ? brandTheme.secondaryColor : '#9ca3af', borderColor: brandTheme.secondaryColor }}
          >
            {t.auth.loginBtn}
          </button>
          <button
            onClick={() => reset('register')}
            className={`flex-1 text-center font-bold pb-2 transition-colors ${mode === 'register' ? 'text-amber-800 border-b-2 border-amber-800' : 'text-stone-400'}`}
            style={{ color: mode === 'register' ? brandTheme.secondaryColor : '#9ca3af', borderColor: brandTheme.secondaryColor }}
          >
            {t.auth.registerBtn}
          </button>
        </div>

        <div className="text-center">
          <h2 className="font-serif text-xl font-bold text-stone-800">
            {mode === 'login' ? t.auth.welcomeBack : t.auth.joinJourney}
          </h2>
          <p className="text-stone-400 mt-1 text-[11px]">
            {mode === 'login' ? t.auth.loginSubtitle : t.auth.registerSubtitle}
          </p>
        </div>

        <form onSubmit={onSubmit} noValidate className="space-y-4">
          {claimNotice && (
            <div role="status" className="flex items-start gap-2 rounded border border-hong-sen/30 bg-hong-phan/40 p-2 text-[11px] text-muc">
              <span aria-hidden="true">🎁</span>
              <span>{t.scan.loginToUnlock}</span>
            </div>
          )}
          {error && (
            <div role="alert" className="bg-red-50 text-red-600 p-2 text-[10px] rounded border border-red-200 space-y-2">
              <p>{error}</p>
              {errorCode === 'AUTH_EMAIL_NOT_VERIFIED' && (
                <button type="button" onClick={resendVerification} disabled={resendLocked}
                  className="font-bold underline disabled:opacity-50 disabled:no-underline">
                  {t.authErrors.resendVerification}
                </button>
              )}
              {errorCode === 'AUTH_EMAIL_TAKEN' && (
                <div className="flex gap-4">
                  <button type="button" onClick={loginWithSameEmail} className="font-bold underline">{t.auth.loginBtn}</button>
                  <button type="button" onClick={() => router.push('/auth/forgot-password')} className="font-bold underline">{t.auth.forgotPasswordText}</button>
                </div>
              )}
            </div>
          )}
          {resendMsg && <div role="status" className="bg-emerald-50 text-emerald-600 p-2 text-[10px] rounded border border-emerald-200">{resendMsg}</div>}
          {success && <div className="bg-emerald-50 text-emerald-600 p-2 text-[10px] rounded border border-emerald-200">{success}</div>}

          <div className="grid grid-cols-2 gap-3 mb-6">
            <GoogleLoginButton label="Google" />
            <FacebookLoginButton label="Facebook" />
          </div>

          <div className="relative flex items-center py-2 mb-4">
            <div className="flex-grow border-t border-stone-200"></div>
            <span className="flex-shrink-0 mx-4 text-stone-400 text-[10px] uppercase font-bold">{t.auth.orUseEmail}</span>
            <div className="flex-grow border-t border-stone-200"></div>
          </div>

          {mode === 'register' && (
            <div className="space-y-1">
              <label htmlFor="auth-fullname" className="font-bold text-stone-700 block">{t.auth.fullNameLabel}</label>
              <input
                id="auth-fullname"
                type="text"
                required
                value={fullName}
                onChange={(e) => { setFullName(e.target.value); setError(''); }}
                placeholder={t.auth.fullNamePlaceholder}
                className="w-full bg-stone-50 border-0 border-b-2 border-stone-200 focus:border-amber-600 px-3 py-2 rounded focus:outline-none focus:bg-white text-xs"
              />
            </div>
          )}

          <div className="space-y-1">
            <label htmlFor="auth-email" className="font-bold text-stone-700 block">{t.auth.emailLabel}</label>
            <input
              id="auth-email"
              type="email"
              autoComplete="email"
              required
              value={email}
              onChange={(e) => { setEmail(e.target.value); setError(''); }}
              placeholder={t.auth.emailPlaceholder}
              className="w-full bg-stone-50 border-0 border-b-2 border-stone-200 focus:border-amber-600 px-3 py-2 rounded focus:outline-none focus:bg-white text-xs"
            />
          </div>

          <div className="space-y-1">
            <div className="flex justify-between items-center">
              <label htmlFor="auth-password" className="font-bold text-stone-700 block">{t.auth.passwordLabel}</label>
              {mode === 'login' && (
                <button
                  type="button"
                  onClick={() => router.push('/auth/forgot-password')}
                  className="text-[10px] text-stone-500 hover:text-amber-700 hover:underline"
                >
                  {t.auth.forgotPasswordText}
                </button>
              )}
            </div>
            <input
              id="auth-password"
              type="password"
              autoComplete={mode === 'login' ? 'current-password' : 'new-password'}
              required
              value={password}
              onChange={(e) => { setPassword(e.target.value); setError(''); }}
              placeholder={t.auth.passwordPlaceholder}
              className="w-full bg-stone-50 border-0 border-b-2 border-stone-200 focus:border-amber-600 px-3 py-2 rounded focus:outline-none focus:bg-white text-xs"
            />
            {mode === 'register' && <PasswordChecklist password={password} t={t} />}
          </div>

          <button
            type="submit"
            disabled={loading || (mode === 'register' && !isPasswordValid(password))}
            className="w-full bg-hong-sen text-white font-bold py-3 mt-4 rounded-full transition-all hover:scale-102 active:scale-98 shadow-md disabled:opacity-50 flex items-center justify-center gap-2"
            style={{ backgroundColor: brandTheme.primaryColor }}
          >
            {loading && <div className="w-4 h-4 border-2 border-white/30 border-t-white rounded-full animate-spin" />}
            {mode === 'login' ? t.auth.loginBtn : t.auth.registerBtn}
          </button>
        </form>

        <div className="text-center pt-2">
          <span className="text-[10px] text-stone-400">
            {mode === 'login' ? t.auth.noAccount + ' ' : t.auth.hasAccount + ' '}
            <button
              onClick={() => reset(mode === 'login' ? 'register' : 'login')}
              className="font-bold hover:underline"
              style={{ color: brandTheme.secondaryColor }}
            >
              {mode === 'login' ? t.auth.registerBtn : t.auth.loginBtn}
            </button>
          </span>
        </div>
      </div>
    </div>
  );
}