'use client';

import { Suspense, useState } from 'react';
import Image from 'next/image';
import { useRouter, useSearchParams } from 'next/navigation';
import { Eye, EyeOff } from 'lucide-react';
import { QRCodeSVG } from 'qrcode.react';
import { adminFetch, adminErrorText, AdminApiError, type StaffMe } from '@/lib/adminApi';
import { useStaff } from '@/context/StaffContext';
import { HOME_BY_ROLE, rolesForPath } from '@/components/admin/adminNav';
import RecoveryCodesView from '@/components/admin/RecoveryCodesView';

type Step = 'credentials' | 'totp' | 'enroll' | 'recovery';

interface LoginStep { step: 'totp' | 'enroll'; challengeId: string; otpauthUri?: string; secret?: string }
interface EnrollResult { me: StaffMe; recoveryCodes: string[] }

const inputCls =
  'h-12 w-full rounded-xl border border-stone-200 bg-white px-4 text-muc focus:outline-none focus:ring-2 focus:ring-hong-sen/40';
const primaryBtn =
  'h-12 w-full rounded-full bg-hong-sen text-white font-semibold disabled:opacity-60';

function groupSecret(secret: string): string {
  return secret.replace(/(.{4})/g, '$1 ').trim();
}

function safeNext(next: string | null): string | null {
  if (!next) return null;
  if (!next.startsWith('/admin/') || next.includes('//')) return null;
  return next;
}

