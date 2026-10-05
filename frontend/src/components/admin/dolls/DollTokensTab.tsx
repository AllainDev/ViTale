'use client';

import { useCallback, useEffect, useState } from 'react';
import Link from 'next/link';
import { QRCodeSVG } from 'qrcode.react';
import { Copy, Download, Printer, Search, X } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { AdminPagination } from '@/components/admin/AdminPagination';
import {
  exportTokensCsv, formatDateTime, generateTokens, listTokens,
  type DollAdminDetail, type TokenDto, type TokenQuery,
} from '@/lib/adminDolls';
import { TokenStatusChip } from './StatusChip';
import RevokeDialog from './RevokeDialog';

type StatusFilter = '' | NonNullable<TokenQuery['status']>;

const PAGE_SIZE = 50;
const cardCls = 'rounded-xl border border-gray-200 bg-white p-5 shadow-sm';

interface Props {
  doll: DollAdminDetail;
  onGoToModel: () => void;
  /** Đếm trạng thái thay đổi (tạo / thu hồi) ⇒ tải lại đầu trang. */
  onCountsChanged: () => void;
}

function downloadBlob(blob: Blob, fileName: string) {
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = fileName;
  a.click();
  URL.revokeObjectURL(url);
}

/** Vẽ SVG QR lên canvas rồi tải PNG. */
function downloadQrPng(svg: SVGSVGElement | null, fileName: string) {
  if (!svg) return;
  const data = new XMLSerializer().serializeToString(svg);
  const img = new Image();
  img.onload = () => {
    const canvas = document.createElement('canvas');
    canvas.width = 720;
    canvas.height = 720;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;
    ctx.fillStyle = '#fff';
    ctx.fillRect(0, 0, canvas.width, canvas.height);
    ctx.drawImage(img, 0, 0, canvas.width, canvas.height);
    canvas.toBlob(b => { if (b) downloadBlob(b, fileName); }, 'image/png');
  };
  img.src = 'data:image/svg+xml;base64,' + btoa(unescape(encodeURIComponent(data)));
}

