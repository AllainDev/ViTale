'use client';

import { Suspense, useCallback, useEffect, useState } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import { KeyRound, MonitorSmartphone, ShieldCheck } from 'lucide-react';
import { adminFetch, adminErrorText } from '@/lib/adminApi';
import { useStaff } from '@/context/StaffContext';
import RecoveryCodesView from '@/components/admin/RecoveryCodesView';
import { HOME_BY_ROLE } from '@/components/admin/adminNav';

interface StaffSession {
  id: string; createdAt: string; lastSeenAt: string; expiresAt: string;
  ip: string | null; userAgent: string | null; isCurrent: boolean;
}

const cardCls = 'bg-white rounded-lg border border-gray-200 shadow-sm p-6';
const inputCls = 'w-full h-10 rounded-md border border-gray-300 px-3 text-sm focus:outline-none focus:ring-2 focus:ring-hong-sen/40';
const btnCls = 'inline-flex items-center justify-center h-10 px-5 rounded-md bg-hong-sen text-white text-sm font-semibold disabled:opacity-60';

/** Rút gọn user agent thành "Trình duyệt · Hệ điều hành". */
function describeUserAgent(ua: string | null): string {
  if (!ua) return 'Không rõ thiết bị';
  const browser =
    /Edg\//.test(ua) ? 'Edge' :
    /OPR\/|Opera/.test(ua) ? 'Opera' :
    /Firefox\//.test(ua) ? 'Firefox' :
    /Chrome\//.test(ua) ? 'Chrome' :
    /Safari\//.test(ua) ? 'Safari' : 'Trình duyệt khác';
  const os =
    /Windows/.test(ua) ? 'Windows' :
    /Android/.test(ua) ? 'Android' :
    /iPhone|iPad|iOS/.test(ua) ? 'iOS' :
    /Mac OS X|Macintosh/.test(ua) ? 'macOS' :
    /Linux/.test(ua) ? 'Linux' : 'Hệ điều hành khác';
  return `${browser} · ${os}`;
}

function fmt(iso: string): string {
  const d = new Date(iso);
  return Number.isNaN(d.getTime()) ? '' : d.toLocaleString('vi-VN', { hour12: false });
}

function ChangePasswordCard({ onChanged }: { onChanged?: () => void }) {
  const { refresh } = useStaff();
  const [current, setCurrent] = useState('');
  const [next, setNext] = useState('');
  const [confirm, setConfirm] = useState('');
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');
  const [saving, setSaving] = useState(false);

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setSuccess('');
    if (next.length < 12) { setError('Mật khẩu mới phải từ 12 ký tự.'); return; }
    if (next !== confirm) { setError('Mật khẩu nhập lại không khớp.'); return; }
    setSaving(true);
    try {
      await adminFetch('/admin/auth/change-password', { method: 'POST', json: { currentPassword: current, newPassword: next } });
      setSuccess('Đã đổi mật khẩu.');
      setCurrent(''); setNext(''); setConfirm('');
      await refresh();
      onChanged?.();
    } catch (err) {
      setError(adminErrorText(err));
    } finally {
      setSaving(false);
    }
  };

  return (
    <section className={cardCls}>
      <h2 className="flex items-center gap-2 text-lg font-semibold text-gray-800 mb-4">
        <KeyRound className="w-5 h-5 text-hong-sen" aria-hidden="true" /> Đổi mật khẩu
      </h2>
      <form onSubmit={submit} className="space-y-3 max-w-md">
        <div>
          <label htmlFor="pw-current" className="block text-sm font-medium text-gray-700 mb-1">Mật khẩu hiện tại</label>
          <input id="pw-current" type="password" autoComplete="current-password" required value={current} onChange={e => setCurrent(e.target.value)} className={inputCls} />
        </div>
        <div>
          <label htmlFor="pw-new" className="block text-sm font-medium text-gray-700 mb-1">Mật khẩu mới (tối thiểu 12 ký tự)</label>
          <input id="pw-new" type="password" autoComplete="new-password" required value={next} onChange={e => setNext(e.target.value)} className={inputCls} />
        </div>
        <div>
          <label htmlFor="pw-confirm" className="block text-sm font-medium text-gray-700 mb-1">Nhập lại mật khẩu mới</label>
          <input id="pw-confirm" type="password" autoComplete="new-password" required value={confirm} onChange={e => setConfirm(e.target.value)} className={inputCls} />
        </div>
        {error && <p role="alert" className="rounded-md bg-red-50 border border-red-200 p-3 text-sm text-do-son">{error}</p>}
        {success && <p role="status" className="rounded-md bg-emerald-50 border border-emerald-200 p-3 text-sm text-emerald-800">{success}</p>}
        <button type="submit" disabled={saving} className={btnCls}>{saving ? 'Đang lưu…' : 'Đổi mật khẩu'}</button>
      </form>
    </section>
  );
}

