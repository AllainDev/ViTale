'use client';

import { useEffect, useState } from 'react';
import { X } from 'lucide-react';
import { QRCodeSVG } from 'qrcode.react';
import { adminErrorText } from '../../../lib/adminApi';
import { adminQrApi, type QrTokenDetailDto } from '../../../lib/adminQr';
import { isQrRevoked, qrStatusBadgeClass, qrStatusLabel } from './qrStatus';

interface TokenDrawerProps {
  tokenId: string | null;
  onClose: () => void;
  onChanged: () => void;
  onTransfer?: (id: string, last6: string) => void;
}

/** V28: drawer chi tiết mã — lịch sử event, sửa note, thu hồi/khôi phục, xoá. */
export function TokenDrawer({ tokenId, onClose, onChanged, onTransfer }: TokenDrawerProps) {
  const [detail, setDetail] = useState<QrTokenDetailDto | null>(null);
  const [error, setError] = useState('');
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- tải chi tiết mã khi mở
    if (!tokenId) { setDetail(null); return; }
    setError('');
    setNote('');
    adminQrApi.getToken(tokenId)
      .then(setDetail)
      .catch((e) => setError(adminErrorText(e)));
  }, [tokenId]);

  if (!tokenId) return null;
  if (error) {
    return (
      <DrawerShell title="Chi tiết mã" onClose={onClose}>
        <p className="text-sm text-do-son">{error}</p>
      </DrawerShell>
    );
  }
  if (!detail) {
    return (
      <DrawerShell title="Chi tiết mã" onClose={onClose}>
        <p className="text-sm text-chu-phu">Đang tải…</p>
      </DrawerShell>
    );
  }

  const s = detail.token;
  const isRevoked = isQrRevoked(s.status);
  const canRestore = isRevoked;
  const canDelete = !s.isExported && !s.isPrinted && !s.claimedByTravelerId && !isRevoked;
  const canTransfer = !isRevoked && !!s.claimedByTravelerId;

  const callAction = async (label: string, action: () => Promise<unknown>) => {
    if (!confirm(`${label} mã này?`)) return;
    setBusy(true);
    try {
      await action();
      const fresh = await adminQrApi.getToken(tokenId);
      setDetail(fresh);
      onChanged();
    } catch (e) {
      setError(adminErrorText(e));
    } finally {
      setBusy(false);
    }
  };

  const onRevoke = () => {
    const reason = prompt('Lý do thu hồi?');
    if (!reason) return;
    void callAction('Thu hồi', () => adminQrApi.revokeToken(tokenId, reason));
  };
  const onRestore = () => void callAction('Khôi phục', () => adminQrApi.restoreToken(tokenId));
  const onDelete = () => void callAction('Xoá', () => adminQrApi.deleteToken(tokenId));
  const onSaveNote = async () => {
    setBusy(true);
    try {
      const fresh = await adminQrApi.updateToken(tokenId, { note });
      setDetail(fresh);
      onChanged();
    } catch (e) {
      setError(adminErrorText(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <DrawerShell title={`Mã …${s.tokenLast6}`} onClose={onClose}>
      <div className="mb-4 flex flex-col items-center gap-2">
        <QRCodeSVG value={s.qrUrl} size={200} level="M" includeMargin />
        <code className="break-all text-center text-xs text-chu-phu">{s.token}</code>
      </div>
      <dl className="grid grid-cols-2 gap-2 text-xs mb-4">
        <dt className="text-chu-phu">Búp bê</dt><dd>{s.productName}</dd>
        <dt className="text-chu-phu">Lô</dt><dd>{s.batchLabel ?? '—'}</dd>
        <dt className="text-chu-phu">Trạng thái</dt><dd><span className={qrStatusBadgeClass(s.status)}>{qrStatusLabel(s.status)}</span></dd>
        <dt className="text-chu-phu">Ngày tạo</dt><dd>{new Date(s.generatedAt).toLocaleString('vi-VN')}</dd>
        <dt className="text-chu-phu">Hết hạn</dt><dd>{s.expiresAt ? new Date(s.expiresAt).toLocaleString('vi-VN') : '—'}</dd>
        <dt className="text-chu-phu">Đã in</dt><dd>{s.isPrinted ? '✓' : '—'}</dd>
        <dt className="text-chu-phu">Đã xuất</dt><dd>{s.isExported ? '✓' : '—'}</dd>
        <dt className="text-chu-phu">Chủ</dt><dd className="break-all">{s.ownerEmail ?? '—'}</dd>
        <dt className="text-chu-phu">Kích hoạt lúc</dt><dd>{s.claimedAt ? new Date(s.claimedAt).toLocaleString('vi-VN') : '—'}</dd>
      </dl>

      <label className="block text-xs font-medium text-chu-phu mb-1">Ghi chú</label>
      <textarea
        value={note}
        onChange={(e) => setNote(e.target.value)}
        rows={2}
        className="w-full rounded-md border border-muc/20 px-2 py-1 text-sm mb-2"
        placeholder="(không có)"
      />
      <button type="button" onClick={onSaveNote} disabled={busy}
        className="rounded-md bg-hong-sen text-white px-3 py-1 text-xs font-semibold disabled:opacity-60">
        Lưu ghi chú
      </button>

      <h3 className="mt-5 mb-2 text-sm font-semibold text-muc">Lịch sử</h3>
      {detail.events.length === 0 ? (
        <p className="text-xs text-chu-phu">Chưa có sự kiện.</p>
      ) : (
        <ul className="space-y-1 text-xs">
          {detail.events.map((e) => (
            <li key={e.id} className="border-l-2 border-muc/20 pl-2">
              <span className="font-mono text-muc">{e.kind}</span>
              <span className="text-chu-phu ml-2">{new Date(e.createdAt).toLocaleString('vi-VN')}</span>
              {e.note && <div className="text-chu-phu">{e.note}</div>}
            </li>
          ))}
        </ul>
      )}

      <div className="flex gap-2 mt-5 pt-4 border-t border-muc/10">
        {!isRevoked && (
          <button type="button" onClick={onRevoke} disabled={busy}
            className="rounded-md bg-do-son text-white px-3 py-1.5 text-xs font-semibold disabled:opacity-60">
            Thu hồi
          </button>
        )}
        {canRestore && (
          <button type="button" onClick={onRestore} disabled={busy}
            className="rounded-md border border-muc/30 px-3 py-1.5 text-xs disabled:opacity-60">
            Khôi phục
          </button>
        )}
        {canDelete && (
          <button type="button" onClick={onDelete} disabled={busy}
            className="rounded-md border border-do-son text-do-son px-3 py-1.5 text-xs disabled:opacity-60">
            Xoá
          </button>
        )}
        {canTransfer && onTransfer && (
          <button type="button" disabled={busy}
            onClick={() => onTransfer(tokenId, s.tokenLast6)}
            className="rounded-md border border-muc/30 px-3 py-1.5 text-xs disabled:opacity-60">
            Chuyển chủ
          </button>
        )}
      </div>
    </DrawerShell>
  );
}

function DrawerShell({ title, onClose, children }: { title: string; onClose: () => void; children: React.ReactNode }) {
  return (
    <div className="fixed inset-0 z-50 bg-black/40 flex justify-end" role="dialog" aria-modal="true" aria-label={title}>
      <div className="w-full max-w-md h-full overflow-y-auto bg-white p-5 shadow-2xl">
        <header className="flex items-center justify-between mb-4">
          <h2 className="text-base font-semibold text-muc">{title}</h2>
          <button type="button" onClick={onClose} aria-label="Đóng" className="text-chu-phu hover:text-muc">
            <X size={18} />
          </button>
        </header>
        {children}
      </div>
    </div>
  );
}