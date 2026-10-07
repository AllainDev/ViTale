'use client';

import { Download, Printer, X } from 'lucide-react';
import { adminQrApi } from '../../../lib/adminQr';
import { adminErrorText } from '../../../lib/adminApi';

interface BulkBarProps {
  selectedIds: string[];
  onClear: () => void;
  onChanged: () => void;
  onNotify: (msg: string, isError?: boolean) => void;
}

/** V28: thanh thao tác hàng loạt — xuất ZIP / đánh dấu đã in / thu hồi. */
export function BulkBar({ selectedIds, onClear, onChanged, onNotify }: BulkBarProps) {
  if (selectedIds.length === 0) return null;

  const onRevoke = async () => {
    const reason = prompt(`Lý do thu hồi ${selectedIds.length} mã?`);
    if (!reason) return;
    try {
      const res = await adminQrApi.bulkRevoke(selectedIds, reason);
      onNotify(`Đã thu hồi ${res.succeeded}/${res.totalRequested} mã (${res.skipped} bỏ qua).`);
      onChanged();
      onClear();
    } catch (e) { onNotify(adminErrorText(e), true); }
  };

  const onPrint = async () => {
    try {
      const res = await adminQrApi.bulkPrint(selectedIds);
      onNotify(`Đã đánh dấu in ${res.succeeded}/${res.totalRequested} mã (${res.skipped} bỏ qua).`);
      onChanged();
      onClear();
    } catch (e) { onNotify(adminErrorText(e), true); }
  };

  const onExport = async () => {
    try {
      const blob = await adminQrApi.exportZip({ tokenIds: selectedIds });
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `vitale-qr-selection-${Date.now()}.zip`;
      a.click();
      URL.revokeObjectURL(url);
      onNotify(`Đã tải ZIP ${selectedIds.length} mã.`);
      onClear();
    } catch (e) { onNotify(adminErrorText(e), true); }
  };

  return (
    <div className="flex items-center gap-2 mb-4 p-3 bg-hong-phan/20 rounded-xl border border-hong-sen/30">
      <span className="text-sm font-semibold text-muc">{selectedIds.length} mã đã chọn</span>
      <button type="button" onClick={onExport}
        className="flex items-center gap-1 rounded-md bg-hong-sen text-white px-3 py-1.5 text-xs font-semibold">
        <Download size={14} /> Xuất ZIP
      </button>
      <button type="button" onClick={onPrint}
        className="flex items-center gap-1 rounded-md border border-muc/30 px-3 py-1.5 text-xs">
        <Printer size={14} /> Đánh dấu đã in
      </button>
      <button type="button" onClick={onRevoke}
        className="rounded-md border border-do-son text-do-son px-3 py-1.5 text-xs">
        Thu hồi
      </button>
      <button type="button" onClick={onClear} aria-label="Bỏ chọn" className="ml-auto text-chu-phu hover:text-muc">
        <X size={16} />
      </button>
    </div>
  );
}