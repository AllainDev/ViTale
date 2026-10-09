'use client';

import { useCallback, useEffect, useState } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import { Suspense } from 'react';
import { adminFetch, adminErrorText } from '@/lib/adminApi';
import { AdminPagination } from '@/components/admin/AdminPagination';
import RequestDrawer from '@/components/admin/requests/RequestDrawer';
import { REQUEST_STATUS_LABEL, REQUEST_TYPE_LABEL, formatAgeHours, statusChipClass } from '@/components/admin/requests/requestLabels';
import { useStaff } from '@/context/StaffContext';

interface ListItem {
  id: string; code: string; type: string; status: string; name: string; email: string;
  productName?: string | null; quantity?: number | null;
  assigneeName?: string | null; createdAt: string; updatedAt: string; ageHours: number;
}

const STAFF_TYPES = ['Order', 'ProductQuestion', 'Other'];

function PageInner() {
  const { me } = useStaff();
  const router = useRouter();
  const params = useSearchParams();

  const types = me?.role === 'Admin' ? ['AccountSupport'] : STAFF_TYPES;
  const [type, setType] = useState(types[0]);
  const [status, setStatus] = useState('');
  const [assignee, setAssignee] = useState<'any' | 'me' | 'unassigned'>('any');
  const [search, setSearch] = useState('');
  const [searchInput, setSearchInput] = useState('');
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [page, setPage] = useState(1);
  const [items, setItems] = useState<ListItem[]>([]);
  const [total, setTotal] = useState(0);
  const [counts, setCounts] = useState<Record<string, number>>({});
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const [openId, setOpenId] = useState<string | null>(null);

  // ?id= / ?code= để mở drawer
  useEffect(() => {
    const id = params.get('id');
    const code = params.get('code');
    if (id) {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- mở drawer từ ?id= URL (đọc dữ liệu chỉ có ở trình duyệt sau khi mount)
      setOpenId(id);
      return;
    }
    if (code) {
      void adminFetch<{ items: ListItem[] }>(`/admin/requests?search=${encodeURIComponent(code)}&pageSize=5`)
        .then(r => { if (r.items[0]) setOpenId(r.items[0].id); });
    }
  }, [params]);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const qs = new URLSearchParams({ type, page: String(page), pageSize: '20' });
      if (status) qs.set('status', status);
      if (assignee !== 'any') qs.set('assignee', assignee);
      if (search) qs.set('search', search);
      if (from) qs.set('from', from);
      if (to) qs.set('to', to);
      const res = await adminFetch<{ items: ListItem[]; total: number; counts: Record<string, number> }>(`/admin/requests?${qs.toString()}`);
      setItems(res.items); setTotal(res.total); setCounts(res.counts); setError('');
    } catch (err) { setError(adminErrorText(err)); } finally { setLoading(false); }
  }, [type, status, assignee, search, from, to, page]);

  // Debounce 300 ms cho search
  useEffect(() => {
    const id = window.setTimeout(() => setSearch(searchInput.trim()), 300);
    return () => window.clearTimeout(id);
  }, [searchInput]);

  // Tự refresh 60 s khi tab đang hiện
  useEffect(() => {
    const tick = () => { if (document.visibilityState === 'visible') void load(); };
    const id = window.setInterval(tick, 60000);
    return () => window.clearInterval(id);
  }, [load]);

  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải danh sách khi đổi bộ lọc / tự làm mới mỗi 60 s
  useEffect(() => { void load(); }, [load]);

  const openDrawer = (id: string) => {
    setOpenId(id);
    const next = new URLSearchParams(params.toString()); next.set('id', id);
    router.replace(`/admin/requests?${next.toString()}`);
  };
  const closeDrawer = () => {
    setOpenId(null);
    router.replace('/admin/requests');
  };

  return (
    <div className="space-y-4">
      <header className="flex items-center justify-between">
        <h1 className="text-2xl font-bold text-muc">Phiếu yêu cầu</h1>
        <div className="text-xs text-chu-phu">Tổng: {total}</div>
      </header>

      {me?.role !== 'Admin' && (
        <div role="tablist" className="flex gap-2 border-b border-stone-200">
          {STAFF_TYPES.map(t => (
            <button key={t} role="tab" aria-selected={type === t}
              onClick={() => { setType(t); setPage(1); }}
              className={'border-b-2 px-4 py-2 text-sm font-medium ' + (type === t ? 'border-blue-600 text-blue-700' : 'border-transparent text-chu-phu hover:text-muc')}>
              {REQUEST_TYPE_LABEL[t]}
            </button>
          ))}
        </div>
      )}

      <div className="flex flex-wrap items-center gap-2 text-sm">
        <input aria-label="Tìm phiếu" value={searchInput} onChange={e => { setSearchInput(e.target.value); setPage(1); }}
          placeholder="Tìm mã, tên, email…"
          className="h-9 w-64 rounded-md border border-stone-300 px-2 focus:border-blue-500 focus:ring-1 focus:ring-blue-300 focus:outline-none" />
        <select value={assignee} onChange={e => { setAssignee(e.target.value as typeof assignee); setPage(1); }}
          className="h-9 rounded-md border border-stone-300 px-2 text-sm">
          <option value="any">Người xử lý: Tất cả</option>
          <option value="me">Của tôi</option>
          <option value="unassigned">Chưa ai nhận</option>
        </select>
        <label className="text-xs text-chu-phu">Từ <input type="date" aria-label="Từ ngày" value={from} max={to || undefined} onChange={e => { setFrom(e.target.value); setPage(1); }} className="ml-1 h-9 rounded-md border border-stone-300 px-2 text-sm" /></label>
        <label className="text-xs text-chu-phu">Đến <input type="date" aria-label="Đến ngày" value={to} min={from || undefined} onChange={e => { setTo(e.target.value); setPage(1); }} className="ml-1 h-9 rounded-md border border-stone-300 px-2 text-sm" /></label>
        <div className="flex flex-wrap gap-1.5">
          {(['all', ...Object.keys(counts).sort()]).map(s => (
            <button key={s} type="button"
              onClick={() => { setStatus(s === 'all' ? '' : s); setPage(1); }}
              className={'rounded-full px-2.5 py-1 text-[11px] font-medium ' +
                ((status === '' && s === 'all') || status === s
                  ? 'bg-hong-sen text-white'
                  : 'bg-stone-100 text-muc hover:bg-stone-200')}>
              {s === 'all' ? `Tất cả (${total})` : `${REQUEST_STATUS_LABEL[s] ?? s} (${counts[s] ?? 0})`}
            </button>
          ))}
        </div>
      </div>

      {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>}

      <div className="overflow-x-auto rounded-xl border border-stone-200 bg-white shadow-sm">
        <table className="w-full text-sm">
          <thead className="border-b border-stone-200 bg-stone-50 text-left text-chu-phu">
            <tr>
              <th className="px-3 py-2 font-medium">Mã</th>
              <th className="px-3 py-2 font-medium">Khách</th>
              <th className="px-3 py-2 font-medium">Nội dung</th>
              <th className="px-3 py-2 font-medium">Trạng thái</th>
              <th className="px-3 py-2 font-medium">Người xử lý</th>
              <th className="px-3 py-2 font-medium">Tuổi</th>
              <th className="px-3 py-2 font-medium">Tạo</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr><td colSpan={7} className="px-3 py-6 text-center text-chu-phu">Đang tải…</td></tr>
            ) : items.length === 0 ? (
              <tr><td colSpan={7} className="px-3 py-6 text-center text-chu-phu">Chưa có phiếu nào.</td></tr>
            ) : items.map(r => (
              <tr key={r.id} onClick={() => openDrawer(r.id)} className="cursor-pointer border-b border-stone-100 last:border-0 hover:bg-stone-50">
                <td className="px-3 py-2 font-mono text-xs text-muc">{r.code}</td>
                <td className="px-3 py-2 text-muc">{r.name}<br /><span className="text-xs text-chu-phu">{r.email}</span></td>
                <td className="px-3 py-2 text-chu-phu">
                  {r.type === 'Order'
                    ? `${r.quantity ?? '?'} × ${r.productName ?? '—'}`
                    : '—'}
                </td>
                <td className="px-3 py-2"><span className={`inline-flex rounded-full px-2 py-0.5 text-[11px] font-semibold ring-1 ${statusChipClass(r.status)}`}>{REQUEST_STATUS_LABEL[r.status] ?? r.status}</span></td>
                <td className="px-3 py-2 text-chu-phu">{r.assigneeName ?? '—'}</td>
                <td className={`px-3 py-2 text-xs ${r.status === 'New' && r.ageHours > 24 ? 'font-semibold text-do-son' : 'text-chu-phu'}`}>{formatAgeHours(r.ageHours)}</td>
                <td className="px-3 py-2 text-xs text-chu-phu">{new Date(r.createdAt).toLocaleString('vi-VN')}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {openId && me && (
        <RequestDrawer id={openId} currentStaffId={me.id} onClose={closeDrawer} onChanged={load} />
      )}

      <AdminPagination
        page={page}
        pageSize={20}
        total={total}
        onChange={setPage}
      />
    </div>
  );
}

export default function AdminRequestsPage() {
  return (
    <Suspense fallback={<p className="text-chu-phu">Đang tải…</p>}>
      <PageInner />
    </Suspense>
  );
}