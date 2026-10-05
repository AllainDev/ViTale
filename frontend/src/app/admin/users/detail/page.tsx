'use client';

import { Suspense, useCallback, useEffect, useState } from 'react';
import Link from 'next/link';
import { useSearchParams } from 'next/navigation';
import { ArrowLeft } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { adminUsersApi, type UserDetail } from '@/lib/adminUsers';
import ConfirmDialog from '@/components/admin/ConfirmDialog';
import { useAdminToast } from '@/components/admin/useAdminToast';
import { ProviderBadge, UserStatusBadge, VerifiedBadge } from '@/components/admin/users/UserBadges';
import { REQUEST_STATUS_LABEL, REQUEST_TYPE_LABEL } from '@/components/admin/requests/requestLabels';

const fmt = (iso: string | null) => (iso ? new Date(iso).toLocaleString('vi-VN') : '—');

type Pending = {
  title: string; message: string; confirmLabel: string; danger?: boolean;
  reasonLabel?: string; requireReason?: boolean; requireText?: string;
  run: (reason: string) => Promise<unknown>; done: string;
};

function UserDetailView() {
  const id = useSearchParams().get('id') ?? '';
  const [user, setUser] = useState<UserDetail | null>(null);
  const [error, setError] = useState('');
  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [saving, setSaving] = useState(false);
  const [pending, setPending] = useState<Pending | null>(null);
  const toast = useAdminToast();

  const load = useCallback(async () => {
    try {
      const u = await adminUsersApi.detail(id);
      setUser(u); setFullName(u.fullName ?? ''); setEmail(u.email); setError('');
    } catch (e) { setError(adminErrorText(e)); }
  }, [id]);
  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải chi tiết khi mở trang
  useEffect(() => { void load(); }, [load]);

  const confirm = async (reason: string) => {
    if (!pending) return;
    const p = pending;
    setPending(null);
    try { await p.run(reason); toast.show(p.done); } catch (e) { toast.show(adminErrorText(e), false); }
    await load();
  };

  const save = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!user) return;
    const body: { fullName?: string; email?: string } = {};
    if (fullName.trim() !== (user.fullName ?? '')) body.fullName = fullName.trim();
    if (email.trim().toLowerCase() !== user.email) body.email = email.trim();
    if (!body.fullName && body.fullName !== '' && !body.email) return;
    setSaving(true);
    try { await adminUsersApi.update(id, body); toast.show(body.email ? 'Đã lưu — đã gửi email xác thực tới địa chỉ mới.' : 'Đã lưu.'); }
    catch (err) { toast.show(adminErrorText(err), false); }
    setSaving(false);
    await load();
  };

  if (error && !user) return <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>;
  if (!user) return <p className="text-chu-phu">Đang tải…</p>;

  const anonymized = !!user.anonymizedAt;
  const btn = 'rounded-md border px-3 py-1.5 text-xs font-medium disabled:opacity-50';
  const safe = `${btn} border-stone-300 bg-white hover:bg-stone-50`;
  const warn = `${btn} border-amber-300 bg-amber-50 text-amber-900 hover:bg-amber-100`;
  const danger = `${btn} border-red-300 bg-red-50 text-red-700 hover:bg-red-100`;
  const card = 'rounded-xl border border-stone-200 bg-white p-4 shadow-sm';

  return (
    <div className="space-y-4">
      {toast.node}
      <Link href="/admin/users" className="inline-flex items-center gap-1 text-xs text-blue-700 hover:underline"><ArrowLeft size={12} aria-hidden="true" /> Danh sách người dùng</Link>

      <header className="space-y-2">
        <h1 className="text-2xl font-bold text-muc">{user.email}</h1>
        <p className="text-sm text-chu-phu">{user.fullName ?? '—'}</p>
        <div className="flex flex-wrap gap-1.5">
          <ProviderBadge provider={user.provider} />
          <VerifiedBadge verified={user.isEmailVerified} />
          <UserStatusBadge user={user} />
          {anonymized && <span className="rounded-full bg-stone-800 px-2 py-0.5 text-[11px] text-white">Đã ẩn danh</span>}
        </div>
        {user.isLocked && !user.isDeleted && (
          <p className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-700">Bị khoá: {user.lockReason ?? '(không ghi lý do)'}</p>
        )}
      </header>

      {!anonymized && (
        <section aria-label="Hành động" className={`${card} space-y-2`}>
          <div className="flex flex-wrap items-center gap-2">
            <span className="w-20 text-xs font-medium text-chu-phu">An toàn</span>
            <button type="button" className={safe} disabled={user.isEmailVerified} onClick={() => setPending({
              title: 'Xác thực email hộ', message: `Đánh dấu ${user.email} là đã xác thực?`, confirmLabel: 'Xác thực',
              run: () => adminUsersApi.verifyEmail(id), done: 'Đã xác thực email.' })}>Xác thực email</button>
            <button type="button" className={safe} disabled={user.isEmailVerified} onClick={() => setPending({
              title: 'Gửi lại email xác thực', message: `Gửi lại email xác thực tới ${user.email}?`, confirmLabel: 'Gửi',
              run: () => adminUsersApi.resendVerification(id), done: 'Đã gửi email xác thực.' })}>Gửi lại email xác thực</button>
            <button type="button" className={safe} onClick={() => setPending({
              title: 'Gửi email đặt lại mật khẩu', message: `Gửi link đặt lại mật khẩu tới ${user.email}?`, confirmLabel: 'Gửi',
              run: () => adminUsersApi.sendReset(id), done: 'Đã gửi email đặt lại mật khẩu.' })}>Gửi email đặt lại mật khẩu</button>
            <button type="button" className={safe} onClick={() => setPending({
              title: 'Đăng xuất mọi thiết bị', message: 'Thu hồi mọi phiên đăng nhập của người dùng này?', confirmLabel: 'Đăng xuất tất cả',
              run: () => adminUsersApi.revokeSessions(id), done: 'Đã đăng xuất mọi thiết bị.' })}>Đăng xuất mọi thiết bị</button>
          </div>
          {!user.isDeleted && (
            <div className="flex flex-wrap items-center gap-2">
              <span className="w-20 text-xs font-medium text-chu-phu">Hạn chế</span>
              {user.isLocked
                ? <button type="button" className={warn} onClick={() => setPending({
                    title: 'Mở khoá tài khoản', message: 'Cho phép người dùng đăng nhập lại?', confirmLabel: 'Mở khoá',
                    run: () => adminUsersApi.unlock(id), done: 'Đã mở khoá.' })}>Mở khoá</button>
                : <button type="button" className={warn} onClick={() => setPending({
                    title: 'Khoá tài khoản', message: 'Người dùng sẽ bị đăng xuất và không đăng nhập được cho tới khi mở khoá.', confirmLabel: 'Khoá',
                    reasonLabel: 'Lý do khoá', requireReason: true, danger: true,
                    run: r => adminUsersApi.lock(id, r), done: 'Đã khoá tài khoản.' })}>Khoá</button>}
            </div>
          )}
          <div className="flex flex-wrap items-center gap-2">
            <span className="w-20 text-xs font-medium text-red-700">Nguy hiểm</span>
            {user.isDeleted
              ? <>
                  <button type="button" className={warn} onClick={() => setPending({
                    title: 'Khôi phục tài khoản', message: 'Khôi phục tài khoản đã xoá mềm?', confirmLabel: 'Khôi phục',
                    run: () => adminUsersApi.restore(id), done: 'Đã khôi phục.' })}>Khôi phục</button>
                  <button type="button" className={danger} onClick={() => setPending({
                    title: 'Ẩn danh vĩnh viễn', danger: true, confirmLabel: 'Ẩn danh vĩnh viễn', requireText: 'XOA VINH VIEN',
                    message: 'Xoá vĩnh viễn email, họ tên và thông tin cá nhân. Số liệu thống kê được giữ. KHÔNG thể hoàn tác.',
                    run: () => adminUsersApi.anonymize(id), done: 'Đã ẩn danh tài khoản.' })}>Ẩn danh vĩnh viễn</button>
                </>
              : <button type="button" className={danger} onClick={() => setPending({
                  title: 'Xoá tài khoản (mềm)', danger: true, confirmLabel: 'Xoá',
                  message: 'Tài khoản bị khoá và ẩn khỏi danh sách hoạt động. Có thể khôi phục sau.',
                  run: () => adminUsersApi.delete(id), done: 'Đã xoá mềm tài khoản.' })}>Xoá</button>}
          </div>
        </section>
      )}

      <div className="grid gap-4 lg:grid-cols-2">
        <div className="space-y-4">
          <form onSubmit={save} className={`${card} space-y-3 text-sm`}>
            <h2 className="text-base font-semibold text-muc">Thông tin</h2>
            <label className="block"><span className="mb-1 block text-xs font-medium text-chu-phu">Họ tên</span>
              <input value={fullName} disabled={anonymized} onChange={e => setFullName(e.target.value)} className="h-9 w-full rounded-md border border-stone-300 px-2" /></label>
            <label className="block"><span className="mb-1 block text-xs font-medium text-chu-phu">Email</span>
              <input type="email" value={email} disabled={anonymized} onChange={e => setEmail(e.target.value)} className="h-9 w-full rounded-md border border-stone-300 px-2" /></label>
            <p className="text-xs text-chu-phu">Đổi email ⇒ tài khoản về trạng thái chưa xác thực và nhận email xác thực mới.</p>
            <div className="flex justify-end">
              <button type="submit" disabled={saving || anonymized} className="rounded-md bg-hong-sen px-4 py-1.5 text-sm font-semibold text-white disabled:opacity-60">Lưu</button>
            </div>
          </form>
          <dl className={`${card} grid grid-cols-2 gap-3 text-sm`}>
            <div><dt className="text-xs text-chu-phu">Ngày đăng ký</dt><dd>{fmt(user.createdAt)}</dd></div>
            <div><dt className="text-xs text-chu-phu">Đăng nhập gần nhất</dt><dd>{fmt(user.lastLoginAt)}</dd></div>
            <div><dt className="text-xs text-chu-phu">Phiên còn hiệu lực</dt><dd className="tabular-nums">{user.activeSessionCount}</dd></div>
            {user.deletedAt && <div><dt className="text-xs text-chu-phu">Đã xoá lúc</dt><dd>{fmt(user.deletedAt)}</dd></div>}
          </dl>
        </div>

        <div className="space-y-4">
          <section className={card}>
            <h2 className="text-base mb-3 font-semibold text-muc">Hộ chiếu</h2>
            <dl className="grid grid-cols-4 gap-2 text-center text-sm">
              {([['XP', user.xp], ['Cấp', user.level], ['Tem', user.stampCount], ['Check-in', user.checkinCount]] as const).map(([k, v]) => (
                <div key={k} className="rounded-lg bg-stone-50 py-2"><dd className="text-lg font-bold tabular-nums text-muc">{v}</dd><dt className="text-xs text-chu-phu">{k}</dt></div>
              ))}
            </dl>
          </section>
          <section className={card}>
            <h2 className="text-base mb-3 font-semibold text-muc">Búp bê đã sở hữu</h2>
            {user.dolls.length === 0 ? <p className="text-sm text-chu-phu">Chưa có búp bê.</p> : (
              <table className="w-full text-sm">
                <thead className="text-left text-xs text-chu-phu"><tr><th className="py-1 font-medium">Tên</th><th className="py-1 font-medium">Mở khoá</th><th /></tr></thead>
                <tbody>
                  {user.dolls.map(d => (
                    <tr key={d.tokenId} className="border-t border-stone-100">
                      <td className="py-2 text-muc">{d.name}</td>
                      <td className="py-2 text-xs text-chu-phu">{fmt(d.claimedAt)}</td>
                      <td className="py-2 text-right">
                        <button type="button" className={danger} onClick={() => setPending({
                          title: `Gỡ búp bê ${d.name}`, danger: true, confirmLabel: 'Gỡ', reasonLabel: 'Lý do gỡ', requireReason: true,
                          message: 'Mã QR của búp bê sẽ bị thu hồi; người dùng mất quyền dùng búp bê này.',
                          run: r => adminUsersApi.detachDoll(id, d.tokenId, r), done: 'Đã gỡ búp bê.' })}>Gỡ</button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </section>
          <section className={card}>
            <h2 className="text-base mb-3 font-semibold text-muc">Phiếu yêu cầu gần đây</h2>
            {user.requests.length === 0 ? <p className="text-sm text-chu-phu">Chưa có phiếu.</p> : (
              <ul className="divide-y divide-stone-100 text-sm">
                {user.requests.map(r => (
                  <li key={r.id} className="flex items-center gap-2 py-2">
                    {r.type === 'AccountSupport'
                      ? <Link href={`/admin/requests?code=${encodeURIComponent(r.code)}`} className="font-mono text-xs text-blue-700 hover:underline">{r.code}</Link>
                      : <span className="font-mono text-xs">{r.code}</span>}
                    <span className="text-stone-700">{REQUEST_TYPE_LABEL[r.type] ?? r.type}</span>
                    <span className="ml-auto text-xs text-chu-phu">{REQUEST_STATUS_LABEL[r.status] ?? r.status} · {fmt(r.createdAt)}</span>
                  </li>
                ))}
              </ul>
            )}
          </section>
        </div>
      </div>

      <ConfirmDialog open={!!pending} title={pending?.title ?? ''} message={pending?.message ?? ''} confirmLabel={pending?.confirmLabel}
        danger={pending?.danger} reasonLabel={pending?.reasonLabel} requireReason={pending?.requireReason} requireText={pending?.requireText}
        onCancel={() => setPending(null)} onConfirm={r => void confirm(r)} />
    </div>
  );
}

export default function AdminUserDetailPage() {
  return (
    <Suspense fallback={<p className="text-gray-500">Đang tải…</p>}>
      <UserDetailView />
    </Suspense>
  );
}
