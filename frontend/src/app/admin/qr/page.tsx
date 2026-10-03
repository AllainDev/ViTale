'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';
import { Suspense } from 'react';
import { useSearchParams } from 'next/navigation';
import { QrCode } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { AdminPagination } from '@/components/admin/AdminPagination';
import { BatchTable } from '@/components/admin/qr/BatchTable';
import { TokenTable, type QrTokenRow } from '@/components/admin/qr/TokenTable';
import { adminQrApi, type QrBatchSummaryDto, type QrTokenSummaryDto } from '@/lib/adminQr';
import { useAdminPaging } from '@/hooks/useAdminPaging';
import { request } from '@/lib/api';

type Tab = 'batches' | 'tokens';

function PageInner() {
  const params = useSearchParams();
  const [tab, setTab] = useState<Tab>((params.get('tab') as Tab) === 'tokens' ? 'tokens' : 'batches');
  const { page, pageSize, setPage } = useAdminPaging();
  const [batches, setBatches] = useState<QrBatchSummaryDto[]>([]);
  const [tokens, setTokens] = useState<QrTokenSummaryDto[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const isReady = useMemo(() => batches.length > 0 || tokens.length > 0, [batches, tokens]);

  const load = useCallback(async (which: Tab) => {
    setLoading(true);
    setError('');
    try {
      if (which === 'batches') {
        const res = await adminQrApi.listBatches();
        setBatches(res.items);
      } else {
        const res = await adminQrApi.listTokens();
        setTokens(res.items);
      }
    } catch (err) {
      setError(adminErrorText(err));
    } finally {
      setLoading(false);
    }
  }, []);

  // eslint-disable-next-line react-hooks/set-state-in-effect -- fetch khi mount + đổi tab
  useEffect(() => {
    void load(tab);
  }, [tab, load]);

  return (
    <section className="px-6 py-8 md:px-10 md:py-12 max-w-[1280px] mx-auto">
      <header className="flex flex-wrap items-center gap-3 mb-6">
        <QrCode className="h-6 w-6 text-hong-sen" aria-hidden="true" />
        <h1 className="jn-h1 font-heading text-muc">Mã QR</h1>
        <span className="jn-meta text-chu-phu ml-2">D15</span>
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

      {loading && (
        <p className="text-chu-phu text-sm">Đang tải…</p>
      )}

      {!loading && !error && !isReady && (
        <div className="glass rounded-2xl border border-muc/10 p-8 text-chu-phu">
          {tab === 'batches'
            ? 'Chưa có lô mã nào. Tạo lô mới từ trang Búp bê.'
            : 'Chưa có mã nào trong hệ thống.'}
        </div>
      )}

      {tab === 'batches' && batches.length > 0 && (
        <table className="w-full text-sm">
          <thead className="text-chu-phu">
            <tr>
              <th className="text-left py-2">Búp bê</th>
              <th className="text-left">Tên lô</th>
              <th className="text-right">Số mã</th>
              <th className="text-right">Còn trống / Đã kích hoạt / Thu hồi</th>
              <th className="text-left">Ngày tạo</th>
            </tr>
          </thead>
          <tbody>
            {batches.map((b) => (
              <tr key={b.id} className="border-t border-muc/10">
                <td className="py-2">{b.productName}</td>
                <td>{b.label}</td>
                <td className="text-right">{b.totalCount}</td>
                <td className="text-right">{b.available} / {b.claimed} / {b.revoked}</td>
                <td>{new Date(b.createdAt).toLocaleString('vi-VN')}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}

      {tab === 'tokens' && tokens.length > 0 && (
        <p className="text-sm text-chu-phu">{tokens.length} mã (TODO: render bảng).</p>
      )}

      {/* V29: phân trang thống nhất cho cả 2 tab. */}
      <AdminPagination
        page={page}
        pageSize={pageSize}
        total={tab === 'batches' ? batches.length : tokens.length}
        onChange={setPage}
      />
    </section>
  );
}

export default function QrPage() {
  return (
    <Suspense fallback={null}>
      <PageInner />
    </Suspense>
  );
}

/** Map DTO backend → row cho TokenTable (bỏ field không dùng ở bảng). */
function toRow(t: QrTokenSummaryDto): QrTokenRow {
  const status = (['available', 'expired', 'revoked'].includes(t.status) ? t.status : 'claimed') as QrTokenRow['status'];
  return {
    id: t.id,
    tokenLast6: t.tokenLast6,
    productName: t.productName,
    batchLabel: t.batchLabel,
    status,
    isPrinted: t.isPrinted,
    isExported: t.isExported,
    ownerEmailMasked: t.ownerEmailMasked,
    generatedAt: t.generatedAt,
  };
}