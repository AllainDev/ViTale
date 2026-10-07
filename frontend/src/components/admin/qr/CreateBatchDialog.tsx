'use client';

import { useEffect, useRef, useState } from 'react';
import { X } from 'lucide-react';
import { adminQrApi } from '@/lib/adminQr';
import { adminErrorText } from '@/lib/adminApi';

interface CreateBatchDialogProps {
  open: boolean;
  productId: string;
  productName: string;
  onClose: () => void;
  onCreated: () => void;
}

/** V28: dialog tạo lô mã mới — nhập số lượng + nhãn. */
export function CreateBatchDialog({ open, productId, productName, onClose, onCreated }: CreateBatchDialogProps) {
  const [count, setCount] = useState(50);
  const [label, setLabel] = useState('');
  const [note, setNote] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const submitRef = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    if (open) {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- reset form khi mở
      setCount(50);
      setLabel('');
      setNote('');
      setError('');
      submitRef.current?.focus();
    }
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
      await adminQrApi.createBatch(productId, count, label || undefined, note || undefined);
      onCreated();
      onClose();
    } catch (e) {
      setError(adminErrorText(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4" role="dialog" aria-modal="true" aria-labelledby="create-batch-title">
      <div className="w-full max-w-md rounded-2xl bg-white shadow-2xl">
        <header className="flex items-center justify-between border-b border-stone-200 px-5 py-3">
          <h2 id="create-batch-title" className="font-semibold text-muc">Tạo lô mã — {productName}</h2>
          <button type="button" onClick={onClose} aria-label="Đóng" className="text-chu-phu hover:text-muc"><X size={18} /></button>
        </header>
        <div className="space-y-3 px-5 py-4 text-sm">
          <div>
            <label htmlFor="batch-count" className="mb-1 block text-xs font-medium text-muc">Số mã (1–1000) *</label>
            <input id="batch-count" type="number" min={1} max={1000} value={count}
              onChange={(e) => setCount(Number(e.target.value))}
              className="w-full rounded-md border border-stone-300 px-2 py-1.5" />
          </div>
          <div>
            <label htmlFor="batch-label" className="mb-1 block text-xs font-medium text-muc">Tên lô</label>
            <input id="batch-label" type="text" value={label}
              onChange={(e) => setLabel(e.target.value)}
              placeholder="(tự sinh: Lô yyyyMMdd-HHmm)"
              className="w-full rounded-md border border-stone-300 px-2 py-1.5" />
          </div>
          <div>
            <label htmlFor="batch-note" className="mb-1 block text-xs font-medium text-muc">Ghi chú</label>
            <textarea id="batch-note" rows={2} value={note}
              onChange={(e) => setNote(e.target.value)}
              className="w-full rounded-md border border-stone-300 px-2 py-1.5" />
          </div>
          {error && <p className="text-xs text-do-son">{error}</p>}
        </div>
        <footer className="flex justify-end gap-2 border-t border-stone-200 px-5 py-3">
          <button type="button" onClick={onClose}
            className="rounded-md border border-stone-300 px-4 py-1.5 text-sm">Huỷ</button>
          <button ref={submitRef} type="button" onClick={onSubmit} disabled={busy || count < 1 || count > 1000}
            className="rounded-md bg-hong-sen text-white px-4 py-1.5 text-sm font-semibold disabled:opacity-60">
            {busy ? 'Đang tạo…' : 'Tạo lô'}
          </button>
        </footer>
      </div>
    </div>
  );
}