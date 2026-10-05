'use client';

import { Suspense, useCallback, useEffect, useState } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import { ArrowDown, ArrowUp, Download, Plus, Search, Users as UsersIcon, X } from 'lucide-react';
import { adminErrorText, downloadAdminFile } from '@/lib/adminApi';
import { adminUsersApi, type UserListItem, type UserListParams, type UserProvider, type UserStatus } from '@/lib/adminUsers';
import { AdminPagination } from '@/components/admin/AdminPagination';
import { ProviderBadge, UserStatusBadge } from '@/components/admin/users/UserBadges';

const STATUS_LABEL: Record<UserStatus | '', string> = {
  '': 'Mọi trạng thái', active: 'Hoạt động', locked: 'Bị khoá', unverified: 'Chưa xác thực', deleted: 'Đã xoá',
};
const PROVIDER_LABEL: Record<UserProvider | '', string> = { '': 'Mọi nguồn', email: 'Email', google: 'Google', facebook: 'Facebook' };
type SortKey = 'email' | 'createdAt' | 'lastLoginAt';

const fmt = (iso: string | null) => (iso ? new Date(iso).toLocaleString('vi-VN') : '—');

function SortTh({ k, label, sort, dir, onToggle }: { k: SortKey; label: string; sort: SortKey; dir: 'asc' | 'desc'; onToggle: (k: SortKey) => void }) {
  return (
    <th className="px-3 py-2 font-medium" aria-sort={sort === k ? (dir === 'asc' ? 'ascending' : 'descending') : 'none'}>
      <button type="button" onClick={() => onToggle(k)} className="inline-flex items-center gap-1 hover:text-muc">
        {label}{sort === k && (dir === 'asc' ? <ArrowUp size={12} aria-hidden="true" /> : <ArrowDown size={12} aria-hidden="true" />)}
      </button>
    </th>
  );
}

function CreateUserDialog({ onClose, onCreated }: { onClose: () => void; onCreated: (id: string) => void }) {
  const [email, setEmail] = useState('');
  const [fullName, setFullName] = useState('');
  const [sendInvite, setSendInvite] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  useEffect(() => {
    const k = (e: KeyboardEvent) => { if (e.key === 'Escape') onClose(); };
    window.addEventListener('keydown', k);
    return () => window.removeEventListener('keydown', k);
  }, [onClose]);
  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    try { const r = await adminUsersApi.create({ email: email.trim(), fullName: fullName.trim() || undefined, sendInvite }); onCreated(r.id); }
    catch (err) { setError(adminErrorText(err)); setBusy(false); }
  };
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4" role="dialog" aria-modal="true" aria-labelledby="create-user-title">
      <form onSubmit={submit} className="w-full max-w-md rounded-2xl bg-white shadow-2xl">
        <header className="flex items-center justify-between border-b border-stone-200 px-5 py-3">
          <h2 id="create-user-title" className="text-base font-semibold text-muc">Tạo người dùng</h2>
          <button type="button" onClick={onClose} aria-label="Đóng" className="text-chu-phu hover:text-muc"><X size={18} /></button>
        </header>
        <div className="space-y-3 px-5 py-4 text-sm">
          <label className="block"><span className="mb-1 block text-xs font-medium text-muc">Email *</span>
            <input type="email" required autoFocus value={email} onChange={e => setEmail(e.target.value)} className="h-9 w-full rounded-md border border-stone-300 px-2" /></label>
          <label className="block"><span className="mb-1 block text-xs font-medium text-muc">Họ tên</span>
            <input value={fullName} onChange={e => setFullName(e.target.value)} className="h-9 w-full rounded-md border border-stone-300 px-2" /></label>
          <label className="flex items-center gap-2"><input type="checkbox" checked={sendInvite} onChange={e => setSendInvite(e.target.checked)} /> Gửi email mời đặt mật khẩu</label>
          {error && <p role="alert" className="text-sm text-red-700">{error}</p>}
        </div>
        <footer className="flex justify-end gap-2 border-t border-stone-200 px-5 py-3">
          <button type="button" onClick={onClose} className="rounded-md border border-stone-300 px-4 py-1.5 text-sm hover:bg-stone-50">Huỷ</button>
          <button type="submit" disabled={busy || !email.trim()} className="rounded-md bg-hong-sen px-4 py-1.5 text-sm font-semibold text-white disabled:opacity-60">Tạo</button>
        </footer>
      </form>
    </div>
  );
}