function LoginContent() {
  const router = useRouter();
  const params = useSearchParams();
  const { refresh } = useStaff();
  const expired = params.get('expired') === '1';

  const [step, setStep] = useState<Step>('credentials');
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [challengeId, setChallengeId] = useState('');
  const [otpauthUri, setOtpauthUri] = useState('');
  const [secret, setSecret] = useState('');
  const [code, setCode] = useState('');
  const [useRecovery, setUseRecovery] = useState(false);
  const [recoveryCodes, setRecoveryCodes] = useState<string[]>([]);
  const [pendingMe, setPendingMe] = useState<StaffMe | null>(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const [secretCopied, setSecretCopied] = useState(false);

  const finish = async (me: StaffMe) => {
    await refresh();
    if (me.mustChangePassword) {
      router.replace('/admin/account?force=1');
      return;
    }
    // `next` là trang người trước (vd Admin) đang mở khi phiên hết hạn ⇒ chỉ quay lại nếu vai trò này được xem.
    const next = safeNext(params.get('next'));
    const allowed = next && (rolesForPath(next) ?? ['Admin', 'Manager']).includes(me.role);
    router.replace(allowed ? next : HOME_BY_ROLE[me.role]);
  };

  const handleError = (err: unknown) => {
    if (err instanceof AdminApiError && err.code === 'CHALLENGE_EXPIRED') {
      setStep('credentials');
      setCode('');
    }
    setError(adminErrorText(err));
  };

  const submitCredentials = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setLoading(true);
    const pwd = password;
    setPassword('');
    try {
      const res = await adminFetch<LoginStep>('/admin/auth/login', { method: 'POST', json: { username, password: pwd } });
      setChallengeId(res.challengeId);
      setCode('');
      if (res.step === 'enroll') {
        setOtpauthUri(res.otpauthUri ?? '');
        setSecret(res.secret ?? '');
        setStep('enroll');
      } else {
        setStep('totp');
      }
    } catch (err) {
      handleError(err);
    } finally {
      setLoading(false);
    }
  };

  const submitTotp = async (value: string) => {
    setError('');
    setLoading(true);
    try {
      const me = await adminFetch<StaffMe>('/admin/auth/totp', { method: 'POST', json: { challengeId, code: value } });
      await finish(me);
    } catch (err) {
      setCode('');
      handleError(err);
    } finally {
      setLoading(false);
    }
  };

  const submitEnroll = async (value: string) => {
    setError('');
    setLoading(true);
    try {
      const res = await adminFetch<EnrollResult>('/admin/auth/enroll', { method: 'POST', json: { challengeId, code: value } });
      setPendingMe(res.me);
      setRecoveryCodes(res.recoveryCodes);
      setStep('recovery');
    } catch (err) {
      setCode('');
      handleError(err);
    } finally {
      setLoading(false);
    }
  };

  const onCodeChange = (value: string, submit: (v: string) => void) => {
    const v = useRecovery ? value.toUpperCase() : value.replace(/\D/g, '').slice(0, 6);
    setCode(v);
    if (!useRecovery && v.length === 6 && !loading) submit(v);
  };

  const copySecret = async () => {
    try {
      await navigator.clipboard.writeText(secret);
      setSecretCopied(true);
    } catch {
      setSecretCopied(false);
    }
  };

  const subtitle: Record<Step, string> = {
    credentials: 'Đăng nhập dành cho nhân viên',
    totp: 'Nhập mã xác thực 2 bước',
    enroll: 'Thiết lập xác thực 2 bước',
    recovery: 'Lưu mã khôi phục',
  };

  return (
    <div className="min-h-screen bg-giay-do flex items-center justify-center px-4 py-10">
      <div className="max-w-[420px] w-full rounded-2xl bg-white/80 backdrop-blur-md border border-hong-phan/50 shadow-[0_20px_60px_-20px_rgba(184,58,114,0.25)] p-8">
        <div className="flex flex-col items-center text-center mb-6">
          <Image src="/brand/vitale-mark.png" alt="" width={48} height={48} className="h-12 w-12" />
          <h1 className="mt-3 font-heading text-2xl text-muc">ViTale — Quản trị</h1>
          <p className="mt-1 text-chu-phu text-sm">{subtitle[step]}</p>
        </div>

        {expired && step === 'credentials' && (
          <div className="mb-4 rounded-xl border border-amber-200 bg-amber-50 p-3 text-sm text-amber-900">
            Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.
          </div>
        )}

        {error && (
          <div role="alert" className="mb-4 bg-red-50 text-do-son border border-red-200 rounded-xl p-3 text-sm">
            {error}
          </div>
        )}

        {step === 'credentials' && (
          <form onSubmit={submitCredentials} className="space-y-4">
            <div>
              <label htmlFor="staff-username" className="block mb-1.5 text-sm font-medium text-muc">Tên đăng nhập</label>
              <input
                id="staff-username"
                type="text"
                autoComplete="username"
                required
                value={username}
                onChange={e => setUsername(e.target.value)}
                className={inputCls}
              />
            </div>
            <div>
              <label htmlFor="staff-password" className="block mb-1.5 text-sm font-medium text-muc">Mật khẩu</label>
              <div className="relative">
                <input
                  id="staff-password"
                  type={showPassword ? 'text' : 'password'}
                  autoComplete="current-password"
                  required
                  value={password}
                  onChange={e => setPassword(e.target.value)}
                  className={`${inputCls} pr-12`}
                />
                <button
                  type="button"
                  onClick={() => setShowPassword(s => !s)}
                  aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                  className="absolute right-3 top-1/2 -translate-y-1/2 p-1 text-chu-phu"
                >
                  {showPassword ? <EyeOff className="w-5 h-5" /> : <Eye className="w-5 h-5" />}
                </button>
              </div>
            </div>
            <button type="submit" disabled={loading} className={primaryBtn}>
              {loading ? 'Đang kiểm tra…' : 'Tiếp tục'}
            </button>
          </form>
        )}

        {step === 'totp' && (
          <form
            onSubmit={e => { e.preventDefault(); void submitTotp(code); }}
            className="space-y-4"
          >
            <div>
              <label htmlFor="staff-code" className="block mb-1.5 text-sm font-medium text-muc">
                {useRecovery ? 'Mã khôi phục' : 'Mã 6 số từ ứng dụng xác thực'}
              </label>
              <input
                id="staff-code"
                inputMode={useRecovery ? 'text' : 'numeric'}
                autoComplete="one-time-code"
                maxLength={11}
                placeholder={useRecovery ? 'XXXXX-XXXXX' : '123456'}
                value={code}
                onChange={e => onCodeChange(e.target.value, v => void submitTotp(v))}
                className={`${inputCls} text-center tracking-[0.3em] font-mono`}
                autoFocus
              />
            </div>
            <button type="submit" disabled={loading || code.length < 6} className={primaryBtn}>
              {loading ? 'Đang xác thực…' : 'Xác nhận'}
            </button>
            <button
              type="button"
              onClick={() => { setUseRecovery(r => !r); setCode(''); }}
              className="w-full text-sm text-hong-sen underline"
            >
              {useRecovery ? 'Dùng mã từ ứng dụng' : 'Dùng mã khôi phục'}
            </button>
          </form>
        )}

        {step === 'enroll' && (
          <form
            onSubmit={e => { e.preventDefault(); void submitEnroll(code); }}
            className="space-y-4"
          >
            <ol className="space-y-3 text-sm text-muc list-decimal pl-5">
              <li>Cài ứng dụng Google Authenticator, Authy hoặc 1Password trên điện thoại.</li>
              <li>
                Quét mã QR bên dưới bằng ứng dụng.
                <div className="mt-3 flex justify-center">
                  <div className="rounded-xl bg-white p-2 border border-stone-200">
                    {otpauthUri && <QRCodeSVG value={otpauthUri} size={196} includeMargin />}
                  </div>
                </div>
                <div className="mt-2 flex items-center justify-center gap-2">
                  <code className="font-mono text-xs text-chu-phu break-all">{groupSecret(secret)}</code>
                  <button type="button" onClick={copySecret} className="text-xs text-hong-sen underline shrink-0">
                    {secretCopied ? 'Đã sao chép' : 'Sao chép'}
                  </button>
                </div>
              </li>
              <li>Nhập 6 số ứng dụng hiển thị.</li>
            </ol>
            <input
              aria-label="Mã 6 số"
              inputMode="numeric"
              autoComplete="one-time-code"
              maxLength={6}
              placeholder="123456"
              value={code}
              onChange={e => onCodeChange(e.target.value, v => void submitEnroll(v))}
              className={`${inputCls} text-center tracking-[0.3em] font-mono`}
            />
            <button type="submit" disabled={loading || code.length < 6} className={primaryBtn}>
              {loading ? 'Đang xác thực…' : 'Kích hoạt'}
            </button>
          </form>
        )}

        {step === 'recovery' && (
          <RecoveryCodesView codes={recoveryCodes} onDone={() => { if (pendingMe) void finish(pendingMe); }} />
        )}
      </div>
    </div>
  );
}

export default function AdminLoginPage() {
  return (
    <Suspense fallback={null}>
      <LoginContent />
    </Suspense>
  );
}
