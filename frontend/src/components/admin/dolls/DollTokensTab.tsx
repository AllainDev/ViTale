'use client';

import { useState } from 'react';
import Link from 'next/link';
import type { DollAdminDetail } from '@/lib/adminDolls';
import { CreateBatchDialog } from '@/components/admin/qr/CreateBatchDialog';
import { QR_STATUSES, qrStatusBadgeClass, qrStatusLabel } from '@/components/admin/qr/qrStatus';

interface Props {
  doll: DollAdminDetail;
  onGoToModel: () => void;
  /** Đếm trạng thái thay đổi (tạo lô) ⇒ tải lại đầu trang. */
  onCountsChanged: () => void;
}

/** V3-02 (E8): chỉ còn tóm tắt — quản lý mã ở MỘT nơi là trang Mã QR. */
export default function DollTokensTab({ doll, onGoToModel, onCountsChanged }: Props) {
  const canMint = !!doll.model?.hasFile && !doll.isDeleted;
  const [creating, setCreating] = useState(false);
  const [notice, setNotice] = useState('');

  return (
    <div className="space-y-4 rounded-xl border border-gray-200 bg-white p-5 shadow-sm">
      <ul className="grid grid-cols-2 gap-3 sm:grid-cols-4" aria-label="Số mã theo trạng thái">
        {QR_STATUSES.map((s) => (
          <li key={s} className="rounded-lg border border-gray-200 px-3 py-2">
            <span className="block text-xl font-semibold tabular-nums text-muc">{doll.tokens[s]}</span>
            <span className={qrStatusBadgeClass(s)}>{qrStatusLabel(s)}</span>
          </li>
        ))}
      </ul>

      {notice && <p role="status" className="rounded-md border border-emerald-200 bg-emerald-50 p-3 text-sm text-emerald-800">{notice}</p>}

      {!canMint && (
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-900">
          <span>Cần gắn model đã có file trước khi tạo mã QR.</span>
          <button type="button" onClick={onGoToModel} className="rounded-md bg-amber-600 px-3 py-1.5 font-semibold text-white">Sang tab Model 3D</button>
        </div>
      )}

      <div className="flex flex-wrap gap-2">
        <Link href={`/admin/qr?productId=${doll.productId}&tab=tokens`}
          className="rounded-md bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700">
          Quản lý mã của búp bê này
        </Link>
        <button type="button" onClick={() => setCreating(true)} disabled={!canMint}
          className="rounded-md border border-gray-300 bg-white px-4 py-2 text-sm text-muc hover:bg-gray-50 disabled:opacity-50">
          Tạo lô mới
        </button>
      </div>

      {creating && (
        <CreateBatchDialog open productId={doll.productId} productName={doll.name}
          onClose={() => setCreating(false)}
          onCreated={() => { setNotice('Đã tạo lô mới.'); onCountsChanged(); }} />
      )}
    </div>
  );
}
