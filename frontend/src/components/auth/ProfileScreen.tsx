'use client';

import { useEffect, useRef, useState } from 'react';
import { BookOpen, ChevronRight, LogOut, ShieldCheck, Trash2, Inbox, Gem } from 'lucide-react';
import { useLanguage } from '../../context/LanguageContext';
import { format, tr, type Language } from '../../lib/i18n';
import { useAuth } from '../../context/AuthContext';
import type { ActiveScreen } from '../../types';
import { API_BASE_URL } from '@/lib/apiBase';
import { authErrorCode, authErrorMessage } from '../../lib/authErrors';
import { isPasswordValid } from '../../lib/passwordPolicy';
import { PasswordChecklist } from './PasswordChecklist';
import { request, dollsApi, type OnlinePass, type OwnedDoll } from '../../lib/api';
import { formatPremiumDate } from '../../lib/payments';
import { isHidden, pathFor } from '../../lib/routes';
import { clearLocalAccountData } from '../../lib/localAccountData';
import { GlassCard } from '../ui/GlassCard';
import { NeuInput, NeuSelect } from '../ui/NeuInput';
import { DefaultAvatar } from '../site/AccountMenu';
import { avatarApi } from '../../lib/avatar';

/** Tên ngôn ngữ viết bằng chính ngôn ngữ đó (không dịch). */
const LANG_NAMES: Record<Language, string> = { vi: 'Tiếng Việt', en: 'English' };

interface MyRequest { code: string; type: string; status: string; createdAt: string }

interface ProfileScreenProps {
  setActiveScreen: (s: ActiveScreen) => void;
}

const btnPrimary = 'inline-flex min-h-11 items-center justify-center gap-2 rounded-full bg-hong-sen px-6 text-sm font-semibold text-white transition-colors hover:bg-hong-sen/90 disabled:opacity-40 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-vang-non';
const btnLine = 'inline-flex min-h-11 items-center justify-center gap-2 rounded-full border border-nau-go/30 px-5 text-sm font-medium text-muc transition-colors hover:bg-kem disabled:opacity-40 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-hong-sen';
const card = 'p-5 md:p-6';
const h2 = 'mb-4 flex items-center gap-2 font-serif text-lg text-muc';

/**
 * V3-15: Hồ sơ — 2 cột desktop / 1 cột mobile: thẻ hồ sơ · búp bê của tôi · lối tắt hộ chiếu · bảo mật · phiếu yêu cầu.
 * Ô nhập NeuInput (nhãn trên, lỗi dưới), nút Lưu chỉ bật khi có thay đổi. Xoá tài khoản = gửi phiếu sau khi gõ XÓA/DELETE.
 */
