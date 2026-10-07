'use client';

import { useEffect, useRef, useState } from 'react';
import { X } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { adminQrApi } from '@/lib/adminQr';

interface TransferDialogProps {
  open: boolean;
  tokenId: string;
  tokenLast6: string;
  onClose: () => void;
  onTransferred: () => void;
}

/** V28: dialog chuyển chủ mã cho tài khoản khác (theo email). */
export function TransferDialog({ open, tokenId, tokenLast6, onClose, onTransferred }: TransferDialogProps) {
  const [email, setEmail] = useState('');
  const [reason, setReason] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const submitRef = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- reset form khi mở
    if (open) { setEmail(''); setReason(''); setError(''); submitRef.current?.focus(); }
  }, [open]);

  useEffect(() => {
    if (!open) return;
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') onClose(); };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [open, onClose]);

  if (!open) return null;

  const onSubmit = async () => {
    setBusy(true);
    setError('');
    try {
      await adminQrApi.transferToken(tokenId, email, reason);
      onTransferred();
      onClose();
    } catch (e) {
      setError(adminErrorText(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4" role="dialog" aria-modal="true" aria-labelledby="transfer-title">
      <div className="w-full max-w-md rounded-2xl bg-white shadow-2xl">
        <header className="flex items-center justify-between border-b border-stone-200 px-5 py-3">
          <h2 id="transfer-title" className="font-semibold text-muc">Chuyển mã …{tokenLast6}</h2>
          <button type="button" onClick={onClose} aria-label="Đóng" className="text-chu-phu hover:text-muc"><X size={18} /></button>
        </header>
        <div className="space-y-3 px-5 py-4 text-sm">
          <p className="text-xs text-chu-phu">Chuyển mã đang có chủ sang tài khoản khác. Hành động này không thể hoàn tác.</p>
          <div>
            <label htmlFor="transfer-email" className="mb-1 block text-xs font-medium text-muc">Email tài khoản nhận *</label>
            <input id="transfer-email" type="email" value={email}
              onChange={(e) => setEmail(e.target.value)}
              className="w-full rounded-md border border-stone-300 px-2 py-1.5" />
          </div>
          <div>
            <label htmlFor="transfer-reason" className="mb-1 block text-xs font-medium text-muc">Lý do *</label>
            <textarea id="transfer-reason" rows={2} value={reason}
              onChange={(e) => setReason(e.target.value)}
              className="w-full rounded-md border border-stone-300 px-2 py-1.5" />
          </div>
          {error && <p className="text-xs text-do-son">{error}</p>}
        </div>
        <footer className="flex justify-end gap-2 border-t border-stone-200 px-5 py-3">
          <button type="button" onClick={onClose}
            className="rounded-md border border-stone-300 px-4 py-1.5 text-sm">Huỷ</button>
          <button ref={submitRef} type="button" onClick={onSubmit}
            disabled={busy || !email.trim() || !reason.trim()}
            className="rounded-md bg-hong-sen text-white px-4 py-1.5 text-sm font-semibold disabled:opacity-60">
            {busy ? 'Đang chuyển…' : 'Chuyển'}
          </button>
        </footer>
      </div>
    </div>
  );
}