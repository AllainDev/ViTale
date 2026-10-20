'use client';

import { useEffect, useRef, useState } from 'react';
import { X } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import {
  adminPaymentsApi, formatMinor, OUTCOME_LABEL, type AdminPaymentEvent, type AdminPaymentOrder, type RefundQuote,
} from '@/lib/adminPayments';

export type PaymentAction =
  | { kind: 'grant'; order: AdminPaymentOrder }
  | { kind: 'refund'; order: AdminPaymentOrder }
  | { kind: 'assign'; event: AdminPaymentEvent }
  | { kind: 'resolve'; event: AdminPaymentEvent };

const TITLE: Record<PaymentAction['kind'], string> = {
  grant: 'Kích hoạt tay', refund: 'Đánh dấu đã hoàn tiền', assign: 'Gán giao dịch', resolve: 'Đánh dấu đã xử lý',
};

/**
 * V4-20: hộp thoại cho 4 hành động thanh toán — ghi chú bắt buộc (≤ 500 ký tự), mọi hành động ghi nhật ký thao tác.
 * Hoàn tiền: hiện số hoàn đề xuất (mục 11.1), ô "Thu hồi Premium" mặc định bật khi còn trong 14 ngày.
 */
export default function PaymentActionDialog({ action, onClose, onDone }: {
  action: PaymentAction;
  onClose: () => void;
  onDone: (message: string) => void;
}) {
  const [note, setNote] = useState('');
  const [assignBy, setAssignBy] = useState<'code' | 'email'>('code');
  const [target, setTarget] = useState('');
  const [quote, setQuote] = useState<RefundQuote | null>(null);
  const [revoke, setRevoke] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const firstField = useRef<HTMLInputElement & HTMLTextAreaElement>(null);

  useEffect(() => { firstField.current?.focus(); }, []);

  const refundCode = action.kind === 'refund' ? action.order.code : null;
  // FINDINGS V4-015: đơn đã hoàn (webhook PayPal) ⇒ hộp thoại chỉ để thu hồi Premium.
  const revokeOnly = action.kind === 'refund' && action.order.status === 'refunded';
  useEffect(() => {
    if (!refundCode) return;
    adminPaymentsApi.refundQuote(refundCode)
      .then((q) => { setQuote(q); setRevoke(revokeOnly || q.within14Days); })
      .catch((e) => setError(adminErrorText(e)));
  }, [refundCode, revokeOnly]);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape' && !busy) onClose(); };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [busy, onClose]);

  const trimmed = note.trim();
  const canSubmit = !busy && trimmed.length > 0 && trimmed.length <= 500 && (action.kind !== 'assign' || target.trim().length > 0)
    && (action.kind !== 'refund' || quote !== null);

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!canSubmit) return;
    setBusy(true);
    setError('');
    try {
      switch (action.kind) {
        case 'grant':
          await adminPaymentsApi.grant(action.order.code, trimmed);
          onDone(`Đã kích hoạt đơn ${action.order.code}.`);
          break;
        case 'refund':
          await adminPaymentsApi.refunded(action.order.code, trimmed, revoke);
          onDone(revokeOnly ? `Đã thu hồi Premium của đơn ${action.order.code}.`
            : `Đã đánh dấu hoàn tiền đơn ${action.order.code}${revoke ? ' và thu hồi Premium' : ''}.`);
          break;
        case 'assign': {
          const t = target.trim();
          const r = await adminPaymentsApi.assign(action.event.id, assignBy === 'code' ? { code: t, note: trimmed } : { email: t, note: trimmed }) as { code?: string };
          onDone(`Đã gán giao dịch và kích hoạt đơn ${r?.code ?? ''}.`);
          break;
        }
        case 'resolve':
          await adminPaymentsApi.resolve(action.event.id, trimmed);
          onDone('Đã đánh dấu giao dịch đã xử lý.');
          break;
      }
    } catch (err) {
      setError(adminErrorText(err));
      setBusy(false);
    }
  };

  const subject = 'order' in action
    ? `Đơn ${action.order.code} · ${action.order.email} · ${formatMinor(action.order.paidAmountMinor ?? action.order.amountMinor, action.order.currency)}`
    : `Giao dịch ${action.event.providerEventId} · ${OUTCOME_LABEL[action.event.outcome] ?? action.event.outcome}`
      + (action.event.amountMinor != null && action.event.currency ? ` · ${formatMinor(action.event.amountMinor, action.event.currency)}` : '');
  const field = 'w-full rounded-md border border-stone-300 px-2 py-1.5 text-sm focus:border-blue-500 focus:outline-none focus:ring-1 focus:ring-blue-300';

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4" role="dialog" aria-modal="true" aria-labelledby="payment-action-title">
      <form onSubmit={submit} className="w-full max-w-md space-y-4 rounded-2xl bg-white p-5 shadow-2xl">
        <div className="flex items-start justify-between gap-3">
          <div>
            <h2 id="payment-action-title" className="text-lg font-semibold text-muc">{revokeOnly ? 'Thu hồi Premium' : TITLE[action.kind]}</h2>
            <p className="mt-0.5 text-xs text-chu-phu">{subject}</p>
          </div>
          <button type="button" onClick={onClose} aria-label="Đóng" className="rounded p-1 text-chu-phu hover:bg-stone-100"><X size={18} /></button>
        </div>

        {action.kind === 'refund' && (
          <div className="space-y-2 rounded-lg bg-stone-50 p-3 text-sm" data-testid="refund-quote">
            {quote ? (
              <>
                <p>Đề xuất hoàn: <strong>{formatMinor(quote.amountMinor, quote.currency)}</strong> (đã dùng {quote.daysUsed} ngày)</p>
                <p className="text-xs text-chu-phu">{quote.within14Days ? 'Còn trong 14 ngày — hoàn phần ngày chưa dùng.' : 'Đã quá 14 ngày — theo chính sách không hoàn (trừ lỗi hệ thống / trả trùng / trả thừa).'}</p>
              </>
            ) : <p className="text-chu-phu">Đang tính số hoàn đề xuất…</p>}
            <label className="flex items-center gap-2">
              <input type="checkbox" checked={revoke} disabled={!quote || revokeOnly} onChange={(e) => setRevoke(e.target.checked)} />
              Thu hồi Premium của đơn này
            </label>
            <p className="text-xs text-chu-phu">
              {revokeOnly
                ? 'Đơn đã được hoàn ở PayPal. Xác nhận để thu hồi Premium của đơn; các đơn mua sau đơn này lùi hạn lại tương ứng.'
                : 'Hoàn ở PayPal (Refund) hoặc chuyển khoản lại từ tài khoản MB trước, rồi mới bấm xác nhận.'}
            </p>
          </div>
        )}

        {action.kind === 'assign' && (
          <fieldset className="space-y-2 text-sm">
            <legend className="mb-1 font-medium text-muc">Gán cho</legend>
            <div className="flex gap-4">
              <label className="flex items-center gap-1.5"><input type="radio" name="assign-by" checked={assignBy === 'code'} onChange={() => setAssignBy('code')} /> Mã đơn VTL…</label>
              <label className="flex items-center gap-1.5"><input type="radio" name="assign-by" checked={assignBy === 'email'} onChange={() => setAssignBy('email')} /> Email tài khoản</label>
            </div>
            <input ref={firstField} aria-label={assignBy === 'code' ? 'Mã đơn' : 'Email tài khoản'} value={target} onChange={(e) => setTarget(e.target.value)}
              placeholder={assignBy === 'code' ? 'VTLxxxxxxxx' : 'khach@example.com'} className={field} />
            {assignBy === 'email' && <p className="text-xs text-chu-phu">Khách chưa có đơn ⇒ tạo đơn mới cùng cổng với giao dịch rồi kích hoạt.</p>}
          </fieldset>
        )}

        <label className="block text-sm">
          <span className="mb-1 block font-medium text-muc">Ghi chú (bắt buộc)</span>
          <textarea ref={action.kind === 'assign' ? undefined : firstField} value={note} onChange={(e) => setNote(e.target.value)} maxLength={500} rows={3} className={field} />
        </label>

        {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-2 text-sm text-red-700">{error}</p>}

        <div className="flex justify-end gap-2">
          <button type="button" onClick={onClose} className="rounded-md border border-stone-300 px-3 py-1.5 text-sm hover:bg-stone-50">Huỷ</button>
          <button type="submit" disabled={!canSubmit}
            className="rounded-md bg-hong-sen px-3 py-1.5 text-sm font-semibold text-white hover:bg-hong-sen/90 disabled:opacity-40">
            {busy ? 'Đang xử lý…' : 'Xác nhận'}
          </button>
        </div>
      </form>
    </div>
  );
}
