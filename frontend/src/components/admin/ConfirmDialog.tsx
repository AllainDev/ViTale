'use client';

import { useEffect, useRef, useState } from 'react';
import { X } from 'lucide-react';

/** V16: modal xác nhận — có/không cần lý do & xác nhận bằng chuỗi (anonymize). */
export default function ConfirmDialog({ open, title, message, reasonLabel, requireReason, requireText, confirmLabel = 'Xác nhận', cancelLabel = 'Huỷ', danger, onCancel, onConfirm }: {
  open: boolean;
  title: string;
  message: string;
  reasonLabel?: string;
  requireReason?: boolean;
  requireText?: string;
  confirmLabel?: string;
  cancelLabel?: string;
  danger?: boolean;
  onCancel: () => void;
  onConfirm: (reason: string) => void;
}) {
  const [reason, setReason] = useState('');
  const [typed, setTyped] = useState('');
  const cancelRef = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- reset ô nhập mỗi lần mở hộp thoại
    if (open) { setReason(''); setTyped(''); cancelRef.current?.focus(); }
  }, [open]);

  useEffect(() => {
    if (!open) return;
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') onCancel(); };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [open, onCancel]);

  if (!open) return null;
  const canConfirm = (!requireReason || reason.trim().length > 0) && (!requireText || typed === requireText);
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4" role="dialog" aria-modal="true" aria-labelledby="confirm-dialog-title">
      <div className="w-full max-w-md rounded-2xl bg-white shadow-2xl">
        <header className="flex items-center justify-between border-b border-stone-200 px-5 py-3">
          <h2 id="confirm-dialog-title" className="font-semibold text-muc">{title}</h2>
          <button type="button" onClick={onCancel} aria-label="Đóng" className="text-chu-phu hover:text-muc"><X size={18} /></button>
        </header>
        <div className="space-y-3 px-5 py-4 text-sm text-stone-700">
          <p>{message}</p>
          {reasonLabel && (
            <div>
              <label htmlFor="confirm-reason" className="mb-1 block text-xs font-medium text-muc">{reasonLabel}{requireReason && ' *'}</label>
              <textarea id="confirm-reason" rows={2} value={reason} onChange={e => setReason(e.target.value)}
                className="w-full rounded-md border border-stone-300 px-2 py-1.5 focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-300" />
            </div>
          )}
          {requireText && (
            <div>
              <label htmlFor="confirm-typed" className="mb-1 block text-xs font-medium text-muc">Gõ chính xác {requireText} để tiếp tục *</label>
              <input id="confirm-typed" type="text" value={typed} onChange={e => setTyped(e.target.value)}
                className="w-full rounded-md border border-stone-300 px-2 py-1.5 font-mono text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-300" />
            </div>
          )}
        </div>
        <footer className="flex justify-end gap-2 border-t border-stone-200 px-5 py-3">
          <button ref={cancelRef} type="button" onClick={onCancel}
            className="rounded-md border border-stone-300 px-4 py-1.5 text-sm hover:bg-stone-50">{cancelLabel}</button>
          <button type="button" onClick={() => onConfirm(reason.trim())} disabled={!canConfirm}
            className={'rounded-md px-4 py-1.5 text-sm font-semibold text-white disabled:opacity-60 ' +
              (danger ? 'bg-do-son hover:opacity-90' : 'bg-hong-sen hover:opacity-90')}>
            {confirmLabel}
          </button>
        </footer>
      </div>
    </div>
  );
}