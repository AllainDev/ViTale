'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';
import { Suspense } from 'react';
import { useSearchParams } from 'next/navigation';
import { QrCode, Upload } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { AdminPagination } from '@/components/admin/AdminPagination';
import { BatchTable } from '@/components/admin/qr/BatchTable';
import { TokenTable, type QrTokenRow } from '@/components/admin/qr/TokenTable';
import { TokenDrawer } from '@/components/admin/qr/TokenDrawer';
import { BulkBar } from '@/components/admin/qr/BulkBar';
import { CreateBatchDialog } from '@/components/admin/qr/CreateBatchDialog';
import { ImportDialog } from '@/components/admin/qr/ImportDialog';
import { TransferDialog } from '@/components/admin/qr/TransferDialog';
import { adminQrApi, type QrBatchSummaryDto, type QrTokenSummaryDto } from '@/lib/adminQr';
import { useAdminPaging } from '@/hooks/useAdminPaging';
import { request } from '@/lib/api';

type Tab = 'batches' | 'tokens';

function PageInner() {
  const params = useSearchParams();
  const initialProductId = params.get('productId') ?? undefined;
  const [tab, setTab] = useState<Tab>((params.get('tab') as Tab) === 'tokens' ? 'tokens' : 'batches');
  const [productFilter, setProductFilter] = useState<string | undefined>(initialProductId);
  const { page, pageSize, setPage } = useAdminPaging();
  const [batches, setBatches] = useState<QrBatchSummaryDto[]>([]);
  const [tokens, setTokens] = useState<QrTokenSummaryDto[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [drawerId, setDrawerId] = useState<string | null>(null);
  const [transferTarget, setTransferTarget] = useState<{ id: string; last6: string } | null>(null);
  const [selected, setSelected] = useState<Set<string>>(new Set());
  const [createBatchFor, setCreateBatchFor] = useState<{ id: string; name: string } | null>(null);
  const [products, setProducts] = useState<{ id: string; name: string }[]>([]);
  const [importOpen, setImportOpen] = useState(false);
  const [batchFilter, setBatchFilter] = useState<string | undefined>(undefined);

  const isReady = useMemo(() => batches.length > 0 || tokens.length > 0, [batches, tokens]);

  const load = useCallback(async (which: Tab) => {
    setLoading(true);
    setError('');
    try {
      if (which === 'batches') {
        const res = await adminQrApi.listBatches(productFilter);
        setBatches(res.items);
      } else {
        const res = await adminQrApi.listTokens({ productId: productFilter, batchId: batchFilter });
        setTokens(res.items);
      }
    } catch (err) {
      setError(adminErrorText(err));
    } finally {
      setLoading(false);
    }
  }, [productFilter, batchFilter]);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- tải khi mount + đổi tab / productFilter
    void load(tab);
  }, [tab, load]);

  useEffect(() => {
    request<{ items: { id: string; name: string }[] }>('/admin/products?page=1&pageSize=100')
      .then((r) => setProducts(r.items ?? []))
      .catch(() => setProducts([]));
  }, []);

  const tokenRows: QrTokenRow[] = useMemo(() =>
    tokens.map((t) => ({
      id: t.id,
      tokenLast6: t.tokenLast6,
      productName: t.productName,
      batchLabel: t.batchLabel,
      status: (['available', 'expired', 'revoked'].includes(t.status) ? t.status : 'claimed') as QrTokenRow['status'],
      isPrinted: t.isPrinted,
      isExported: t.isExported,
      ownerEmailMasked: t.ownerEmailMasked,
      generatedAt: t.generatedAt,
    })), [tokens]);

  const toggleSelect = (id: string) =>
    setSelected((prev) => {
      const next = new Set(prev);
      if (next.has(id)) next.delete(id); else next.add(id);
      return next;
    });

  const selectedIds = useMemo(() => Array.from(selected), [selected]);

  return (
    <section className="px-6 py-8 md:px-10 md:py-12 max-w-[1280px] mx-auto">
      <header className="flex flex-wrap items-center gap-3 mb-6">
        <QrCode className="h-6 w-6 text-hong-sen" aria-hidden="true" />
        <h1 className="jn-h1 font-heading text-muc">Mã QR</h1>
        <span className="jn-meta text-chu-phu ml-2">D15</span>
        {productFilter && (
          <span className="ml-2 inline-flex items-center gap-2 rounded-md bg-hong-phan/40 px-2 py-1 text-xs text-muc">
            Lọc: {products.find((p) => p.id === productFilter)?.name ?? productFilter.slice(0, 8)}
            <button type="button" onClick={() => setProductFilter(undefined)}
              aria-label="Bỏ lọc búp bê" className="text-chu-phu hover:text-muc">×</button>
          </span>
        )}
        {batchFilter && (
          <span className="ml-2 inline-flex items-center gap-2 rounded-md bg-hong-phan/40 px-2 py-1 text-xs text-muc">
            Lọc theo lô vừa nhập
            <button type="button" onClick={() => setBatchFilter(undefined)}
              aria-label="Bỏ lọc lô" className="text-chu-phu hover:text-muc">×</button>
          </span>
        )}
        <div className="ml-auto flex items-center gap-2">
          <button type="button" onClick={() => setImportOpen(true)}
            className="inline-flex items-center gap-1.5 rounded-md border border-muc/30 px-3 py-1.5 text-sm text-muc hover:bg-hong-phan/30">
            <Upload className="h-4 w-4" aria-hidden="true" /> Nhập mã đã in
          </button>
          {products.length > 0 && (
            <select
              onChange={(e) => {
                const p = products.find((x) => x.id === e.target.value);
                if (p) setCreateBatchFor(p);
                e.currentTarget.value = '';
              }}
              className="rounded-md border border-muc/30 px-2 py-1.5 text-sm"
              defaultValue=""
              aria-label="Chọn búp bê để tạo lô"
            >
              <option value="" disabled>Tạo lô mới…</option>
              {products.map((p) => (
                <option key={p.id} value={p.id}>{p.name}</option>
              ))}
            </select>
          )}
        </div>
      </header>

      <div role="tablist" aria-label="Chế độ xem mã" className="flex border-b border-muc/15 mb-6">
        <button
          type="button"
          role="tab"
          aria-selected={tab === 'batches'}
          onClick={() => setTab('batches')}
          className={`px-4 py-2 font-bold text-sm border-b-2 transition-colors ${
            tab === 'batches'
              ? 'text-hong-sen border-hong-sen'
              : 'text-chu-phu border-transparent hover:text-muc'
          }`}
        >
          Lô mã
        </button>
        <button
          type="button"
          role="tab"
          aria-selected={tab === 'tokens'}
          onClick={() => setTab('tokens')}
          className={`px-4 py-2 font-bold text-sm border-b-2 transition-colors ${
            tab === 'tokens'
              ? 'text-hong-sen border-hong-sen'
              : 'text-chu-phu border-transparent hover:text-muc'
          }`}
        >
          Tất cả mã
        </button>
      </div>

      {error && (
        <div role="alert" className="bg-do-nhat text-do-son px-4 py-3 rounded-2xl mb-4">{error}</div>
      )}
      {notice && (
        <div className="bg-emerald-50 text-emerald-700 px-4 py-3 rounded-2xl mb-4 text-sm">{notice}</div>
      )}

      {loading && (
        <p className="text-chu-phu text-sm">Đang tải…</p>
      )}

      {!loading && !error && !isReady && (
        <div className="glass rounded-2xl border border-muc/10 p-8 text-chu-phu">
          {tab === 'batches'
            ? 'Chưa có lô mã nào. Tạo lô mới từ danh sách búp bê ở trên.'
            : 'Chưa có mã nào trong hệ thống.'}
        </div>
      )}

      {tab === 'batches' && batches.length > 0 && <BatchTable batches={batches} />}

      {tab === 'tokens' && tokens.length > 0 && (
        <>
          <BulkBar
            selectedIds={selectedIds}
            onClear={() => setSelected(new Set())}
            onChanged={() => void load('tokens')}
            onNotify={(msg, isErr) => isErr ? setError(msg) : setNotice(msg)}
          />
          <TokenTableWithSelect
            tokens={tokenRows}
            selected={selected}
            onToggleSelect={toggleSelect}
            onSelect={(id) => setDrawerId(id)}
          />
        </>
      )}

      <AdminPagination
        page={page}
        pageSize={pageSize}
        total={tab === 'batches' ? batches.length : tokens.length}
        onChange={setPage}
      />

      <TokenDrawer
        tokenId={drawerId}
        onClose={() => setDrawerId(null)}
        onChanged={() => void load(tab)}
        onTransfer={(id, last6) => setTransferTarget({ id, last6 })}
      />

      {createBatchFor && (
        <CreateBatchDialog
          open={!!createBatchFor}
          productId={createBatchFor.id}
          productName={createBatchFor.name}
          onClose={() => setCreateBatchFor(null)}
          onCreated={() => { setNotice('Đã tạo lô mới.'); void load(tab); }}
        />
      )}

      <ImportDialog
        open={importOpen}
        products={products}
        onClose={() => setImportOpen(false)}
        onImported={(batchId, message) => {
          setImportOpen(false);
          setNotice(message);
          setBatchFilter(batchId);
          setTab('tokens');
        }}
      />

      {transferTarget && (
        <TransferDialog
          open={!!transferTarget}
          tokenId={transferTarget.id}
          tokenLast6={transferTarget.last6}
          onClose={() => setTransferTarget(null)}
          onTransferred={() => { setNotice('Đã chuyển mã.'); void load(tab); }}
        />
      )}
    </section>
  );
}

