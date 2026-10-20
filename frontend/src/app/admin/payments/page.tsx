'use client';

import { Suspense, useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'next/navigation';
import { adminErrorText } from '@/lib/adminApi';
import { AdminPagination } from '@/components/admin/AdminPagination';
import PaymentActionDialog, { type PaymentAction } from '@/components/admin/payments/PaymentActionDialog';
import {
  adminPaymentsApi, formatMinor, GRANTABLE, ORDER_STATUS_LABEL, OUTCOME_LABEL, PROVIDER_LABEL,
  type AdminPaymentEvent, type AdminPaymentOrder,
} from '@/lib/adminPayments';

const when = (s: string | null) => (s ? new Date(s).toLocaleString('vi-VN', { timeZone: 'Asia/Ho_Chi_Minh' }) : '—');
const STATUS_CHIP: Record<string, string> = {
  paid: 'bg-green-50 text-green-700 ring-green-200', underpaid: 'bg-amber-50 text-amber-700 ring-amber-200',
  refunded: 'bg-stone-100 text-stone-600 ring-stone-200', reversed: 'bg-red-50 text-red-700 ring-red-200',
  unmatched: 'bg-amber-50 text-amber-700 ring-amber-200', duplicate_payment: 'bg-amber-50 text-amber-700 ring-amber-200',
};
const chip = (s: string, label: string) => (
  <span className={`inline-flex rounded-full px-2 py-0.5 text-[11px] font-semibold ring-1 ${STATUS_CHIP[s] ?? 'bg-stone-50 text-chu-phu ring-stone-200'}`}>{label}</span>
);
const actionBtn = 'rounded-md border border-stone-300 bg-white px-2 py-1 text-xs font-medium hover:bg-stone-50';
const input = 'h-9 rounded-md border border-stone-300 px-2 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-300 focus:outline-none';

/** V4-20: trang "Thanh toán" của Manager — tab Đơn + tab Giao dịch chưa khớp; `?code=VTL…` lọc sẵn đơn, `?tab=unmatched` mở tab giao dịch. */
function PageInner() {
  const params = useSearchParams();
  const [tab, setTab] = useState<'orders' | 'events'>(params.get('tab') === 'unmatched' ? 'events' : 'orders');
  const [status, setStatus] = useState('');
  const [provider, setProvider] = useState('');
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [searchInput, setSearchInput] = useState(params.get('code') ?? '');
  const [search, setSearch] = useState(params.get('code') ?? '');
  const [showResolved, setShowResolved] = useState(false);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [orders, setOrders] = useState<AdminPaymentOrder[]>([]);
  const [events, setEvents] = useState<AdminPaymentEvent[]>([]);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [action, setAction] = useState<PaymentAction | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      if (tab === 'orders') {
        const r = await adminPaymentsApi.orders({ status, provider, from, to, q: search, page, pageSize });
        setOrders(r.items); setTotal(r.total);
      } else {
        const r = await adminPaymentsApi.events(showResolved ? 'all' : 'open', page, pageSize);
        setEvents(r.items); setTotal(r.total);
      }
      setError('');
    } catch (err) { setError(adminErrorText(err)); } finally { setLoading(false); }
  }, [tab, status, provider, from, to, search, showResolved, page, pageSize]);

  // Debounce 300 ms cho ô tìm
  useEffect(() => {
    const id = window.setTimeout(() => setSearch(searchInput.trim()), 300);
    return () => window.clearTimeout(id);
  }, [searchInput]);

  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải danh sách khi đổi tab / bộ lọc / trang
  useEffect(() => { void load(); }, [load]);

  const switchTab = (t: 'orders' | 'events') => { setTab(t); setPage(1); setNotice(''); };
  const done = (message: string) => { setAction(null); setNotice(message); void load(); };
  const filter = (set: (v: string) => void) => (e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement>) => { set(e.target.value); setPage(1); };
  const empty = (cols: number, text: string) => (
    <tr><td colSpan={cols} className="px-3 py-6 text-center text-chu-phu">{loading ? 'Đang tải…' : text}</td></tr>
  );

  return (
    <div className="space-y-4">
      <header className="flex items-center justify-between">
        <h1 className="text-2xl font-bold text-muc">Thanh toán</h1>
        <div className="text-xs text-chu-phu">Tổng: {total}</div>
      </header>

      <div role="tablist" className="flex gap-2 border-b border-stone-200">
        {([['orders', 'Đơn'], ['events', 'Giao dịch chưa khớp']] as const).map(([t, label]) => (
          <button key={t} role="tab" aria-selected={tab === t} onClick={() => switchTab(t)}
            className={'border-b-2 px-4 py-2 text-sm font-medium ' + (tab === t ? 'border-blue-600 text-blue-700' : 'border-transparent text-chu-phu hover:text-muc')}>
            {label}
          </button>
        ))}
      </div>

      {tab === 'orders' ? (
        <div className="flex flex-wrap items-center gap-2 text-sm">
          <input aria-label="Tìm đơn" value={searchInput} onChange={filter(setSearchInput)} placeholder="Tìm mã VTL… hoặc email" className={`${input} w-64`} />
          <select aria-label="Trạng thái" value={status} onChange={filter(setStatus)} className={input}>
            <option value="">Trạng thái: Tất cả</option>
            {Object.entries(ORDER_STATUS_LABEL).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
          </select>
          <select aria-label="Cổng" value={provider} onChange={filter(setProvider)} className={input}>
            <option value="">Cổng: Tất cả</option>
            {Object.entries(PROVIDER_LABEL).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
          </select>
          <label className="text-xs text-chu-phu">Từ <input type="date" aria-label="Từ ngày" value={from} max={to || undefined} onChange={filter(setFrom)} className={`ml-1 ${input}`} /></label>
          <label className="text-xs text-chu-phu">Đến <input type="date" aria-label="Đến ngày" value={to} min={from || undefined} onChange={filter(setTo)} className={`ml-1 ${input}`} /></label>
        </div>
      ) : (
        <label className="flex items-center gap-2 text-sm text-chu-phu">
          <input type="checkbox" checked={showResolved} onChange={(e) => { setShowResolved(e.target.checked); setPage(1); }} />
          Hiện cả giao dịch đã xử lý
        </label>
      )}

      {notice && <p role="status" className="rounded-md border border-green-200 bg-green-50 p-3 text-sm text-green-800">{notice}</p>}
      {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>}

      <div className="overflow-x-auto rounded-xl border border-stone-200 bg-white shadow-sm">
        {tab === 'orders' ? (
          <table className="w-full text-sm">
            <thead className="border-b border-stone-200 bg-stone-50 text-left text-chu-phu">
              <tr>
                {['Mã', 'Khách', 'Cổng', 'Số tiền', 'Trạng thái', 'Tạo / Trả', 'Premium đến', 'Ghi chú', ''].map((h, i) => <th key={i} className="px-3 py-2 font-medium">{h}</th>)}
              </tr>
            </thead>
            <tbody>
              {loading || orders.length === 0 ? empty(9, 'Chưa có đơn nào.') : orders.map(o => (
                <tr key={o.code} className="border-b border-stone-100 align-top last:border-0">
                  <td className="px-3 py-2 font-mono text-xs text-muc">{o.code}</td>
                  <td className="px-3 py-2 text-muc">{o.email}</td>
                  <td className="px-3 py-2 text-chu-phu">{PROVIDER_LABEL[o.provider] ?? o.provider}</td>
                  <td className="px-3 py-2 tabular-nums">
                    {formatMinor(o.amountMinor, o.currency)}
                    {o.paidAmountMinor != null && o.paidAmountMinor !== o.amountMinor && <div className="text-xs text-chu-phu">đã trả {formatMinor(o.paidAmountMinor, o.currency)}</div>}
                  </td>
                  <td className="px-3 py-2">{chip(o.status, ORDER_STATUS_LABEL[o.status] ?? o.status)}</td>
                  <td className="px-3 py-2 text-xs text-chu-phu">{when(o.createdAt)}<br />{o.refundedAt ? `hoàn ${when(o.refundedAt)}` : when(o.paidAt)}</td>
                  <td className="px-3 py-2 text-xs text-chu-phu">{when(o.premiumUntil)}</td>
                  <td className="max-w-56 px-3 py-2 text-xs break-words text-chu-phu">{o.managerNote ?? '—'}</td>
                  <td className="px-3 py-2 whitespace-nowrap">
                    {GRANTABLE.includes(o.status) && <button type="button" className={actionBtn} onClick={() => setAction({ kind: 'grant', order: o })}>Kích hoạt tay</button>}
                    {o.status === 'paid' && <button type="button" className={actionBtn} onClick={() => setAction({ kind: 'refund', order: o })}>Đã hoàn tiền</button>}
                    {o.status === 'refunded' && o.premiumActive && <button type="button" className={actionBtn} onClick={() => setAction({ kind: 'refund', order: o })}>Thu hồi Premium</button>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : (
          <table className="w-full text-sm">
            <thead className="border-b border-stone-200 bg-stone-50 text-left text-chu-phu">
              <tr>
                {['Thời gian', 'Cổng', 'Mã giao dịch', 'Nội dung CK', 'Số tiền', 'Tình trạng', 'Đơn', ''].map((h, i) => <th key={i} className="px-3 py-2 font-medium">{h}</th>)}
              </tr>
            </thead>
            <tbody>
              {loading || events.length === 0 ? empty(8, 'Không có giao dịch cần xử lý.') : events.map(e => (
                <tr key={e.id} className="border-b border-stone-100 align-top last:border-0">
                  <td className="px-3 py-2 text-xs text-chu-phu">{when(e.receivedAt)}</td>
                  <td className="px-3 py-2 text-chu-phu">{PROVIDER_LABEL[e.provider] ?? e.provider}</td>
                  <td className="px-3 py-2 font-mono text-xs text-muc">{e.providerEventId}</td>
                  <td className="max-w-64 px-3 py-2 text-xs break-words text-muc">{e.content ?? '—'}</td>
                  <td className="px-3 py-2 tabular-nums">{e.amountMinor != null && e.currency ? formatMinor(e.amountMinor, e.currency) : '—'}</td>
                  <td className="px-3 py-2">{chip(e.outcome, OUTCOME_LABEL[e.outcome] ?? e.outcome)}</td>
                  <td className="px-3 py-2 font-mono text-xs">{e.orderCode ?? '—'}</td>
                  <td className="space-x-1 px-3 py-2 whitespace-nowrap">
                    {e.outcome !== 'resolved' && <>
                      <button type="button" className={actionBtn} onClick={() => setAction({ kind: 'assign', event: e })}>Gán</button>
                      <button type="button" className={actionBtn} onClick={() => setAction({ kind: 'resolve', event: e })}>Đã xử lý</button>
                    </>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>

      <AdminPagination page={page} pageSize={pageSize} total={total} onChange={(p, s) => { setPage(p); setPageSize(s); }} />

      {action && <PaymentActionDialog action={action} onClose={() => setAction(null)} onDone={done} />}
    </div>
  );
}

export default function AdminPaymentsPage() {
  return (
    <Suspense fallback={<p className="text-chu-phu">Đang tải…</p>}>
      <PageInner />
    </Suspense>
  );
}
