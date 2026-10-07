'use client';

import { Suspense, useCallback, useEffect, useState } from 'react';
import { MoreHorizontal, Plus, ShieldCheck, X } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { adminUsersApi, type StaffListItem, type StaffSessionItem } from '@/lib/adminUsers';
import { useStaff } from '@/context/StaffContext';
import { ROLE_LABEL } from '@/components/admin/adminNav';
import ConfirmDialog from '@/components/admin/ConfirmDialog';
import Drawer from '@/components/admin/Drawer';
import OneTimeSecret from '@/components/admin/OneTimeSecret';
import { useAdminToast } from '@/components/admin/useAdminToast';
import { AdminPagination } from '@/components/admin/AdminPagination';

type Role = 'Admin' | 'Manager';
/** Menu thao tác dùng position:fixed để không bị bảng (overflow-x-auto) cắt; tự lật lên khi sát đáy màn hình. */
function placeMenu(d: HTMLDetailsElement) {
  if (!d.open) return;
  document.querySelectorAll<HTMLDetailsElement>('details[data-row-menu][open]').forEach(o => { if (o !== d) o.open = false; });
  const r = d.querySelector('summary')!.getBoundingClientRect();
  const m = d.querySelector<HTMLElement>('[data-menu]')!;
  const below = r.bottom + 4 + m.offsetHeight <= window.innerHeight;
  m.style.top = `${below ? r.bottom + 4 : Math.max(8, r.top - 4 - m.offsetHeight)}px`;
  m.style.left = `${Math.max(8, r.right - m.offsetWidth)}px`;
}
const closeMenus = () => document.querySelectorAll<HTMLDetailsElement>('details[data-row-menu][open]').forEach(d => { d.open = false; });

const fmt = (iso: string | null) => (iso ? new Date(iso).toLocaleString('vi-VN') : '—');
const FIRST_LOGIN_HINT = 'Gửi mật khẩu này cho nhân viên qua kênh riêng. Lần đăng nhập đầu sẽ bắt đổi mật khẩu và đăng ký 2FA. Đóng hộp thoại = không xem lại được.';

function Modal({ title, onClose, children }: { title: string; onClose: () => void; children: React.ReactNode }) {
  useEffect(() => {
    const k = (e: KeyboardEvent) => { if (e.key === 'Escape') onClose(); };
    window.addEventListener('keydown', k);
    return () => window.removeEventListener('keydown', k);
  }, [onClose]);
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4" role="dialog" aria-modal="true" aria-label={title}>
      <div className="w-full max-w-md rounded-2xl bg-white shadow-2xl">
        <header className="flex items-center justify-between border-b border-stone-200 px-5 py-3">
          <h2 className="text-base font-semibold text-muc">{title}</h2>
          <button type="button" onClick={onClose} aria-label="Đóng" className="text-chu-phu hover:text-muc"><X size={18} /></button>
        </header>
        {children}
      </div>
    </div>
  );
}

function StaffForm({ initial, isSelf, onClose, onSaved }: {
  initial: StaffListItem | null; isSelf: boolean; onClose: () => void;
  onSaved: (r: { temporaryPassword?: string; username: string }) => void;
}) {
  const [username, setUsername] = useState(initial?.username ?? '');
  const [displayName, setDisplayName] = useState(initial?.displayName ?? '');
  const [email, setEmail] = useState(initial?.email ?? '');
  const [role, setRole] = useState<Role>(initial?.role ?? 'Manager');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const field = 'h-9 w-full rounded-md border border-stone-300 px-2';

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    try {
      if (initial) {
        await adminUsersApi.updateStaff(initial.id, {
          displayName: displayName.trim(), email: email.trim(),
          ...(isSelf || role === initial.role ? {} : { role }),
        });
        onSaved({ username: initial.username });
      } else {
        const r = await adminUsersApi.createStaff({ username: username.trim().toLowerCase(), displayName: displayName.trim() || undefined, email: email.trim() || undefined, role });
        onSaved({ username: r.username, temporaryPassword: r.temporaryPassword });
      }
    } catch (err) { setError(adminErrorText(err)); setBusy(false); }
  };

  return (
    <form onSubmit={submit}>
      <div className="space-y-3 px-5 py-4 text-sm">
        <label className="block"><span className="mb-1 block text-xs font-medium text-muc">Tên đăng nhập *</span>
          <input required disabled={!!initial} autoFocus={!initial} value={username} onChange={e => setUsername(e.target.value)} pattern="[a-zA-Z0-9._\-]{3,32}"
            title="3–32 ký tự: chữ, số, dấu chấm, gạch dưới, gạch ngang" className={field} /></label>
        <label className="block"><span className="mb-1 block text-xs font-medium text-muc">Tên hiển thị</span>
          <input value={displayName} onChange={e => setDisplayName(e.target.value)} className={field} /></label>
        <label className="block"><span className="mb-1 block text-xs font-medium text-muc">Email</span>
          <input type="email" value={email} onChange={e => setEmail(e.target.value)} className={field} /></label>
        <label className="block"><span className="mb-1 block text-xs font-medium text-muc">Vai trò</span>
          <select value={role} disabled={isSelf} onChange={e => setRole(e.target.value as Role)} className={field}>
            <option value="Manager">{ROLE_LABEL.Manager}</option>
            <option value="Admin">{ROLE_LABEL.Admin}</option>
          </select>
          {isSelf && <span className="mt-1 block text-xs text-chu-phu">Không thể tự đổi vai trò của chính mình.</span>}
        </label>
        {error && <p role="alert" className="text-sm text-red-700">{error}</p>}
      </div>
      <footer className="flex justify-end gap-2 border-t border-stone-200 px-5 py-3">
        <button type="button" onClick={onClose} className="rounded-md border border-stone-300 px-4 py-1.5 text-sm hover:bg-stone-50">Huỷ</button>
        <button type="submit" disabled={busy} className="rounded-md bg-hong-sen px-4 py-1.5 text-sm font-semibold text-white disabled:opacity-60">{initial ? 'Lưu' : 'Tạo'}</button>
      </footer>
    </form>
  );
}