function TokenTableWithSelect({
  tokens, selected, onToggleSelect, onSelect,
}: {
  tokens: QrTokenRow[];
  selected: Set<string>;
  onToggleSelect: (id: string) => void;
  onSelect: (id: string) => void;
}) {
  if (tokens.length === 0) return <p className="text-sm text-chu-phu text-center py-6">Chưa có mã nào.</p>;
  return (
    <table className="w-full text-sm">
      <thead className="text-chu-phu border-b border-muc/15">
        <tr>
          <th className="w-8" />
          <th className="text-left py-2 font-medium">6 ký tự cuối</th>
          <th className="text-left">Búp bê</th>
          <th className="text-left">Lô</th>
          <th className="text-left">Trạng thái</th>
          <th className="text-left">Chủ</th>
          <th className="text-left">Ngày tạo</th>
        </tr>
      </thead>
      <tbody>
        {tokens.map((t) => (
          <tr
            key={t.id}
            className="border-b border-muc/10 hover:bg-hong-phan/30 cursor-pointer"
            onClick={() => onSelect(t.id)}
            data-testid={`token-row-${t.id}`}
          >
            <td className="py-2" onClick={(e) => e.stopPropagation()}>
              <input
                type="checkbox"
                checked={selected.has(t.id)}
                onChange={() => onToggleSelect(t.id)}
                aria-label={`Chọn mã ${t.tokenLast6}`}
                className="h-4 w-4 accent-hong-sen"
              />
            </td>
            <td className="py-2 font-mono text-muc">…{t.tokenLast6}</td>
            <td className="text-muc">{t.productName}</td>
            <td className="text-chu-phu">{t.batchLabel ?? '—'}</td>
            <td className="text-xs">{t.status}</td>
            <td className="text-chu-phu text-xs font-mono">{t.ownerEmailMasked ?? '—'}</td>
            <td className="text-chu-phu text-xs">{new Date(t.generatedAt).toLocaleString('vi-VN')}</td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}

export default function QrPage() {
  return (
    <Suspense fallback={null}>
      <PageInner />
    </Suspense>
  );
}