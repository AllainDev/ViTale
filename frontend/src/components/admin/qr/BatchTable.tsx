'use client';

import type { QrBatchSummaryDto } from '@/lib/adminQr';

interface BatchTableProps {
  batches: QrBatchSummaryDto[];
}

/** V28: bảng lô mã — cột Búp bê, Tên lô, Số mã, Ngày tạo. */
export function BatchTable({ batches }: BatchTableProps) {
  if (batches.length === 0) {
    return <p className="text-sm text-chu-phu text-center py-6">Chưa có lô mã nào.</p>;
  }
  return (
    <table className="w-full text-sm">
      <thead className="text-chu-phu border-b border-muc/15">
        <tr>
          <th className="text-left py-2 font-medium">Búp bê</th>
          <th className="text-left">Tên lô</th>
          <th className="text-right">Số mã</th>
          <th className="text-right">Còn / Đã dùng / Thu hồi</th>
          <th className="text-left">Ngày tạo</th>
        </tr>
      </thead>
      <tbody>
        {batches.map((b) => (
          <tr key={b.id} className="border-b border-muc/10 hover:bg-hong-phan/30">
            <td className="py-2 text-muc">{b.productName}</td>
            <td className="text-muc">{b.label}</td>
            <td className="text-right text-muc font-mono">{b.totalCount}</td>
            <td className="text-right text-chu-phu text-xs">
              {b.available} / {b.claimed} / {b.revoked}
            </td>
            <td className="text-chu-phu text-xs">
              {new Date(b.createdAt).toLocaleString('vi-VN')}
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}