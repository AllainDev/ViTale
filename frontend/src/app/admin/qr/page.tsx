'use client';

import { Suspense, useCallback, useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'next/navigation';
import { Search, Upload, X } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { listDolls } from '@/lib/adminDolls';
import { AdminPagination } from '@/components/admin/AdminPagination';
import { BatchTable } from '@/components/admin/qr/BatchTable';
import { TokenTable } from '@/components/admin/qr/TokenTable';
import { TokenDrawer } from '@/components/admin/qr/TokenDrawer';
import { BulkBar } from '@/components/admin/qr/BulkBar';
import { CreateBatchDialog } from '@/components/admin/qr/CreateBatchDialog';
import { ImportDialog } from '@/components/admin/qr/ImportDialog';
import { TransferDialog } from '@/components/admin/qr/TransferDialog';
import { QR_STATUSES, qrStatusLabel, type QrStatus } from '@/components/admin/qr/qrStatus';
import {
  adminQrApi, type QrBatchSummaryDto, type QrStatusCounts, type QrTokenSummaryDto,
} from '@/lib/adminQr';
import { useAdminPaging } from '@/hooks/useAdminPaging';

type Tab = 'batches' | 'tokens';
type Doll = { id: string; name: string; canMint: boolean };

function downloadBlob(blob: Blob, fileName: string) {
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = fileName;
  a.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

/** V3-02: nơi DUY NHẤT quản lý mã QR (E8) — lô + mã, lọc theo búp bê/lô/trạng thái. */
function PageInner() {
  const params = useSearchParams();
  const [tab, setTab] = useState<Tab>(params.get('tab') === 'tokens' ? 'tokens' : 'batches');
  const [productFilter, setProductFilter] = useState<string | undefined>(params.get('productId') ?? undefined);
  const [batchFilter, setBatchFilter] = useState<{ id: string; label: string } | undefined>(undefined);
  const [status, setStatus] = useState<QrStatus | ''>('');
  const [searchInput, setSearchInput] = useState('');
  const [search, setSearch] = useState('');
  const { page, pageSize, setPage } = useAdminPaging();

  const [dolls, setDolls] = useState<Doll[]>([]);
  const [batches, setBatches] = useState<QrBatchSummaryDto[]>([]);
  const [tokens, setTokens] = useState<QrTokenSummaryDto[]>([]);
  const [counts, setCounts] = useState<QrStatusCounts | null>(null);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const [drawerId, setDrawerId] = useState<string | null>(null);
  const [transferTarget, setTransferTarget] = useState<{ id: string; last6: string } | null>(null);
  const [selected, setSelected] = useState<Set<string>>(new Set());
  const [createFor, setCreateFor] = useState<Doll | null>(null);
  const [importOpen, setImportOpen] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      if (tab === 'batches') {
        const res = await adminQrApi.listBatches(productFilter, page, pageSize);
        setBatches(res.items);
        setTotal(res.total);
      } else {
        const res = await adminQrApi.listTokens({
          productId: productFilter, batchId: batchFilter?.id, status: status || undefined,
          search: search || undefined, page, pageSize,
        });
        setTokens(res.items);
        setCounts(res.counts);
        setTotal(res.total);
      }
    } catch (err) {
      setError(adminErrorText(err));
    } finally {
      setLoading(false);
    }
  }, [tab, productFilter, batchFilter, status, search, page, pageSize]);

  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải khi đổi tab / bộ lọc / trang
  useEffect(() => { void load(); }, [load]);

  useEffect(() => {
    listDolls()
      .then((r) => setDolls(r.filter((d) => !d.isDeleted).map((d) => ({ id: d.productId, name: d.name, canMint: !!d.model?.hasFile }))))
      .catch(() => setDolls([]));
  }, []);

  const resetPage = () => { setSelected(new Set()); if (page !== 1) setPage(1); };
  const switchTab = (t: Tab) => { setTab(t); resetPage(); };
  const dollName = productFilter ? (dolls.find((d) => d.id === productFilter)?.name ?? 'Búp bê đã chọn') : null;

  const toggleSelect = (id: string) =>
    setSelected((prev) => {
      const next = new Set(prev);
      if (next.has(id)) next.delete(id); else next.add(id);
      return next;
    });
  const toggleAll = () =>
    setSelected((prev) => (tokens.every((t) => prev.has(t.id)) ? new Set() : new Set(tokens.map((t) => t.id))));
  const selectedIds = useMemo(() => Array.from(selected), [selected]);

  const exportBatch = async (b: QrBatchSummaryDto) => {
    try {
      downloadBlob(await adminQrApi.exportZip({ batchId: b.id }), `vitale-qr-${b.label}.zip`);
      setNotice(`Đã tải ZIP lô ${b.label}.`);
    } catch (e) { setError(adminErrorText(e)); }
  };

  const cards: { value: QrStatus | ''; label: string; n: number | undefined }[] = [
    { value: '', label: 'Tổng', n: counts?.total },
    ...QR_STATUSES.map((s) => ({ value: s, label: qrStatusLabel(s), n: counts?.[s] })),
  ];

  const tabCls = (active: boolean) =>
    `-mb-px border-b-2 px-4 py-2 text-sm font-medium ${active ? 'border-blue-600 text-blue-700' : 'border-transparent text-chu-phu hover:text-muc'}`;
  const chipCls = 'inline-flex items-center gap-1 rounded-full bg-hong-phan/40 px-2.5 py-1 text-xs text-muc';

  return (
    <div className="space-y-4">
      <header className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-2xl font-bold text-muc">Mã QR</h1>
        <div className="flex flex-wrap items-center gap-2">
          <button type="button" onClick={() => setImportOpen(true)}
            className="inline-flex items-center gap-1.5 rounded-md border border-stone-300 bg-white px-3 py-1.5 text-sm text-muc hover:bg-stone-50">
            <Upload className="h-4 w-4" aria-hidden="true" /> Nhập mã đã in
          </button>
          <select value="" aria-label="Tạo lô mới cho búp bê"
            onChange={(e) => { const d = dolls.find((x) => x.id === e.target.value); if (d) setCreateFor(d); }}
            className="rounded-md border border-stone-300 bg-white px-2 py-1.5 text-sm">
            <option value="" disabled>+ Tạo lô mới…</option>
            {dolls.map((d) => <option key={d.id} value={d.id} disabled={!d.canMint}>{d.name}{d.canMint ? '' : ' (chưa có model)'}</option>)}
          </select>
        </div>
      </header>

      {(dollName || batchFilter) && (
        <div className="flex flex-wrap gap-2">
          {dollName && (
            <span className={chipCls}>
              Búp bê: {dollName}
              <button type="button" onClick={() => { setProductFilter(undefined); resetPage(); }} aria-label="Bỏ lọc búp bê"><X size={12} /></button>
            </span>
          )}
          {batchFilter && (
            <span className={chipCls}>
              Lô: {batchFilter.label}
              <button type="button" onClick={() => { setBatchFilter(undefined); resetPage(); }} aria-label="Bỏ lọc lô"><X size={12} /></button>
            </span>
          )}
        </div>
      )}

      <div role="tablist" aria-label="Chế độ xem mã" className="flex gap-1 border-b border-stone-200">
        <button type="button" role="tab" aria-selected={tab === 'batches'} onClick={() => switchTab('batches')} className={tabCls(tab === 'batches')}>Lô mã</button>
        <button type="button" role="tab" aria-selected={tab === 'tokens'} onClick={() => switchTab('tokens')} className={tabCls(tab === 'tokens')}>Tất cả mã</button>
      </div>

      {error && <div role="alert" className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-800">{error}</div>}
      {notice && <div role="status" className="rounded-lg border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">{notice}</div>}

      {tab === 'tokens' && (
        <>
          <div className="grid grid-cols-2 gap-2 sm:grid-cols-5" role="group" aria-label="Lọc theo trạng thái">
            {cards.map((c) => (
              <button key={c.value || 'all'} type="button" aria-pressed={status === c.value}
                onClick={() => { setStatus(c.value); resetPage(); }}
                className={`rounded-xl border px-3 py-2 text-left transition-colors ${status === c.value ? 'border-blue-600 bg-blue-50' : 'border-stone-200 bg-white hover:bg-stone-50'}`}>
                <span className="block text-xl font-semibold tabular-nums text-muc">{c.n ?? '–'}</span>
                <span className="text-xs text-chu-phu">{c.label}</span>
              </button>
            ))}
          </div>
          <form onSubmit={(e) => { e.preventDefault(); setSearch(searchInput.trim()); resetPage(); }} className="relative w-full max-w-xs">
            <Search size={14} className="absolute left-2.5 top-1/2 -translate-y-1/2 text-chu-phu" aria-hidden="true" />
            <input aria-label="Tìm theo mã" value={searchInput} onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Tìm theo mã (vd 0CBQB2)…" className="h-9 w-full rounded-md border border-stone-300 pl-8 pr-2 text-sm" />
          </form>
        </>
      )}

      <div className="rounded-xl border border-stone-200 bg-white p-4 shadow-sm">
        {loading ? (
          <p className="py-6 text-center text-sm text-chu-phu">Đang tải…</p>
        ) : tab === 'batches' ? (
          batches.length === 0 && !error ? (
            <p className="py-6 text-center text-sm text-chu-phu">
              Chưa có lô mã nào. Dùng <strong>Nhập mã đã in</strong> cho thiệp đã in, hoặc <strong>Tạo lô mới</strong>.
            </p>
          ) : (
            <BatchTable batches={batches} onExport={exportBatch}
              onOpen={(b) => { setBatchFilter({ id: b.id, label: b.label }); setStatus(''); switchTab('tokens'); }} />
          )
        ) : (
          <>
            <BulkBar selectedIds={selectedIds} onClear={() => setSelected(new Set())} onChanged={() => void load()}
              onNotify={(msg, isErr) => (isErr ? setError(msg) : setNotice(msg))} />
            <TokenTable tokens={tokens} selected={selected} onToggleSelect={toggleSelect} onToggleAll={toggleAll}
              onSelect={(id) => setDrawerId(id)} />
          </>
        )}
      </div>

      <AdminPagination page={page} pageSize={pageSize} total={total} onChange={setPage} />

      <TokenDrawer tokenId={drawerId} onClose={() => setDrawerId(null)} onChanged={() => void load()}
        onTransfer={(id, last6) => setTransferTarget({ id, last6 })} />

      {createFor && (
        <CreateBatchDialog open productId={createFor.id} productName={createFor.name}
          onClose={() => setCreateFor(null)}
          onCreated={() => { setNotice(`Đã tạo lô mới cho ${createFor.name}.`); void load(); }} />
      )}

      <ImportDialog open={importOpen} products={dolls} onClose={() => setImportOpen(false)}
        onImported={(batchId, message) => {
          setImportOpen(false);
          setNotice(message);
          setBatchFilter({ id: batchId, label: 'vừa nhập' });
          setStatus('');
          switchTab('tokens');
        }} />

      {transferTarget && (
        <TransferDialog open tokenId={transferTarget.id} tokenLast6={transferTarget.last6}
          onClose={() => setTransferTarget(null)}
          onTransferred={() => { setNotice('Đã chuyển mã.'); void load(); }} />
      )}
    </div>
  );
}

export default function QrPage() {
  return (
    <Suspense fallback={null}>
      <PageInner />
    </Suspense>
  );
}
