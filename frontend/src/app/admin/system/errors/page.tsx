'use client';

import { Suspense, useCallback, useEffect, useState } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import { Bug, Check, Copy, Search } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { adminSystemApi, type ErrorLogItem } from '@/lib/adminReports';
import { nextDay } from '@/lib/dateRange';
import { shortTraceId } from '@/components/admin/auditLabels';
import { AdminPagination } from '@/components/admin/AdminPagination';
import Drawer from '@/components/admin/Drawer';

type Detail = Awaited<ReturnType<typeof adminSystemApi.error>>;

const fmt = (iso: string) => new Date(iso).toLocaleString('vi-VN');

function PageInner() {
  const router = useRouter();
  const params = useSearchParams();
  const [code, setCode] = useState(params.get('traceId') ?? '');
  const [source, setSource] = useState(params.get('source') ?? '');
  const [from, setFrom] = useState(params.get('from') ?? '');
  const [to, setTo] = useState(params.get('to') ?? '');
  const [page, setPage] = useState(Number(params.get('page') ?? 1) || 1);
  const [pageSize, setPageSize] = useState(20);
  const [items, setItems] = useState<ErrorLogItem[]>([]);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [detail, setDetail] = useState<Detail | null>(null);
  const [copied, setCopied] = useState(false);

  useEffect(() => {
    const sp = new URLSearchParams();
    if (code.trim()) sp.set('traceId', code.trim());
    if (source) sp.set('source', source);
    if (from) sp.set('from', from);
    if (to) sp.set('to', to);
    if (page > 1) sp.set('page', String(page));
    const qs = sp.toString();
    router.replace(qs ? `/admin/system/errors?${qs}` : '/admin/system/errors', { scroll: false });
  }, [code, source, from, to, page, router]);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const r = await adminSystemApi.errors({ traceId: code.trim() || undefined, source: source || undefined, from: from || undefined, to: nextDay(to) || undefined, page, pageSize });
      setItems(r.items); setTotal(r.total); setError('');
    } catch (e) { setError(adminErrorText(e)); } finally { setLoading(false); }
  }, [code, source, from, to, page, pageSize]);
  useEffect(() => {
    const id = window.setTimeout(() => void load(), 300);
    return () => window.clearTimeout(id);
  }, [load]);

  const open = async (id: string) => {
    try { setDetail(await adminSystemApi.error(id)); } catch (e) { setError(adminErrorText(e)); }
  };

  return (
    <div className="space-y-4">
      <h1 className="flex items-center gap-2 text-2xl font-bold text-muc"><Bug size={24} aria-hidden="true" /> Nhật ký lỗi</h1>

      <div className="rounded-xl border border-stone-200 bg-white p-4 shadow-sm">
        <label htmlFor="trace-code" className="mb-1 block text-xs font-medium text-muc">Mã tra cứu</label>
        <div className="relative">
          <Search size={18} className="absolute left-3 top-1/2 -translate-y-1/2 text-stone-400" aria-hidden="true" />
          <input id="trace-code" value={code} onChange={e => { setCode(e.target.value); setPage(1); }}
            placeholder="VD 4F2A9C1B — khách đọc từ màn hình lỗi"
            className="h-12 w-full rounded-lg border border-stone-300 pl-10 pr-3 font-mono text-lg uppercase tracking-wider placeholder:font-sans placeholder:text-sm placeholder:normal-case placeholder:tracking-normal focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-300" />
        </div>
        <div className="mt-3 flex flex-wrap items-center gap-2 text-sm">
          <select aria-label="Nguồn" value={source} onChange={e => { setSource(e.target.value); setPage(1); }} className="h-9 rounded-md border border-stone-300 px-2">
            <option value="">Mọi nguồn</option>
            <option value="server">Máy chủ</option>
            <option value="client">Trình duyệt</option>
          </select>
          <label className="text-xs text-chu-phu">Từ <input type="date" value={from} onChange={e => { setFrom(e.target.value); setPage(1); }} className="ml-1 h-9 rounded-md border border-stone-300 px-2 text-sm" /></label>
          <label className="text-xs text-chu-phu">Đến <input type="date" value={to} onChange={e => { setTo(e.target.value); setPage(1); }} className="ml-1 h-9 rounded-md border border-stone-300 px-2 text-sm" /></label>
        </div>
      </div>

      {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>}

      <div className="overflow-x-auto rounded-xl border border-stone-200 bg-white shadow-sm">
        <table className="w-full text-sm">
          <thead className="border-b border-stone-200 bg-stone-50 text-left text-chu-phu">
            <tr>
              <th className="px-3 py-2 font-medium">Thời gian</th>
              <th className="px-3 py-2 font-medium">Mã tra cứu</th>
              <th className="px-3 py-2 font-medium">Nguồn</th>
              <th className="px-3 py-2 font-medium">Đường dẫn</th>
              <th className="px-3 py-2 font-medium">Mã lỗi</th>
              <th className="px-3 py-2 font-medium">Nội dung</th>
            </tr>
          </thead>
          <tbody>
            {loading ? <tr><td colSpan={6} className="px-3 py-6 text-center text-chu-phu">Đang tải…</td></tr>
              : items.length === 0 ? <tr><td colSpan={6} className="px-3 py-6 text-center text-chu-phu">Không tìm thấy lỗi nào.</td></tr>
              : items.map(e => (
                <tr key={e.id} tabIndex={0} onClick={() => void open(e.id)} onKeyDown={k => { if (k.key === 'Enter') void open(e.id); }}
                  className="cursor-pointer border-b border-stone-100 last:border-0 hover:bg-stone-50 focus:bg-stone-50 focus:outline-none">
                  <td className="whitespace-nowrap px-3 py-2 text-xs text-chu-phu">{fmt(e.createdAt)}</td>
                  <td className="px-3 py-2"><code className="rounded bg-stone-100 px-1.5 py-0.5 text-xs">{shortTraceId(e.traceId)}</code></td>
                  <td className="px-3 py-2 text-xs text-chu-phu">{e.source}</td>
                  <td className="max-w-[220px] truncate px-3 py-2 text-xs">{e.method} {e.path}</td>
                  <td className="px-3 py-2 text-xs">{e.errorCode ?? e.statusCode ?? '—'}</td>
                  <td className="max-w-[280px] truncate px-3 py-2 text-xs text-stone-700">{e.message}</td>
                </tr>
              ))}
          </tbody>
        </table>
      </div>
      <AdminPagination page={page} pageSize={pageSize} total={total} onChange={(p, s) => { setPage(p); setPageSize(s); }} />

      <Drawer open={!!detail} title={detail ? `Lỗi ${shortTraceId(detail.item.traceId)}` : ''} onClose={() => setDetail(null)}>
        {detail && (
          <dl className="space-y-3">
            {([
              ['Thời gian', fmt(detail.item.createdAt)],
              ['Trace ID', detail.item.traceId],
              ['Nguồn / mức', `${detail.item.source} / ${detail.item.level}`],
              ['Request', `${detail.item.method ?? ''} ${detail.item.path ?? ''} → ${detail.item.statusCode ?? '—'}`],
              ['Mã lỗi', detail.item.errorCode ?? '—'],
              ['Loại exception', detail.exceptionType?.fullName ?? '—'],
              ['Người thực hiện', detail.item.actor ?? '—'],
              ['User agent', detail.userAgent ?? '—'],
              ['Nội dung', detail.item.message ?? '—'],
            ] as const).map(([k, v]) => (
              <div key={k}><dt className="text-xs font-medium text-chu-phu">{k}</dt><dd className="break-words text-muc">{v}</dd></div>
            ))}
            <div>
              <div className="flex items-center justify-between">
                <dt className="text-xs font-medium text-chu-phu">Stack</dt>
                {detail.stack && (
                  <button type="button" onClick={() => void navigator.clipboard.writeText(detail.stack ?? '').then(() => { setCopied(true); setTimeout(() => setCopied(false), 1500); })}
                    className="inline-flex items-center gap-1 text-xs text-blue-700 hover:underline">
                    {copied ? <Check size={12} /> : <Copy size={12} />} {copied ? 'Đã chép' : 'Sao chép'}
                  </button>
                )}
              </div>
              <dd><pre className="mt-1 max-h-80 overflow-auto rounded-md bg-stone-900 p-3 text-[11px] leading-relaxed text-stone-100">{detail.stack ?? '(không có)'}</pre></dd>
            </div>
          </dl>
        )}
      </Drawer>
    </div>
  );
}

export default function SystemErrorsPage() {
  return <Suspense fallback={<p className="text-chu-phu">Đang tải…</p>}><PageInner /></Suspense>;
}