function SessionsCard() {
  const [sessions, setSessions] = useState<StaffSession[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    try {
      setSessions(await adminFetch<StaffSession[]>('/admin/auth/sessions'));
      setError('');
    } catch (err) {
      setError(adminErrorText(err));
    } finally {
      setLoading(false);
    }
  }, []);

  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải danh sách phiên khi mount; setState xảy ra sau await
  useEffect(() => { void load(); }, [load]);

  const revoke = async (id: string) => {
    try {
      await adminFetch(`/admin/auth/sessions/${id}`, { method: 'DELETE' });
      await load();
    } catch (err) {
      setError(adminErrorText(err));
    }
  };

  return (
    <section className={cardCls}>
      <h2 className="flex items-center gap-2 text-lg font-semibold text-gray-800 mb-4">
        <MonitorSmartphone className="w-5 h-5 text-hong-sen" aria-hidden="true" /> Phiên đăng nhập
      </h2>
      {error && <p role="alert" className="mb-3 rounded-md bg-red-50 border border-red-200 p-3 text-sm text-do-son">{error}</p>}
      {loading ? (
        <p className="text-sm text-gray-500">Đang tải…</p>
      ) : (
        <div className="overflow-x-auto">
          <table className="w-full text-sm">
            <thead>
              <tr className="text-left text-gray-500 border-b border-gray-200">
                <th className="py-2 pr-4 font-medium">Thiết bị</th>
                <th className="py-2 pr-4 font-medium">IP</th>
                <th className="py-2 pr-4 font-medium">Đăng nhập lúc</th>
                <th className="py-2 pr-4 font-medium">Hoạt động lúc</th>
                <th className="py-2 font-medium"><span className="sr-only">Thao tác</span></th>
              </tr>
            </thead>
            <tbody>
              {sessions.map(s => (
                <tr key={s.id} className="border-b border-gray-100">
                  <td className="py-2 pr-4">
                    {describeUserAgent(s.userAgent)}
                    {s.isCurrent && <span className="ml-2 rounded-full bg-emerald-100 px-2 py-0.5 text-xs text-emerald-800">Phiên này</span>}
                  </td>
                  <td className="py-2 pr-4 font-mono text-xs">{s.ip ?? '—'}</td>
                  <td className="py-2 pr-4">{fmt(s.createdAt)}</td>
                  <td className="py-2 pr-4">{fmt(s.lastSeenAt)}</td>
                  <td className="py-2 text-right">
                    {!s.isCurrent && (
                      <button type="button" onClick={() => void revoke(s.id)} className="text-sm text-do-son hover:underline">
                        Đăng xuất phiên
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}

function RecoveryCard() {
  const [open, setOpen] = useState(false);
  const [code, setCode] = useState('');
  const [codes, setCodes] = useState<string[] | null>(null);
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setSaving(true);
    try {
      const res = await adminFetch<{ recoveryCodes: string[] }>('/admin/auth/recovery-codes', { method: 'POST', json: { code } });
      setCodes(res.recoveryCodes);
      setOpen(false);
      setCode('');
    } catch (err) {
      setError(adminErrorText(err));
    } finally {
      setSaving(false);
    }
  };

  return (
    <section className={cardCls}>
      <h2 className="flex items-center gap-2 text-lg font-semibold text-gray-800 mb-2">
        <ShieldCheck className="w-5 h-5 text-hong-sen" aria-hidden="true" /> Mã khôi phục 2FA
      </h2>
      <p className="text-sm text-gray-500 mb-4">Tạo bộ mã mới sẽ vô hiệu hoá toàn bộ mã cũ.</p>
      {codes ? (
        <div className="max-w-md"><RecoveryCodesView codes={codes} /></div>
      ) : open ? (
        <form onSubmit={submit} className="flex flex-wrap items-end gap-3">
          <div>
            <label htmlFor="rc-code" className="block text-sm font-medium text-gray-700 mb-1">Mã 6 số từ ứng dụng xác thực</label>
            <input
              id="rc-code"
              inputMode="numeric"
              autoComplete="one-time-code"
              maxLength={6}
              value={code}
              onChange={e => setCode(e.target.value.replace(/\D/g, '').slice(0, 6))}
              className={`${inputCls} w-40 font-mono tracking-[0.3em] text-center`}
            />
          </div>
          <button type="submit" disabled={saving || code.length !== 6} className={btnCls}>{saving ? 'Đang tạo…' : 'Tạo mã'}</button>
          <button type="button" onClick={() => { setOpen(false); setCode(''); setError(''); }} className="h-10 px-4 text-sm text-gray-600">Huỷ</button>
        </form>
      ) : (
        <button type="button" onClick={() => setOpen(true)} className={btnCls}>Tạo bộ mã mới</button>
      )}
      {error && <p role="alert" className="mt-3 rounded-md bg-red-50 border border-red-200 p-3 text-sm text-do-son">{error}</p>}
    </section>
  );
}

function AccountContent() {
  const params = useSearchParams();
  const router = useRouter();
  const { me } = useStaff();
  const force = params.get('force') === '1' || !!me?.mustChangePassword;

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold text-gray-800">Tài khoản của tôi</h1>
      {force && (
        <div className="rounded-lg border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900">
          Bạn cần đổi mật khẩu trước khi tiếp tục.
        </div>
      )}
      <ChangePasswordCard onChanged={force && me ? () => router.replace(HOME_BY_ROLE[me.role]) : undefined} />
      {!force && <SessionsCard />}
      {!force && <RecoveryCard />}
    </div>
  );
}

export default function AdminAccountPage() {
  return (
    <Suspense fallback={null}>
      <AccountContent />
    </Suspense>
  );
}
