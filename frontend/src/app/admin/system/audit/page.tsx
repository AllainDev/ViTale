'use client';

import { Suspense, useCallback, useEffect, useState } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import { ScrollText } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { adminSystemApi, type AuditLogItem } from '@/lib/adminReports';
import { adminUsersApi, type StaffListItem } from '@/lib/adminUsers';
import { nextDay } from '@/lib/dateRange';
import { AUDIT_GROUPS, auditLabel } from '@/components/admin/auditLabels';
import { AdminPagination } from '@/components/admin/AdminPagination';

const fmt = (iso: string) => new Date(iso).toLocaleString('vi-VN');

function PageInner() {
  const router = useRouter();
  const params = useSearchParams();
  const [staffId, setStaffId] = useState(params.get('staffId') ?? '');
  const [action, setAction] = useState(params.get('action') ?? '');
  const [from, setFrom] = useState(params.get('from') ?? '');
  const [to, setTo] = useState(params.get('to') ?? '');
  const [page, setPage] = useState(Number(params.get('page') ?? 1) || 1);
  const [pageSize, setPageSize] = useState(20);
  const [staff, setStaff] = useState<StaffListItem[]>([]);
  const [items, setItems] = useState<AuditLogItem[]>([]);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => { adminUsersApi.listStaff().then(r => setStaff(r.items)).catch(() => undefined); }, []);

  useEffect(() => {
    const sp = new URLSearchParams();
    if (staffId) sp.set('staffId', staffId);
    if (action) sp.set('action', action);
    if (from) sp.set('from', from);
    if (to) sp.set('to', to);
    if (page > 1) sp.set('page', String(page));
    const qs = sp.toString();
    router.replace(qs ? `/admin/system/audit?${qs}` : '/admin/system/audit', { scroll: false });
  }, [staffId, action, from, to, page, router]);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const r = await adminSystemApi.audit({ staffId: staffId || undefined, action: action || undefined, from: from || undefined, to: nextDay(to) || undefined, page, pageSize });
      setItems(r.items); setTotal(r.total); setError('');
    } catch (e) { setError(adminErrorText(e)); } finally { setLoading(false); }
  }, [staffId, action, from, to, page, pageSize]);
  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải nhật ký khi đổi bộ lọc
  useEffect(() => { void load(); }, [load]);

  const reset = (fn: () => void) => { fn(); setPage(1); };

  return (
    <div className="space-y-4">
      <h1 className="flex items-center gap-2 text-2xl font-bold text-muc"><ScrollText size={24} aria-hidden="true" /> Nhật ký thao tác</h1>

      <div className="flex flex-wrap items-center gap-2 text-sm">
        <select aria-label="Nhân viên" value={staffId} onChange={e => reset(() => setStaffId(e.target.value))} className="h-9 rounded-md border border-stone-300 px-2">
          <option value="">Mọi nhân viên</option>
          {staff.map(s => <option key={s.id} value={s.id}>{s.displayName} ({s.username})</option>)}
        </select>
        <select aria-label="Hành động" value={action} onChange={e => reset(() => setAction(e.target.value))} className="h-9 rounded-md border border-stone-300 px-2">
          {AUDIT_GROUPS.map(g => <option key={g.value} value={g.value}>{g.label}</option>)}
        </select>
        <label className="text-xs text-chu-phu">Từ <input type="date" value={from} onChange={e => reset(() => setFrom(e.target.value))} className="ml-1 h-9 rounded-md border border-stone-300 px-2 text-sm" /></label>
        <label className="text-xs text-chu-phu">Đến <input type="date" value={to} onChange={e => reset(() => setTo(e.target.value))} className="ml-1 h-9 rounded-md border border-stone-300 px-2 text-sm" /></label>
      </div>

      {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>}

      <div className="overflow-x-auto rounded-xl border border-stone-200 bg-white shadow-sm">
        <table className="w-full text-sm">
          <thead className="border-b border-stone-200 bg-stone-50 text-left text-chu-phu">
            <tr>
              <th className="px-3 py-2 font-medium">Thời gian</th>
              <th className="px-3 py-2 font-medium">Nhân viên</th>
              <th className="px-3 py-2 font-medium">Hành động</th>
              <th className="px-3 py-2 font-medium">Đối tượng</th>
              <th className="px-3 py-2 font-medium">Tóm tắt</th>
              <th className="px-3 py-2 font-medium">IP</th>
              <th className="px-3 py-2 font-medium">Kết quả</th>
            </tr>
          </thead>
          <tbody>
            {loading ? <tr><td colSpan={7} className="px-3 py-6 text-center text-chu-phu">Đang tải…</td></tr>
              : items.length === 0 ? <tr><td colSpan={7} className="px-3 py-6 text-center text-chu-phu">Chưa có thao tác nào.</td></tr>
              : items.map(a => (
                <tr key={a.id} className="border-b border-stone-100 last:border-0">
                  <td className="whitespace-nowrap px-3 py-2 text-xs text-chu-phu">{fmt(a.createdAt)}</td>
                  <td className="px-3 py-2 text-muc">{a.staffUsername ?? '—'}</td>
                  <td className="px-3 py-2">{auditLabel(a.action)}</td>
                  <td className="px-3 py-2 text-xs text-chu-phu">{a.entityType ? `${a.entityType} ${a.entityId?.slice(0, 8) ?? ''}` : '—'}</td>
                  <td className="max-w-[260px] truncate px-3 py-2 text-xs text-stone-700" title={a.summary ?? ''}>{a.summary || '—'}</td>
                  <td className="px-3 py-2 font-mono text-xs text-chu-phu">{a.ip ?? '—'}</td>
                  <td className="px-3 py-2">
                    {a.success
                      ? <span className="rounded-full bg-emerald-100 px-2 py-0.5 text-[11px] text-emerald-700">Thành công</span>
                      : <span className="rounded-full bg-red-100 px-2 py-0.5 text-[11px] text-red-700">Thất bại</span>}
                  </td>
                </tr>
              ))}
          </tbody>
        </table>
      </div>
      <AdminPagination page={page} pageSize={pageSize} total={total} onChange={(p, s) => { setPage(p); setPageSize(s); }} />
    </div>
  );
}

export default function SystemAuditPage() {
  return <Suspense fallback={<p className="text-chu-phu">Đang tải…</p>}><PageInner /></Suspense>;
}