function PageInner() {
  const router = useRouter();
  const params = useSearchParams();
  const get = (k: string) => params.get(k) ?? '';
  const [searchInput, setSearchInput] = useState(get('search'));
  const [search, setSearch] = useState(get('search'));
  const [status, setStatus] = useState(get('status') as UserStatus | '');
  const [provider, setProvider] = useState(get('provider') as UserProvider | '');
  const [hasDoll, setHasDoll] = useState(get('hasDoll'));
  const [from, setFrom] = useState(get('from'));
  const [to, setTo] = useState(get('to'));
  const [sort, setSort] = useState<SortKey>((get('sort') as SortKey) || 'createdAt');
  const [dir, setDir] = useState<'asc' | 'desc'>(get('dir') === 'asc' ? 'asc' : 'desc');
  const [page, setPage] = useState(Number(get('page')) || 1);
  const [pageSize, setPageSize] = useState(20);
  const [items, setItems] = useState<UserListItem[]>([]);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [creating, setCreating] = useState(false);

  useEffect(() => {
    const id = window.setTimeout(() => { setSearch(searchInput.trim()); }, 300);
    return () => window.clearTimeout(id);
  }, [searchInput]);

  const query: UserListParams = {
    search: search || undefined, status: status || undefined, provider: provider || undefined,
    hasDoll: hasDoll === '' ? undefined : hasDoll === 'true', from: from || undefined, to: to || undefined,
    sort, dir, page, pageSize,
  };
  const qsKey = JSON.stringify(query);

  // Đồng bộ bộ lọc vào URL — F5 / chia sẻ link giữ nguyên.
  useEffect(() => {
    const q = JSON.parse(qsKey) as UserListParams;
    const sp = new URLSearchParams();
    for (const [k, v] of Object.entries(q)) {
      if (v === undefined || (k === 'pageSize') || (k === 'page' && v === 1) || (k === 'sort' && v === 'createdAt') || (k === 'dir' && v === 'desc')) continue;
      sp.set(k, String(v));
    }
    const qs = sp.toString();
    router.replace(qs ? `/admin/users?${qs}` : '/admin/users', { scroll: false });
  }, [qsKey, router]);

  const load = useCallback(async () => {
    setLoading(true);
    try { const r = await adminUsersApi.list(JSON.parse(qsKey)); setItems(r.items); setTotal(r.total); setError(''); }
    catch (err) { setError(adminErrorText(err)); } finally { setLoading(false); }
  }, [qsKey]);
  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải danh sách khi bộ lọc đổi
  useEffect(() => { void load(); }, [load]);

  // Đổi bộ lọc ⇒ về trang 1.
  const f = <T,>(set: (v: T) => void) => (v: T) => { set(v); setPage(1); };
  const clear = () => { setSearchInput(''); setSearch(''); setStatus(''); setProvider(''); setHasDoll(''); setFrom(''); setTo(''); setPage(1); };
  const toggleSort = (k: SortKey) => {
    if (sort === k) setDir(d => (d === 'asc' ? 'desc' : 'asc')); else { setSort(k); setDir(k === 'email' ? 'asc' : 'desc'); }
    setPage(1);
  };
  const exportCsv = () => downloadAdminFile(adminUsersApi.exportPath(query), 'users.csv').catch(e => setError(adminErrorText(e)));

  const sel = 'h-9 rounded-md border border-stone-300 px-2 text-sm';

  return (
    <div className="space-y-4">
      <header className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="flex items-center gap-2 text-2xl font-bold text-muc"><UsersIcon size={24} aria-hidden="true" /> Người dùng</h1>
        <div className="flex gap-2">
          <button type="button" onClick={() => void exportCsv()} className="inline-flex items-center gap-1 rounded-md border border-stone-300 bg-white px-3 py-1.5 text-sm hover:bg-stone-50"><Download size={14} aria-hidden="true" /> Xuất CSV</button>
          <button type="button" onClick={() => setCreating(true)} className="inline-flex items-center gap-1 rounded-md bg-hong-sen px-3 py-1.5 text-sm font-semibold text-white"><Plus size={14} aria-hidden="true" /> Tạo người dùng</button>
        </div>
      </header>

      <div className="flex flex-wrap items-center gap-2 text-sm">
        <div className="relative">
          <Search size={14} className="absolute left-2.5 top-1/2 -translate-y-1/2 text-gray-400" aria-hidden="true" />
          <input aria-label="Tìm người dùng" value={searchInput} onChange={e => { setSearchInput(e.target.value); setPage(1); }} placeholder="Email hoặc họ tên…"
            className="h-9 w-60 rounded-md border border-stone-300 pl-7 pr-2 focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-300" />
        </div>
        <select aria-label="Trạng thái" value={status} onChange={e => f(setStatus)(e.target.value as UserStatus | '')} className={sel}>
          {(Object.keys(STATUS_LABEL) as (UserStatus | '')[]).map(s => <option key={s} value={s}>{STATUS_LABEL[s]}</option>)}
        </select>
        <select aria-label="Nguồn" value={provider} onChange={e => f(setProvider)(e.target.value as UserProvider | '')} className={sel}>
          {(Object.keys(PROVIDER_LABEL) as (UserProvider | '')[]).map(s => <option key={s} value={s}>{PROVIDER_LABEL[s]}</option>)}
        </select>
        <select aria-label="Có búp bê" value={hasDoll} onChange={e => f(setHasDoll)(e.target.value)} className={sel}>
          <option value="">Búp bê: tất cả</option><option value="true">Có búp bê</option><option value="false">Chưa có búp bê</option>
        </select>
        <label className="text-xs text-chu-phu">Từ <input type="date" value={from} max={to || undefined} onChange={e => f(setFrom)(e.target.value)} className={sel + ' ml-1'} /></label>
        <label className="text-xs text-chu-phu">Đến <input type="date" value={to} min={from || undefined} onChange={e => f(setTo)(e.target.value)} className={sel + ' ml-1'} /></label>
        <button type="button" onClick={clear} className="text-xs text-blue-700 hover:underline">Xoá lọc</button>
      </div>

      {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>}

      <div className="overflow-x-auto rounded-xl border border-stone-200 bg-white shadow-sm">
        <table className="w-full text-sm">
          <thead className="border-b border-stone-200 bg-stone-50 text-left text-chu-phu">
            <tr>
              <SortTh k="email" sort={sort} dir={dir} onToggle={toggleSort} label="Email" />
              <th className="px-3 py-2 font-medium">Nguồn</th>
              <th className="px-3 py-2 font-medium">Xác thực</th>
              <th className="px-3 py-2 font-medium">Trạng thái</th>
              <th className="px-3 py-2 font-medium">Búp bê</th>
              <SortTh k="createdAt" sort={sort} dir={dir} onToggle={toggleSort} label="Đăng ký" />
              <SortTh k="lastLoginAt" sort={sort} dir={dir} onToggle={toggleSort} label="Đăng nhập gần nhất" />
            </tr>
          </thead>
          <tbody>
            {loading ? <tr><td colSpan={7} className="px-3 py-6 text-center text-chu-phu">Đang tải…</td></tr>
              : items.length === 0 ? <tr><td colSpan={7} className="px-3 py-6 text-center text-chu-phu">Không có người dùng nào khớp bộ lọc.</td></tr>
              : items.map(u => (
                <tr key={u.id} tabIndex={0} onClick={() => router.push(`/admin/users/detail?id=${u.id}`)} onKeyDown={e => { if (e.key === 'Enter') router.push(`/admin/users/detail?id=${u.id}`); }}
                  className="cursor-pointer border-b border-stone-100 last:border-0 hover:bg-stone-50 focus:bg-stone-50 focus:outline-none">
                  <td className="px-3 py-2 text-muc">{u.email}<br /><span className="text-xs text-chu-phu">{u.fullName ?? '—'}</span></td>
                  <td className="px-3 py-2"><ProviderBadge provider={u.provider} /></td>
                  <td className="px-3 py-2">{u.isEmailVerified ? <span aria-label="Đã xác thực">✓</span> : <span aria-label="Chưa xác thực" className="text-do-son">✗</span>}</td>
                  <td className="px-3 py-2"><UserStatusBadge user={u} /></td>
                  <td className="px-3 py-2 tabular-nums text-chu-phu">{u.dollCount}</td>
                  <td className="px-3 py-2 text-xs text-chu-phu">{fmt(u.createdAt)}</td>
                  <td className="px-3 py-2 text-xs text-chu-phu">{fmt(u.lastLoginAt)}</td>
                </tr>
              ))}
          </tbody>
        </table>
      </div>
      <AdminPagination page={page} pageSize={pageSize} total={total} onChange={(p, s) => { setPage(p); setPageSize(s); }}
        labels={{ showing: 'Trang ' + page + ' / ' + Math.max(1, Math.ceil(total / pageSize)) + ' · {total} người dùng' }} />

      {creating && <CreateUserDialog onClose={() => setCreating(false)} onCreated={id => router.push(`/admin/users/detail?id=${id}`)} />}
    </div>
  );
}

export default function AdminUsersPage() {
  return <Suspense fallback={<p className="text-chu-phu">Đang tải…</p>}><PageInner /></Suspense>;
}
