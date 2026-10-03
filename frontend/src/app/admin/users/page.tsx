'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';
import Link from 'next/link';
import { useRouter, useSearchParams } from 'next/navigation';
import { Suspense } from 'react';
import { Inbox, Search, Users as UsersIcon } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { adminUsersApi, type UserListItem, type UserStatus } from '@/lib/adminUsers';

const STATUS_LABEL: Record<UserStatus | 'all', string> = {
  all: 'Tất cả', active: 'Hoạt động', locked: 'Bị khoá', unverified: 'Chưa xác thực', deleted: 'Đã xoá',
};

function PageInner() {
  const router = useRouter();
  const params = useSearchParams();
  const [items, setItems] = useState<UserListItem[]>([]);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [search, setSearch] = useState(params.get('search') ?? '');
  const [searchInput, setSearchInput] = useState(params.get('search') ?? '');
  const [status, setStatus] = useState<UserStatus | 'all'>((params.get('status') as UserStatus | null) ?? 'all');

  // debounce 300 ms cho search input → URL.
  useEffect(() => {
    const id = window.setTimeout(() => setSearch(searchInput.trim()), 300);
    return () => window.clearTimeout(id);
  }, [searchInput]);

  // Ghi các filter vào URL (giữ được qua F5).
  useEffect(() => {
    const next = new URLSearchParams();
    if (search) next.set('search', search);
    if (status !== 'all') next.set('status', status);
    const qs = next.toString();
    router.replace(qs ? `/admin/users?${qs}` : '/admin/users', { scroll: false });
  }, [search, status, router]);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const res = await adminUsersApi.list({ search: search || undefined, status: status === 'all' ? undefined : status });
      setItems(res.items); setTotal(res.total); setError('');
    } catch (err) { setError(adminErrorText(err)); } finally { setLoading(false); }
  }, [search, status]);
  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải danh sách người dùng khi mount / khi bộ lọc đổi
  useEffect(() => { void load(); }, [load]);

  const totalPages = useMemo(() => Math.max(1, Math.ceil(total / 20)), [total]);

  const statusBadge = (u: UserListItem) => {
    if (u.isDeleted) return <span className="rounded-full bg-stone-100 px-2 py-0.5 text-[11px] text-stone-600">Đã xoá</span>;
    if (u.isLocked) return <span className="rounded-full bg-do-son/10 px-2 py-0.5 text-[11px] text-do-son">Bị khoá</span>;
    return <span className="rounded-full bg-emerald-100 px-2 py-0.5 text-[11px] text-emerald-700">Hoạt động</span>;
  };

  return (
    <div className="space-y-4">
      <header className="flex items-center justify-between">
        <h1 className="flex items-center gap-2 text-2xl font-bold text-muc"><UsersIcon size={24} aria-hidden="true" /> Người dùng</h1>
        <div className="text-xs text-chu-phu">Tổng: {total}</div>
      </header>

      <div className="flex flex-wrap items-center gap-2 text-sm">
        <div className="relative">
          <Search size={14} className="absolute left-2.5 top-1/2 -translate-y-1/2 text-gray-400" aria-hidden="true" />
          <input aria-label="Tìm người dùng" value={searchInput} onChange={e => setSearchInput(e.target.value)}
            placeholder="Email hoặc họ tên…"
            className="h-9 w-64 rounded-md border border-stone-300 pl-7 pr-2 focus:border-blue-500 focus:ring-1 focus:ring-blue-300 focus:outline-none" />
        </div>
        <select value={status} onChange={e => setStatus(e.target.value as UserStatus | 'all')}
          className="h-9 rounded-md border border-stone-300 px-2 text-sm">
          {(Object.keys(STATUS_LABEL) as (UserStatus | 'all')[]).map(s => <option key={s} value={s}>{STATUS_LABEL[s]}</option>)}
        </select>
      </div>

      {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>}

      <div className="overflow-x-auto rounded-xl border border-stone-200 bg-white shadow-sm">
        <table className="w-full text-sm">
          <thead className="border-b border-stone-200 bg-stone-50 text-left text-chu-phu">
            <tr>
              <th className="px-3 py-2 font-medium">Email</th>
              <th className="px-3 py-2 font-medium">Nguồn</th>
              <th className="px-3 py-2 font-medium">Xác thực</th>
              <th className="px-3 py-2 font-medium">Trạng thái</th>
              <th className="px-3 py-2 font-medium">Búp bê</th>
              <th className="px-3 py-2 font-medium">Đăng ký</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr><td colSpan={6} className="px-3 py-6 text-center text-chu-phu">Đang tải…</td></tr>
            ) : items.length === 0 ? (
              <tr><td colSpan={6} className="px-3 py-6 text-center text-chu-phu">Chưa có người dùng nào.</td></tr>
            ) : items.map(u => (
              <tr key={u.id} onClick={() => router.push(`/admin/users/${u.id}`)} className="border-b border-stone-100 last:border-0 hover:bg-stone-50 cursor-pointer">
                <td className="px-3 py-2 text-muc">{u.email}<br /><span className="text-xs text-chu-phu">{u.fullName ?? '—'}</span></td>
                <td className="px-3 py-2 text-chu-phu">{u.provider ?? 'email'}</td>
                <td className="px-3 py-2">{u.isEmailVerified ? '✓' : '✗'}</td>
                <td className="px-3 py-2">{statusBadge(u)}</td>
                <td className="px-3 py-2 text-chu-phu">{u.dollCount}</td>
                <td className="px-3 py-2 text-xs text-chu-phu">{new Date(u.createdAt).toLocaleString('vi-VN')}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <div className="text-right text-xs text-chu-phu">Trang 1 / {totalPages} · {total} người dùng</div>
      <p className="text-xs text-chu-phu">Tip: xem chi tiết + khoá / xoá mềm / thu hồi phiên / gỡ búp bê ở <Link href="/admin/users/[id]" className="text-blue-700 hover:underline">trang chi tiết</Link>.</p>
    </div>
  );
}

export default function AdminUsersPage() {
  return (
    <Suspense fallback={<p className="text-chu-phu">Đang tải…</p>}>
      <PageInner />
    </Suspense>
  );
}