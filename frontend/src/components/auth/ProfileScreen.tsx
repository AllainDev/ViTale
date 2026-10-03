'use client';

import { useEffect, useState } from 'react';
import { useLanguage } from '../../context/LanguageContext';
import { tr } from '../../lib/i18n';
import { useAuth } from '../../context/AuthContext';
import type { ActiveScreen } from '../../types';

const extractCode = (data: Record<string, unknown>): string | undefined =>
  typeof data.code === 'string' ? data.code : undefined;

const mapAuthCode = (code: string | undefined, lang: string): string | null => {
  if (lang !== 'vi') return null;
  const vi: Record<string, string> = {
    AUTH_INVALID_CREDENTIALS: 'Mật khẩu hiện tại không đúng.',
    AUTH_SOCIAL_ONLY: 'Tài khoản đăng nhập bằng mạng xã hội — không thể đổi mật khẩu.',
  };
  return code && vi[code] ? vi[code] : null;
};

interface ProfileScreenProps {
  setActiveScreen: (s: ActiveScreen) => void;
}

export default function ProfileScreen({ setActiveScreen }: ProfileScreenProps) {
  const { user, logout, refreshProfile } = useAuth();
  const { language: currentLanguage } = useLanguage();
  const t = tr(currentLanguage);

  const [fullName, setFullName] = useState('');
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [hasPassword, setHasPassword] = useState(true);
  const [updateMsg, setUpdateMsg] = useState({ text: '', type: '' });
  const [pwMsg, setPwMsg] = useState({ text: '', type: '' });
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    if (!user) return;
    // eslint-disable-next-line react-hooks/set-state-in-effect -- reset trước khi fetch để không nháy tên cũ
    setFullName('');
    const fetchProfile = async () => {
      try {
        const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
        const baseUrl = apiUrl.endsWith('/api/v1') ? apiUrl : `${apiUrl}/api/v1`;
        const res = await fetch(`${baseUrl}/auth/profile`, { credentials: 'include' });
        const data = (await res.json().catch(() => ({}))) as Record<string, unknown>;
        if (res.ok) {
          setFullName((typeof data.fullName === 'string' && data.fullName) || user.email.split('@')[0]);
          setHasPassword(data.hasPassword !== false);
        } else if (res.status === 401) {
          logout();
          setActiveScreen('auth');
        }
      } catch {
        setFullName(user.email.split('@')[0]);
      }
    };
    fetchProfile();
  }, [user, logout, setActiveScreen]);

  const onUpdate = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    setUpdateMsg({ text: '', type: '' });
    try {
      const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
      const baseUrl = apiUrl.endsWith('/api/v1') ? apiUrl : `${apiUrl}/api/v1`;
      const res = await fetch(`${baseUrl}/auth/profile`, {
        method: 'POST',
        credentials: 'include',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ fullName }),
      });
      const data = (await res.json().catch(() => ({}))) as Record<string, unknown>;
      if (!res.ok) {
        const mapped = mapAuthCode(extractCode(data), currentLanguage);
        const fallback = (typeof data.error === 'string' && data.error) || t.profile_alt.authError;
        setUpdateMsg({ text: mapped || fallback, type: 'error' });
        return;
      }
      setUpdateMsg({ text: t.profile_alt.infoUpdated, type: 'success' });
      await refreshProfile();
    } catch {
      setUpdateMsg({ text: t.profile_alt.authError, type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  const onChangePassword = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!currentPassword || !newPassword) {
      setPwMsg({ text: t.profile_alt.passwordRequired, type: 'error' });
      return;
    }
    setLoading(true);
    setPwMsg({ text: '', type: '' });
    try {
      const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
      const baseUrl = apiUrl.endsWith('/api/v1') ? apiUrl : `${apiUrl}/api/v1`;
      const res = await fetch(`${baseUrl}/auth/change-password`, {
        method: 'POST',
        credentials: 'include',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ currentPassword, newPassword }),
      });
      const data = (await res.json().catch(() => ({}))) as Record<string, unknown>;
      if (!res.ok) {
        const mapped = mapAuthCode(extractCode(data), currentLanguage);
        const fallback = (typeof data.error === 'string' && data.error) || t.profile_alt.authError;
        setPwMsg({ text: mapped || fallback, type: 'error' });
        return;
      }
      setPwMsg({ text: t.profile_alt.passwordUpdated, type: 'success' });
      setCurrentPassword('');
      setNewPassword('');
    } catch {
      setPwMsg({ text: t.profile_alt.authError, type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  if (!user) return null;

  return (
    <div className="p-6 md:p-10 screen-enter max-w-2xl mx-auto w-full">
      <div className="bg-gradient-to-br from-amber-50 via-stone-50 to-stone-100 rounded-3xl border border-stone-200 p-8 mb-6 flex flex-col items-center gap-4 shadow-sm">
        {user.avatar ? (
          <img src={user.avatar} alt={t.profilePage.avatarAlt} className="w-24 h-24 rounded-full object-cover ring-4 ring-amber-200 shadow-lg" />
        ) : (
          <div className="w-24 h-24 rounded-full bg-amber-700 flex items-center justify-center text-white font-serif font-black text-3xl shadow-lg">
            {user.email[0].toUpperCase()}
          </div>
        )}
        <div className="text-center">
          <h1 className="font-serif text-2xl font-black text-stone-800">{fullName || user.email.split('@')[0]}</h1>
          <p className="text-stone-500 text-sm mt-0.5">{user.email}</p>
        </div>
      </div>

      <div className="space-y-6">
        <div className="bg-white rounded-3xl border border-stone-200 p-6 md:p-8 shadow-sm">
          <h2 className="text-lg font-serif font-black text-stone-800 mb-4">{t.profile_alt.accountInfo}</h2>

          {!user.isRegistered ? (
            <div className="bg-amber-50 rounded-2xl p-6 text-center">
              <p className="text-stone-700 font-medium mb-4">{t.profilePage.guestNotice}</p>
              <button
                onClick={() => setActiveScreen('auth')}
                className="px-6 py-2 bg-amber-600 text-white rounded-full font-bold hover:bg-amber-700 transition-colors"
              >
                {t.profilePage.signUpOrIn}
              </button>
            </div>
          ) : (
            <>
              <form onSubmit={onUpdate} noValidate className="space-y-4 mb-8">
                {updateMsg.text && (
                  <div className={`p-3 rounded-xl mb-4 text-sm font-medium ${updateMsg.type === 'success' ? 'bg-emerald-50 text-emerald-700' : 'bg-red-50 text-red-600'}`}>
                    {updateMsg.text}
                  </div>
                )}
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-stone-500 mb-1.5">{t.profile_alt.fullName}</label>
                  <input
                    type="text"
                    value={fullName}
                    onChange={(e) => setFullName(e.target.value)}
                    className="w-full px-4 py-3 bg-white border border-stone-300 rounded-xl text-sm font-semibold text-stone-900 focus:outline-none focus:ring-2 focus:ring-amber-500 focus:border-amber-500 transition-all shadow-sm"
                    placeholder={t.profilePage.namePlaceholder}
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-stone-500 mb-1.5">{t.auth?.emailLabel || 'Email'}</label>
                  <input
                    type="text"
                    value={user.email}
                    disabled
                    className="w-full px-4 py-3 bg-stone-100 border border-stone-200 rounded-xl text-sm text-stone-500 cursor-not-allowed"
                  />
                </div>
                <button
                  type="submit"
                  disabled={loading}
                  className="px-6 py-2.5 bg-stone-800 text-white text-sm font-bold rounded-full hover:bg-stone-900 transition-colors disabled:opacity-50"
                >
                  {loading ? '...' : t.profile_alt.updateInfo}
                </button>
              </form>

              {hasPassword && (
                <>
                  <div className="h-px bg-stone-100 mb-6"></div>
                  <form onSubmit={onChangePassword} noValidate className="space-y-4">
                    <h3 className="text-sm font-bold text-stone-800 mb-2">{t.profile_alt.changePassword}</h3>
                    {pwMsg.text && (
                      <div className={`p-3 rounded-xl mb-4 text-sm font-medium ${pwMsg.type === 'success' ? 'bg-emerald-50 text-emerald-700' : 'bg-red-50 text-red-600'}`}>
                        {pwMsg.text}
                      </div>
                    )}
                    <div>
                      <label className="block text-xs font-bold uppercase tracking-wider text-stone-500 mb-1.5">{t.profile_alt.currentPassword}</label>
                      <input
                        type="password"
                        value={currentPassword}
                        onChange={(e) => setCurrentPassword(e.target.value)}
                        className="w-full px-4 py-3 bg-stone-50 border border-stone-200 rounded-xl text-sm focus:outline-none focus:ring-2 focus:ring-amber-500 focus:bg-white transition-all"
                        placeholder="••••••••"
                      />
                    </div>
                    <div>
                      <label className="block text-xs font-bold uppercase tracking-wider text-stone-500 mb-1.5">{t.profile_alt.newPassword}</label>
                      <input
                        type="password"
                        value={newPassword}
                        onChange={(e) => setNewPassword(e.target.value)}
                        className="w-full px-4 py-3 bg-stone-50 border border-stone-200 rounded-xl text-sm focus:outline-none focus:ring-2 focus:ring-amber-500 focus:bg-white transition-all"
                        placeholder="••••••••"
                      />
                      <p className="text-xs text-stone-500 mt-2">{t.profilePage.passwordHint}</p>
                    </div>
                    <button
                      type="submit"
                      disabled={loading}
                      className="px-6 py-2.5 bg-amber-600 text-white text-sm font-bold rounded-full hover:bg-amber-700 transition-colors disabled:opacity-50"
                    >
                      {loading ? '...' : t.profile_alt.changePassword}
                    </button>
                  </form>
                </>
              )}
            </>
          )}
        </div>
      </div>
    </div>
  );
}