export default function DollTokensTab({ doll, onGoToModel, onCountsChanged }: Props) {
  const canMint = !!doll.model?.hasFile && !doll.isDeleted;
  const counts = doll.tokens;
  const totalAll = counts.available + counts.claimed + counts.revoked + counts.expired;

  // Bộ lọc + dữ liệu bảng
  const [status, setStatus] = useState<StatusFilter>('');
  const [batch, setBatch] = useState('');
  const [search, setSearch] = useState('');
  const [searchInput, setSearchInput] = useState('');
  const [page, setPage] = useState(1);
  const [items, setItems] = useState<TokenDto[]>([]);
  const [total, setTotal] = useState(0);
  const [batches, setBatches] = useState<string[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  // Form tạo mã
  const [count, setCount] = useState(10);
  const [batchLabel, setBatchLabel] = useState('');
  const [creating, setCreating] = useState(false);
  const [toast, setToast] = useState('');
  const [lastBatch, setLastBatch] = useState('');

  const [revoking, setRevoking] = useState<TokenDto | null>(null);
  const [zoom, setZoom] = useState<TokenDto | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const res = await listTokens(doll.productId, {
        status: status || undefined, batch: batch || undefined, search: search || undefined, page, pageSize: PAGE_SIZE,
      });
      setItems(res.items);
      setTotal(res.total);
      setBatches(res.batches);
      setError('');
    } catch (err) {
      setError(adminErrorText(err));
    } finally {
      setLoading(false);
    }
  }, [doll.productId, status, batch, search, page]);

  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải bảng mã khi mount / khi bộ lọc đổi
  useEffect(() => { void load(); }, [load]);

  const create = async (e: React.FormEvent) => {
    e.preventDefault();
    setCreating(true);
    setError('');
    try {
      const res = await generateTokens(doll.productId, count, batchLabel);
      setToast(`Đã tạo ${res.tokens.length} mã trong lô ${res.batchLabel}`);
      setTimeout(() => setToast(''), 4000);
      setLastBatch(res.batchLabel);
      setBatchLabel('');
      setStatus('');
      setSearch('');
      setSearchInput('');
      setPage(1);
      setBatch(res.batchLabel);
      onCountsChanged();
    } catch (err) {
      setError(adminErrorText(err));
    } finally {
      setCreating(false);
    }
  };

  const exportCsv = async () => {
    try {
      const blob = await exportTokensCsv(doll.productId, batch || undefined);
      downloadBlob(blob, `qr-${doll.slug ?? doll.productId}-${batch || 'all'}.csv`);
    } catch (err) {
      setError(adminErrorText(err));
    }
  };

  const copy = async (text: string) => {
    try { await navigator.clipboard.writeText(text); } catch { /* clipboard bị chặn */ }
  };

  const printHref = (b: string) => `/admin/dolls/print?id=${doll.productId}${b ? `&batch=${encodeURIComponent(b)}` : ''}`;
  const totalPages = Math.max(1, Math.ceil(total / PAGE_SIZE));

  const statusTabs: { value: StatusFilter; label: string; n: number }[] = [
    { value: '', label: 'Tất cả', n: totalAll },
    { value: 'available', label: 'Còn trống', n: counts.available },
    { value: 'claimed', label: 'Đã kích hoạt', n: counts.claimed },
    { value: 'revoked', label: 'Thu hồi', n: counts.revoked },
    { value: 'expired', label: 'Hết hạn', n: counts.expired },
  ];

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between gap-3 rounded-lg border border-blue-200 bg-blue-50 p-3 text-sm text-blue-900">
        <span>Quản lý mã theo lô + thu hồi/khôi phục/xoá/xuất ZIP — sang trang mới.</span>
        <Link href={`/admin/qr?productId=${doll.productId}&tab=tokens`}
          className="rounded-md bg-blue-600 px-3 py-1.5 text-sm font-semibold text-white">
          Mở Quản lý mã
        </Link>
      </div>

      {toast && (
        <div role="status" className="flex flex-wrap items-center gap-3 rounded-lg border border-emerald-200 bg-emerald-50 p-3 text-sm text-emerald-800">
          {toast}
          {lastBatch && (
            <Link href={printHref(lastBatch)} className="inline-flex items-center gap-1 font-semibold underline">
              <Printer size={14} /> In lô này
            </Link>
          )}
        </div>
      )}

      {!canMint ? (
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900">
          <span>Cần gắn model đã có file trước khi tạo mã QR.</span>
          <button type="button" onClick={onGoToModel} className="rounded-md bg-amber-600 px-3 py-1.5 font-semibold text-white">Sang tab Model 3D</button>
        </div>
      ) : (
        <form onSubmit={create} className={`${cardCls} flex flex-wrap items-end gap-3`}>
          <div>
            <label htmlFor="tk-count" className="mb-1 block text-sm font-medium text-gray-700">Số lượng (1–500)</label>
            <input id="tk-count" type="number" min={1} max={500} required value={count}
              onChange={e => setCount(Math.max(1, Math.min(500, Number(e.target.value) || 1)))}
              className="h-9 w-28 rounded-md border border-gray-300 px-3 text-sm" />
          </div>
          <div className="flex-1 min-w-[200px]">
            <label htmlFor="tk-batch" className="mb-1 block text-sm font-medium text-gray-700">Tên lô (tuỳ chọn)</label>
            <input id="tk-batch" maxLength={64} value={batchLabel} onChange={e => setBatchLabel(e.target.value)}
              placeholder="Để trống = tự đặt theo ngày giờ" className="h-9 w-full rounded-md border border-gray-300 px-3 text-sm" />
          </div>
          <button type="submit" disabled={creating} className="h-9 rounded-md bg-blue-600 px-4 text-sm font-semibold text-white disabled:opacity-60">
            {creating ? 'Đang tạo…' : 'Tạo'}
          </button>
        </form>
      )}

      <div className={`${cardCls} space-y-3`}>
        <div role="tablist" aria-label="Lọc theo trạng thái" className="flex flex-wrap gap-1">
          {statusTabs.map(t => (
            <button key={t.value || 'all'} role="tab" aria-selected={status === t.value} type="button"
              onClick={() => { setStatus(t.value); setPage(1); }}
              className={`rounded-full px-3 py-1 text-sm ${status === t.value ? 'bg-blue-600 text-white' : 'bg-gray-100 text-gray-700 hover:bg-gray-200'}`}>
              {t.label} <span className="opacity-75">({t.n})</span>
            </button>
          ))}
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <select aria-label="Lọc theo lô" value={batch} onChange={e => { setBatch(e.target.value); setPage(1); }}
            className="h-9 rounded-md border border-gray-300 px-2 text-sm">
            <option value="">Tất cả lô</option>
            {batches.map(b => <option key={b} value={b}>{b}</option>)}
          </select>
          <form onSubmit={e => { e.preventDefault(); setSearch(searchInput.trim()); setPage(1); }} className="relative">
            <Search size={14} className="absolute left-2.5 top-1/2 -translate-y-1/2 text-gray-400" aria-hidden="true" />
            <input aria-label="Tìm mã" value={searchInput} onChange={e => setSearchInput(e.target.value)} placeholder="Tìm mã…"
              className="h-9 w-48 rounded-md border border-gray-300 pl-8 pr-2 text-sm" />
          </form>
          <div className="ml-auto flex gap-2">
            <button type="button" onClick={exportCsv} className="inline-flex h-9 items-center gap-1 rounded-md border border-gray-300 bg-white px-3 text-sm hover:bg-gray-50">
              <Download size={14} /> Xuất CSV
            </button>
            <Link href={printHref(batch)} className="inline-flex h-9 items-center gap-1 rounded-md border border-gray-300 bg-white px-3 text-sm hover:bg-gray-50">
              <Printer size={14} /> In thiệp QR
            </Link>
          </div>
        </div>

        {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-800">{error}</p>}

        <div className="overflow-x-auto">
          <table className="w-full text-sm">
            <thead>
              <tr className="border-b border-gray-200 text-left text-gray-500">
                <th className="py-2 pr-3 font-medium">QR</th>
                <th className="py-2 pr-3 font-medium">Mã</th>
                <th className="py-2 pr-3 font-medium">Trạng thái</th>
                <th className="py-2 pr-3 font-medium">Lô</th>
                <th className="py-2 pr-3 font-medium">Tạo lúc</th>
                <th className="py-2 pr-3 font-medium">Kích hoạt</th>
                <th className="py-2 font-medium"><span className="sr-only">Thao tác</span></th>
              </tr>
            </thead>
            <tbody>
              {loading ? (
                <tr><td colSpan={7} className="py-6 text-center text-gray-500">Đang tải…</td></tr>
              ) : items.length === 0 ? (
                <tr><td colSpan={7} className="py-6 text-center text-gray-500">Không có mã nào.</td></tr>
              ) : items.map(t => (
                <tr key={t.id} className="border-b border-gray-100 align-middle">
                  <td className="py-2 pr-3">
                    <button type="button" onClick={() => setZoom(t)} aria-label="Phóng to mã QR" className="rounded border border-gray-200 bg-white p-0.5">
                      <QRCodeSVG value={t.qrUrl} size={44} />
                    </button>
                  </td>
                  <td className="py-2 pr-3">
                    <div className="flex items-center gap-1">
                      <span className="font-mono text-xs">{t.token}</span>
                      <button type="button" onClick={() => copy(t.token)} aria-label="Sao chép mã" className="text-gray-400 hover:text-gray-700"><Copy size={12} /></button>
                    </div>
                  </td>
                  <td className="py-2 pr-3">
                    <span title={t.revokeReason ?? undefined}><TokenStatusChip status={t.status} /></span>
                  </td>
                  <td className="py-2 pr-3 text-xs text-gray-600">{t.batchLabel ?? '—'}</td>
                  <td className="py-2 pr-3 text-xs text-gray-600">{formatDateTime(t.generatedAt)}</td>
                  <td className="py-2 pr-3 text-xs text-gray-600">
                    {t.claimedAt ? `${formatDateTime(t.claimedAt)}${t.ownerEmailMasked ? ` · ${t.ownerEmailMasked}` : ''}` : '—'}
                    {t.revokeReason && <div className="text-red-700" title={t.revokeReason}>Lý do: {t.revokeReason}</div>}
                  </td>
                  <td className="py-2 text-right">
                    {(t.status === 'Available' || t.status === 'Claimed') && (
                      <button type="button" onClick={() => setRevoking(t)} className="text-sm text-red-700 hover:underline">Thu hồi</button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        {totalPages > 1 && (
          <AdminPagination
            page={page}
            pageSize={PAGE_SIZE}
            total={total}
            onChange={(p) => setPage(p)}
          />
        )}
      </div>

      {revoking && (
        <RevokeDialog
          productId={doll.productId}
          token={revoking}
          onClose={() => setRevoking(null)}
          onRevoked={() => { setRevoking(null); void load(); onCountsChanged(); }}
        />
      )}

      {zoom && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4" role="dialog" aria-modal="true" aria-label="Mã QR phóng to">
          <div className="space-y-3 rounded-xl bg-white p-5 text-center shadow-xl">
            <div className="flex justify-end">
              <button type="button" onClick={() => setZoom(null)} aria-label="Đóng" className="text-gray-500 hover:text-gray-800"><X size={18} /></button>
            </div>
            <div id="qr-zoom">
              <QRCodeSVG value={zoom.qrUrl} size={240} level="M" includeMargin />
            </div>
            <p className="font-mono text-xs text-gray-600">{zoom.token}</p>
            <button type="button"
              onClick={() => downloadQrPng(document.querySelector<SVGSVGElement>('#qr-zoom svg'), `qr-${zoom.token}.png`)}
              className="inline-flex items-center gap-1 rounded-md bg-blue-600 px-3 py-1.5 text-sm font-semibold text-white">
              <Download size={14} /> Tải PNG
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