export default function ProfileScreen({ setActiveScreen }: ProfileScreenProps) {
  const { user, logout, refreshProfile } = useAuth();
  const { language: currentLanguage, setLanguage } = useLanguage();
  const lang = currentLanguage as Language;
  const t = tr(lang);
  const p = t.profilePage;

  const [fullName, setFullName] = useState('');
  const [savedName, setSavedName] = useState('');
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [hasPassword, setHasPassword] = useState(true);
  const [updateMsg, setUpdateMsg] = useState({ text: '', type: '' });
  const [pwMsg, setPwMsg] = useState({ text: '', type: '' });
  const [pwErrors, setPwErrors] = useState<{ current?: boolean; next?: boolean }>({});
  const [loading, setLoading] = useState(false);
  const [dolls, setDolls] = useState<OwnedDoll[] | null>(null);
  const [onlinePass, setOnlinePass] = useState<(OnlinePass & { daysLeft: number }) | null>(null);
  const [requests, setRequests] = useState<MyRequest[] | null>(null);
  const [loadFailed, setLoadFailed] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [deleteText, setDeleteText] = useState('');
  const [deleteResult, setDeleteResult] = useState<string | null>(null);
  const [avatarBusy, setAvatarBusy] = useState(false);
  const [avatarError, setAvatarError] = useState(false);
  const fileRef = useRef<HTMLInputElement>(null);

  const changeAvatar = async (run: () => Promise<void>) => {
    setAvatarBusy(true);
    setAvatarError(false);
    try { await run(); await refreshProfile(); } catch { setAvatarError(true); } finally { setAvatarBusy(false); }
  };

  useEffect(() => {
    if (!user?.isRegistered) return;
    const fetchProfile = async () => {
      try {
        const res = await fetch(`${API_BASE_URL}/auth/profile`, { credentials: 'include' });
        const data = (await res.json().catch(() => ({}))) as Record<string, unknown>;
        if (res.ok) {
          const name = (typeof data.fullName === 'string' && data.fullName) || user.email.split('@')[0];
          setFullName(name);
          setSavedName(name);
          setHasPassword(data.hasPassword !== false);
        } else if (res.status === 401) {
          logout();
          setActiveScreen('auth');
        }
      } catch {
        setFullName(user.email.split('@')[0]);
      }
    };
    void fetchProfile();
    dollsApi.mine().then((r) => { setDolls(r.dolls); setOnlinePass(r.onlinePass ? { ...r.onlinePass, daysLeft: Math.max(1, Math.ceil((Date.parse(r.onlinePass.expiresAt) - Date.now()) / 86_400_000)) } : null); }).catch(() => { setDolls([]); setLoadFailed(true); });
    request<MyRequest[]>('/me/requests', { cache: 'no-store' }).then(setRequests).catch(() => { setRequests([]); setLoadFailed(true); });
  }, [user, logout, setActiveScreen]);

  if (!user) return null;

  if (!user.isRegistered) {
    return (
      <div className="screen-enter mx-auto w-full max-w-md p-6 md:p-10">
        <GlassCard strong className="p-8 text-center">
          <p className="mb-5 text-muc">{p.guestNotice}</p>
          <button type="button" onClick={() => setActiveScreen('auth')} className={btnPrimary}>{p.signUpOrIn}</button>
        </GlassCard>
      </div>
    );
  }

  const nameError = fullName.trim() === '' ? p.nameRequired : null;
  const nameDirty = fullName.trim() !== savedName.trim();

  const onUpdate = async (e: React.FormEvent) => {
    e.preventDefault();
    if (nameError || !nameDirty) return;
    setLoading(true);
    setUpdateMsg({ text: '', type: '' });
    try {
      const res = await fetch(`${API_BASE_URL}/auth/profile`, {
        method: 'POST', credentials: 'include', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ fullName }),
      });
      const data = (await res.json().catch(() => ({}))) as Record<string, unknown>;
      if (!res.ok) {
        setUpdateMsg({ text: authErrorMessage(res.status, data, lang), type: 'error' });
        return;
      }
      setSavedName(fullName);
      setUpdateMsg({ text: t.profile_alt.infoUpdated, type: 'success' });
      await refreshProfile();
    } catch {
      setUpdateMsg({ text: authErrorMessage(0, undefined, lang), type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  const onChangePassword = async (e: React.FormEvent) => {
    e.preventDefault();
    const errs = { current: !currentPassword, next: !newPassword };
    setPwErrors(errs);
    if (errs.current || errs.next) return;
    // V4-03: kiểm chính sách mật khẩu trước khi gửi (danh sách điều kiện hiện dưới ô).
    if (!isPasswordValid(newPassword)) {
      setPwMsg({ text: t.authErrors.FIELD_PASSWORD, type: 'error' });
      return;
    }
    setLoading(true);
    setPwMsg({ text: '', type: '' });
    try {
      const res = await fetch(`${API_BASE_URL}/auth/change-password`, {
        method: 'POST', credentials: 'include', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ currentPassword, newPassword }),
      });
      const data = (await res.json().catch(() => ({}))) as Record<string, unknown>;
      if (!res.ok) {
        // Đổi mật khẩu: AUTH_INVALID_CREDENTIALS nghĩa là sai mật khẩu HIỆN TẠI (không phải sai email).
        const text = authErrorCode(data) === 'AUTH_INVALID_CREDENTIALS'
          ? t.authErrors.CURRENT_PASSWORD_WRONG
          : authErrorMessage(res.status, data, lang);
        setPwMsg({ text, type: 'error' });
        return;
      }
      setPwMsg({ text: t.profile_alt.passwordUpdated, type: 'success' });
      setCurrentPassword('');
      setNewPassword('');
    } catch {
      setPwMsg({ text: authErrorMessage(0, undefined, lang), type: 'error' });
    } finally {
      setLoading(false);
    }
  };

  const onLogoutAll = async () => {
    try { await request('/auth/logout-all', { method: 'POST' }); } catch { /* vẫn đăng xuất máy này */ }
    clearLocalAccountData(); // FINDINGS V4-013: như nút Đăng xuất — máy dùng chung
    await logout();
    setActiveScreen('auth');
  };

  const meet = async (productId: string) => {
    try { await dollsApi.setActive(productId); } catch { /* vẫn mở trợ lý */ }
    setActiveScreen('assistant');
  };

  const onDelete = async (e: React.FormEvent) => {
    e.preventDefault();
    if (deleteText.trim().toUpperCase() !== p.deleteWord) return;
    setLoading(true);
    try {
      const r = await request<{ code: string }>('/requests', {
        method: 'POST',
        body: JSON.stringify({
          type: 'AccountSupport', name: savedName || user.email, email: user.email, contactChannel: 'email', language: lang,
          message: format(p.deleteMessage, { email: user.email }), accountEmail: user.email, website: '',
        }),
      });
      setDeleteResult(format(p.deleteSent, { code: r.code }));
      setDeleting(false);
      setRequests((list) => [{ code: r.code, type: 'AccountSupport', status: 'New', createdAt: new Date().toISOString() }, ...(list ?? [])]);
    } catch {
      setDeleteResult(t.profile_alt.authError);
    } finally {
      setLoading(false);
    }
  };

  const msg = (m: { text: string; type: string }) => m.text && (
    <p role="status" className={`text-sm ${m.type === 'success' ? 'text-xanh-la' : 'text-do-son'}`}>{m.text}</p>
  );
  const date = (iso: string) => new Date(iso).toLocaleDateString(lang === 'vi' ? 'vi-VN' : 'en-GB');

  return (
    <div className="screen-enter mx-auto grid w-full max-w-5xl grid-cols-1 gap-5 p-4 md:grid-cols-2 md:p-10">
      {/* Cột trái: thẻ hồ sơ + bảo mật */}
      <div className="space-y-5">
        <GlassCard strong className={card}>
          <div className="mb-5 flex items-center gap-4">
            <div className="flex shrink-0 flex-col items-center gap-1">
              {user.avatar
                // eslint-disable-next-line @next/next/no-img-element -- ảnh đại diện trên R2, khung nhỏ
                ? <img src={user.avatar} alt={p.avatarAlt} className="h-16 w-16 rounded-full bg-kem object-cover" />
                : <DefaultAvatar className="h-16 w-16 overflow-hidden rounded-full" />}
            </div>
            <div className="min-w-0">
              <h1 className="truncate font-serif text-2xl text-muc">{savedName || user.email.split('@')[0]}</h1>
              <p className="truncate text-sm text-chu-phu">{user.email}</p>
              <div className="mt-2 flex flex-wrap gap-3 text-sm">
                <input ref={fileRef} type="file" accept="image/png,image/jpeg,image/webp" className="sr-only" tabIndex={-1}
                  onChange={(e) => { const f = e.target.files?.[0]; e.target.value = ''; if (f) void changeAvatar(() => avatarApi.upload(f)); }} />
                <button type="button" disabled={avatarBusy} onClick={() => fileRef.current?.click()}
                  className="min-h-11 font-medium text-hong-sen underline-offset-4 hover:underline disabled:opacity-50">
                  {avatarBusy ? p.saving : p.avatarChange}
                </button>
                {user.avatar && (
                  <button type="button" disabled={avatarBusy} onClick={() => void changeAvatar(avatarApi.remove)}
                    className="min-h-11 text-chu-phu underline-offset-4 hover:underline disabled:opacity-50">
                    {p.avatarRemove}
                  </button>
                )}
              </div>
              {avatarError && <p role="status" className="text-sm text-do-son">{p.avatarError}</p>}
            </div>
          </div>
          <form onSubmit={onUpdate} noValidate className="space-y-3">
            <NeuInput id="profile-name" label={t.profile_alt.fullName} value={fullName} onChange={(e) => setFullName(e.target.value)}
              placeholder={p.namePlaceholder} error={nameDirty ? nameError : null} autoComplete="name" className="min-h-11" />
            <NeuInput id="profile-email" label={t.auth?.emailLabel || 'Email'} value={user.email} disabled className="min-h-11 opacity-70" />
            <NeuSelect id="profile-lang" label={p.language} value={lang} onChange={(e) => setLanguage(e.target.value as Language)} className="min-h-11">
              {(Object.keys(LANG_NAMES) as Language[]).map((l) => <option key={l} value={l}>{LANG_NAMES[l]}</option>)}
            </NeuSelect>
            {msg(updateMsg)}
            <button type="submit" disabled={loading || !nameDirty || !!nameError} className={btnPrimary}>
              {loading ? p.saving : p.save}
            </button>
          </form>
        </GlassCard>

        <GlassCard className={card}>
          <h2 className={h2}><ShieldCheck className="h-5 w-5 text-hong-sen" strokeWidth={1.75} aria-hidden /> {p.security}</h2>
          {hasPassword ? (
            <form onSubmit={onChangePassword} noValidate className="mb-6 space-y-3">
              <h3 className="text-sm font-semibold text-muc">{t.profile_alt.changePassword}</h3>
              <NeuInput id="profile-current-pw" type="password" autoComplete="current-password" label={t.profile_alt.currentPassword}
                value={currentPassword} onChange={(e) => setCurrentPassword(e.target.value)} error={pwErrors.current ? t.profile_alt.passwordRequired : null} className="min-h-11" />
              <NeuInput id="profile-new-pw" type="password" autoComplete="new-password" label={t.profile_alt.newPassword}
                value={newPassword} onChange={(e) => setNewPassword(e.target.value)} error={pwErrors.next ? t.profile_alt.passwordRequired : null} hint={p.passwordHint} className="min-h-11" />
              <PasswordChecklist password={newPassword} t={t} />
              {msg(pwMsg)}
              <button type="submit" disabled={loading} className={btnLine}>{t.profile_alt.changePassword}</button>
            </form>
          ) : <p className="mb-6 text-sm text-chu-phu">{p.socialOnly}</p>}
          <div className="border-t border-nau-go/15 pt-4">
            <p className="mb-3 text-sm text-chu-phu">{p.logoutAllDesc}</p>
            <button type="button" onClick={onLogoutAll} className={btnLine}><LogOut className="h-4 w-4" strokeWidth={1.75} aria-hidden /> {p.logoutAll}</button>
          </div>
          <div className="mt-5 border-t border-nau-go/15 pt-4">
            <h3 className="mb-1 text-sm font-semibold text-muc">{p.deleteTitle}</h3>
            <p className="mb-3 text-sm text-chu-phu">{p.deleteDesc}</p>
            {deleteResult && <p role="status" className="mb-3 text-sm text-muc">{deleteResult}</p>}
            {deleting ? (
              <form onSubmit={onDelete} className="space-y-3">
                <NeuInput id="profile-delete" label={p.deleteConfirmLabel} value={deleteText} onChange={(e) => setDeleteText(e.target.value)} autoComplete="off" className="min-h-11" />
                <div className="flex flex-wrap gap-2">
                  <button type="submit" disabled={loading || deleteText.trim().toUpperCase() !== p.deleteWord} className={btnLine}>{p.deleteSubmit}</button>
                  <button type="button" onClick={() => { setDeleting(false); setDeleteText(''); }} className={btnLine}>{p.cancel}</button>
                </div>
              </form>
            ) : !deleteResult && (
              <button type="button" onClick={() => setDeleting(true)} className={btnLine}><Trash2 className="h-4 w-4" strokeWidth={1.75} aria-hidden /> {p.deleteTitle}</button>
            )}
          </div>
        </GlassCard>
      </div>

      {/* Cột phải: búp bê · hộ chiếu · phiếu */}
      <div className="space-y-5">
        <GlassCard className={card}>
          <h2 className={h2}><Gem className="h-5 w-5 text-hong-sen" strokeWidth={1.75} aria-hidden /> {p.myDolls}</h2>
          {dolls === null ? <div className="h-24 animate-pulse rounded-xl bg-giay-do-dam" /> : dolls.length === 0 && onlinePass ? (
            // V4-18 (D6): Premium mua online ⇒ thẻ Nàng Tấm "bản online"; hết hạn ⇒ thẻ mờ + link gia hạn.
            <div className={`flex items-center gap-3 ${onlinePass.status === 'expired' ? 'opacity-60' : ''}`} data-testid="online-pass">
              {/* eslint-disable-next-line @next/next/no-img-element -- ảnh tĩnh, khung nhỏ */}
              <img src="/images/dolls/nang-tam/nang-tam-trong-hop.webp" alt="" className="h-16 w-16 shrink-0 rounded-xl bg-kem object-cover" />
              <span className="min-w-0 flex-1">
                <span className="block truncate font-serif text-muc">Nàng Tấm</span>
                <span className="block text-xs text-chu-phu">{onlinePass.status === 'active'
                  ? `${format(p.onlinePassActive, { n: onlinePass.daysLeft })} · ${format(p.onlinePassUntil, { date: formatPremiumDate(onlinePass.expiresAt, lang) })}`
                  : format(p.onlinePassUntil, { date: formatPremiumDate(onlinePass.expiresAt, lang) })}</span>
              </span>
              {onlinePass.status === 'active'
                ? <button type="button" onClick={() => setActiveScreen('assistant')} className={btnLine}>{p.meetIn3d}</button>
                : <a href={pathFor(lang, 'premium')} className={btnLine}>{p.onlinePassExpired}</a>}
            </div>
          ) : dolls.length === 0 ? (
            <p className="text-sm text-chu-phu">{p.noDolls}</p>
          ) : (
            <ul className="space-y-3">
              {dolls.map((d) => (
                <li key={d.productId} className="flex items-center gap-3">
                  {d.coverImageUrl
                    // eslint-disable-next-line @next/next/no-img-element -- ảnh búp bê R2, khung nhỏ
                    ? <img src={d.coverImageUrl} alt="" className="h-16 w-16 shrink-0 rounded-xl bg-kem object-cover" />
                    : <span className="h-16 w-16 shrink-0 rounded-xl bg-kem" />}
                  <span className="min-w-0 flex-1 truncate font-serif text-muc">{lang === 'vi' ? d.nameVi || d.nameEn : d.nameEn}</span>
                  <button type="button" onClick={() => meet(d.productId)} className={btnLine}>{p.meetIn3d}</button>
                </li>
              ))}
            </ul>
          )}
        </GlassCard>

        {!isHidden('passport') && <button type="button" onClick={() => setActiveScreen('passport')}
          className="glass-card flex min-h-11 w-full items-center gap-4 rounded-2xl p-5 text-left transition-colors hover:bg-kem focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen md:p-6">
          <BookOpen className="h-6 w-6 shrink-0 text-hong-sen" strokeWidth={1.75} aria-hidden />
          <span className="flex-1">
            <span className="block font-serif text-lg text-muc">{p.passportShortcut}</span>
            <span className="block text-sm text-chu-phu">{p.passportShortcutDesc}</span>
          </span>
          <ChevronRight className="h-5 w-5 text-chu-phu" strokeWidth={1.75} aria-hidden />
        </button>}

        <GlassCard className={card}>
          <h2 className={h2}><Inbox className="h-5 w-5 text-hong-sen" strokeWidth={1.75} aria-hidden /> {p.myRequests}</h2>
          {requests === null ? <div className="h-16 animate-pulse rounded-xl bg-giay-do-dam" /> : requests.length === 0 ? (
            <p className="text-sm text-chu-phu">{p.noRequests}</p>
          ) : (
            <ul className="divide-y divide-nau-go/10" data-testid="my-requests">
              {requests.map((r) => (
                <li key={r.code} className="flex flex-wrap items-center gap-x-3 gap-y-1 py-2.5 text-sm">
                  <span className="font-mono text-muc">{r.code}</span>
                  <span className="text-chu-phu">{p.requestType[r.type as keyof typeof p.requestType] ?? r.type}</span>
                  <span className="ml-auto rounded-full bg-vang-nhat px-2.5 py-0.5 text-xs text-muc">{p.requestStatus[r.status as keyof typeof p.requestStatus] ?? r.status}</span>
                  <span className="w-full text-xs text-chu-phu sm:w-auto">{date(r.createdAt)}</span>
                </li>
              ))}
            </ul>
          )}
          {loadFailed && <p className="mt-2 text-xs text-chu-phu">{p.loadFailed}</p>}
        </GlassCard>
      </div>
    </div>
  );
}