type Pending = { title: string; message: string; confirmLabel: string; danger?: boolean; run: () => Promise<unknown>; done: string; secretTitle?: string };

function PageInner() {
  const { me } = useStaff();
  const toast = useAdminToast();
  const [items, setItems] = useState<StaffListItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [form, setForm] = useState<{ staff: StaffListItem | null } | null>(null);
  const [secret, setSecret] = useState<{ title: string; value: string } | null>(null);
  const [pending, setPending] = useState<Pending | null>(null);
  const [sessionsOf, setSessionsOf] = useState<StaffListItem | null>(null);
  const [sessions, setSessions] = useState<StaffSessionItem[]>([]);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);

  // Đóng menu thao tác khi bấm ra ngoài, cuộn hoặc đổi kích thước cửa sổ.
  useEffect(() => {
    const down = (e: MouseEvent) => { if (!(e.target as Element).closest('details[data-row-menu]')) closeMenus(); };
    window.addEventListener('mousedown', down);
    window.addEventListener('scroll', closeMenus, true);
    window.addEventListener('resize', closeMenus);
    return () => { window.removeEventListener('mousedown', down); window.removeEventListener('scroll', closeMenus, true); window.removeEventListener('resize', closeMenus); };
  }, []);

  const load = useCallback(async () => {
    setLoading(true);
    try { const r = await adminUsersApi.listStaff(); setItems(r.items); setError(''); }
    catch (err) { setError(adminErrorText(err)); } finally { setLoading(false); }
  }, []);
  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải danh sách nhân viên khi mount
  useEffect(() => { void load(); }, [load]);

  const openSessions = async (s: StaffListItem) => {
    setSessionsOf(s); setSessions([]);
    try { setSessions((await adminUsersApi.staffSessions(s.id)).items); } catch (e) { toast.show(adminErrorText(e), false); }
  };

  const confirm = async () => {
    if (!pending) return;
    const p = pending;
    setPending(null);
    try {
      const r = await p.run() as { temporaryPassword?: string } | undefined;
      if (p.secretTitle && r?.temporaryPassword) setSecret({ title: p.secretTitle, value: r.temporaryPassword });
      else toast.show(p.done);
    } catch (e) { toast.show(adminErrorText(e), false); }
    await load();
  };

  const status = (s: StaffListItem) => !s.isActive
    ? <span className="text-stone-500">Đã tắt</span>
    : s.isLockedOut ? <span className="text-do-son">Đang bị khoá đăng nhập</span> : <span className="text-emerald-700">Hoạt động</span>;

  const item = 'block w-full px-4 py-2.5 text-left text-sm hover:bg-stone-100 focus:bg-stone-100 focus:outline-none';
  const pageItems = items.slice((page - 1) * pageSize, page * pageSize);

  return (
    <div className="space-y-4">
      {toast.node}
      <header className="flex items-center justify-between">
        <h1 className="flex items-center gap-2 text-2xl font-bold text-muc"><ShieldCheck size={24} aria-hidden="true" /> Nhân viên</h1>
        <button type="button" onClick={() => setForm({ staff: null })} className="inline-flex h-9 items-center gap-1.5 rounded-md bg-hong-sen px-3 text-sm font-semibold text-white hover:opacity-90">
          <Plus size={14} aria-hidden="true" /> Tạo nhân viên
        </button>
      </header>

      {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>}

      <div className="overflow-x-auto rounded-xl border border-stone-200 bg-white shadow-sm">
        <table className="w-full text-sm">
          <thead className="border-b border-stone-200 bg-stone-50 text-left text-chu-phu">
            <tr>
              <th className="px-3 py-2 font-medium">Nhân viên</th>
              <th className="px-3 py-2 font-medium">Vai trò</th>
              <th className="px-3 py-2 font-medium">Trạng thái</th>
              <th className="px-3 py-2 font-medium">2FA</th>
              <th className="px-3 py-2 font-medium">Phải đổi mật khẩu</th>
              <th className="px-3 py-2 font-medium">Đăng nhập gần nhất</th>
              <th className="px-3 py-2"><span className="sr-only">Thao tác</span></th>
            </tr>
          </thead>
          <tbody>
            {loading ? <tr><td colSpan={7} className="px-3 py-6 text-center text-chu-phu">Đang tải…</td></tr>
              : items.length === 0 ? <tr><td colSpan={7} className="px-3 py-6 text-center text-chu-phu">Chưa có nhân viên nào.</td></tr>
              : pageItems.map(s => {
                const self = me?.id === s.id;
                return (
                  <tr key={s.id} className="border-b border-stone-100 last:border-0">
                    <td className="px-3 py-2 text-muc">
                      {s.displayName}{self && <span className="ml-2 rounded bg-hong-phan/40 px-1.5 text-[10px] font-semibold text-hong-sen">Bạn</span>}<br />
                      <span className="text-xs text-chu-phu">@{s.username}</span>
                    </td>
                    <td className="px-3 py-2"><span className="rounded-full bg-stone-100 px-2 py-0.5 text-[11px] text-muc">{ROLE_LABEL[s.role] ?? s.role}</span></td>
                    <td className="px-3 py-2 text-xs">{status(s)}</td>
                    <td className="px-3 py-2 text-xs">{s.totpEnabled ? <span className="text-emerald-700">✓</span> : <span className="text-amber-700">Chưa đăng ký</span>}</td>
                    <td className="px-3 py-2 text-xs">{s.mustChangePassword ? 'Có' : '—'}</td>
                    <td className="px-3 py-2 text-xs text-chu-phu">{fmt(s.lastLoginAt)}</td>
                    <td className="px-3 py-2 text-right">
                      <details data-row-menu="" onToggle={e => placeMenu(e.currentTarget)} className="inline-block text-left [&[open]>summary]:bg-stone-200">
                        <summary aria-label={`Thao tác cho ${s.username}`} className="inline-flex h-9 w-9 cursor-pointer list-none items-center justify-center rounded-md border border-stone-200 hover:bg-stone-100 [&::-webkit-details-marker]:hidden">
                          <MoreHorizontal size={18} aria-hidden="true" />
                        </summary>
                        <div data-menu="" className="fixed z-50 w-56 overflow-hidden rounded-lg border border-stone-200 bg-white py-1 shadow-xl"
                          onClick={closeMenus}>
                          <button type="button" className={item} onClick={() => setForm({ staff: s })}>{self ? 'Sửa tên / email' : 'Sửa / đổi vai trò'}</button>
                          {!self && (
                            <button type="button" className={item} onClick={() => setPending({
                              title: s.isActive ? 'Tắt tài khoản' : 'Bật tài khoản', confirmLabel: s.isActive ? 'Tắt' : 'Bật', danger: s.isActive,
                              message: s.isActive ? `${s.username} sẽ bị đăng xuất và không đăng nhập được.` : `Cho phép ${s.username} đăng nhập lại?`,
                              run: () => adminUsersApi.updateStaff(s.id, { isActive: !s.isActive }), done: s.isActive ? 'Đã tắt tài khoản.' : 'Đã bật tài khoản.' })}>
                              {s.isActive ? 'Tắt tài khoản' : 'Bật tài khoản'}</button>
                          )}
                          {!self && (
                            <button type="button" className={item} onClick={() => setPending({
                              title: 'Đặt lại mật khẩu', confirmLabel: 'Đặt lại', danger: true, secretTitle: `Mật khẩu tạm của ${s.username}`,
                              message: 'Tạo mật khẩu tạm mới, đăng xuất mọi phiên; lần đăng nhập sau bắt đổi mật khẩu.',
                              run: () => adminUsersApi.resetStaffPassword(s.id), done: 'Đã đặt lại mật khẩu.' })}>Đặt lại mật khẩu</button>
                          )}
                          {!self && (
                            <button type="button" className={item} onClick={() => setPending({
                              title: 'Đặt lại 2FA', confirmLabel: 'Đặt lại 2FA', danger: true,
                              message: 'Xoá ứng dụng xác thực + mã khôi phục, đăng xuất mọi phiên; lần đăng nhập sau phải quét lại mã QR.',
                              run: () => adminUsersApi.resetStaffTotp(s.id), done: 'Đã đặt lại 2FA.' })}>Đặt lại 2FA</button>
                          )}
                          {s.isLockedOut && (
                            <button type="button" className={item} onClick={() => setPending({
                              title: 'Mở khoá đăng nhập', confirmLabel: 'Mở khoá', message: `Xoá khoá đăng nhập tạm thời của ${s.username}?`,
                              run: () => adminUsersApi.unlockStaff(s.id), done: 'Đã mở khoá đăng nhập.' })}>Mở khoá đăng nhập</button>
                          )}
                          <button type="button" className={item} onClick={() => void openSessions(s)}>Phiên đăng nhập</button>
                        </div>
                      </details>
                    </td>
                  </tr>
                );
              })}
          </tbody>
        </table>
      </div>
      {items.length > 0 && (
        <AdminPagination page={page} pageSize={pageSize} total={items.length} onChange={(p, sz) => { setPage(p); setPageSize(sz); }} />
      )}

      {form && (
        <Modal title={form.staff ? `Sửa ${form.staff.username}` : 'Tạo nhân viên'} onClose={() => setForm(null)}>
          <StaffForm initial={form.staff} isSelf={!!form.staff && form.staff.id === me?.id} onClose={() => setForm(null)}
            onSaved={r => {
              setForm(null);
              if (r.temporaryPassword) setSecret({ title: `Mật khẩu tạm của ${r.username}`, value: r.temporaryPassword });
              else toast.show('Đã lưu.');
              void load();
            }} />
        </Modal>
      )}

      {secret && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4" role="dialog" aria-modal="true" aria-label={secret.title}>
          <div className="w-full max-w-md"><OneTimeSecret title={secret.title} secret={secret.value} hint={FIRST_LOGIN_HINT} onClose={() => setSecret(null)} /></div>
        </div>
      )}

      <ConfirmDialog open={!!pending} title={pending?.title ?? ''} message={pending?.message ?? ''} confirmLabel={pending?.confirmLabel}
        danger={pending?.danger} onCancel={() => setPending(null)} onConfirm={() => void confirm()} />

      <Drawer open={!!sessionsOf} title={sessionsOf ? `Phiên đăng nhập — ${sessionsOf.username}` : ''} onClose={() => setSessionsOf(null)}>
        {sessions.length === 0 ? <p className="text-chu-phu">Không có phiên nào đang hoạt động.</p> : (
          <ul className="divide-y divide-stone-100">
            {sessions.map(x => (
              <li key={x.id} className="py-2">
                <div className="text-muc">{x.ip ?? '—'} · <span className="text-xs text-chu-phu">hoạt động {fmt(x.lastSeenAt)}</span></div>
                <div className="truncate text-xs text-chu-phu" title={x.userAgent ?? ''}>{x.userAgent ?? '—'}</div>
                <div className="text-[11px] text-chu-phu">Bắt đầu {fmt(x.createdAt)} · hết hạn {fmt(x.expiresAt)}</div>
              </li>
            ))}
          </ul>
        )}
        {sessionsOf && sessionsOf.id !== me?.id && sessions.length > 0 && (
          <button type="button" className="mt-4 rounded-md border border-red-300 bg-red-50 px-3 py-1.5 text-sm text-red-700 hover:bg-red-100"
            onClick={async () => {
              try { await adminUsersApi.revokeStaffSessions(sessionsOf.id); toast.show('Đã đăng xuất tất cả phiên.'); await openSessions(sessionsOf); }
              catch (e) { toast.show(adminErrorText(e), false); }
            }}>Đăng xuất tất cả</button>
        )}
      </Drawer>
    </div>
  );
}

export default function AdminStaffPage() {
  return <Suspense fallback={<p className="text-chu-phu">Đang tải…</p>}><PageInner /></Suspense>;
}
