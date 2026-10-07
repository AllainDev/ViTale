'use client';

import { Download } from 'lucide-react';
import type { QrBatchSummaryDto } from '../../../lib/adminQr';

interface BatchTableProps {
  batches: QrBatchSummaryDto[];
  /** Bấm vào lô ⇒ xem các mã của lô. */
  onOpen: (batch: QrBatchSummaryDto) => void;
  onExport: (batch: QrBatchSummaryDto) => void;
}

/** V3-02: bảng lô — tiến độ "đã kích hoạt / tổng", bấm để xem mã, tải ZIP cả lô. */
export function BatchTable({ batches, onOpen, onExport }: BatchTableProps) {
  if (batches.length === 0) return <p className="py-6 text-center text-sm text-chu-phu">Chưa có lô mã nào.</p>;
  return (
    <div className="overflow-x-auto">
      <table className="w-full text-sm">
        <thead className="border-b border-muc/15 text-left text-chu-phu">
          <tr>
            <th className="py-2 pr-3 font-medium">Tên lô</th>
            <th className="pr-3 font-medium">Búp bê</th>
            <th className="pr-3 font-medium">Đã kích hoạt / tổng</th>
            <th className="pr-3 text-right font-medium">Còn trống · Thu hồi</th>
            <th className="pr-3 font-medium">Ngày tạo</th>
            <th className="font-medium"><span className="sr-only">Thao tác</span></th>
          </tr>
        </thead>
        <tbody>
          {batches.map((b) => {
            const pct = b.totalCount > 0 ? Math.round((b.claimed / b.totalCount) * 100) : 0;
            return (
              <tr key={b.id} className="border-b border-muc/10 hover:bg-hong-phan/30">
                <td className="py-2 pr-3">
                  <button type="button" onClick={() => onOpen(b)} className="text-left font-medium text-muc hover:underline">
                    {b.label}
                  </button>
                </td>
                <td className="pr-3 text-muc">{b.productName}</td>
                <td className="pr-3">
                  <div className="flex items-center gap-2">
                    <div className="h-1.5 w-28 overflow-hidden rounded-full bg-muc/10" role="progressbar"
                      aria-valuenow={b.claimed} aria-valuemin={0} aria-valuemax={b.totalCount}
                      aria-label={`Đã kích hoạt ${b.claimed} trên ${b.totalCount}`}>
                      <div className="h-full rounded-full bg-hong-sen" style={{ width: `${pct}%` }} />
                    </div>
                    <span className="font-mono text-xs tabular-nums text-muc">{b.claimed}/{b.totalCount}</span>
                  </div>
                </td>
                <td className="pr-3 text-right text-xs tabular-nums text-chu-phu">{b.available} · {b.revoked}</td>
                <td className="pr-3 text-xs text-chu-phu">{new Date(b.createdAt).toLocaleString('vi-VN')}</td>
                <td className="text-right">
                  <button type="button" onClick={() => onExport(b)} aria-label={`Tải ZIP lô ${b.label}`}
                    className="inline-flex items-center gap-1 rounded-md border border-muc/20 px-2 py-1 text-xs text-muc hover:bg-hong-phan/30">
                    <Download size={12} /> ZIP
                  </button>
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}
