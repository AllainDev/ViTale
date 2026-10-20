'use client';

import { useCallback, useEffect, useState } from 'react';
import Link from 'next/link';
import { adminFetch, AdminApiError, adminErrorText } from '@/lib/adminApi';
import { REQUEST_STATUS_LABEL, REQUEST_TYPE_LABEL, formatAgeHours, statusChipClass } from './requestLabels';

interface EventDto {
  id?: string;
  kind: 'created' | 'status' | 'assigned' | 'note' | 'email';
  fromStatus?: string | null;
  toStatus?: string | null;
  body?: string | null;
  staffName?: string | null;
  createdAt: string;
}

export interface RequestDetail {
  id: string;
  code: string;
  type: string;
  status: string;
  name: string;
  email: string;
  productName?: string | null;
  quantity?: number | null;
  assigneeName?: string | null;
  assigneeStaffId?: string | null;
  createdAt: string;
  updatedAt: string;
  ageHours: number;
  phone?: string | null;
  contactChannel: string;
  language: string;
  message: string;
  deliveryPlace?: string | null;
  desiredDate?: string | null;
  accountEmail?: string | null;
  travelerId?: string | null;
  accountUserId?: string | null;
  events: EventDto[];
  allowedNextStatuses: string[];
}

const TERMINAL = new Set(['Delivered', 'Cancelled', 'Closed']);

export default function RequestDrawer({ id, currentStaffId, onClose, onChanged }: {
  id: string;
  currentStaffId: string;
  onClose: () => void;
  onChanged?: () => void;
}) {
  const [detail, setDetail] = useState<RequestDetail | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [statusNote, setStatusNote] = useState('');
  const [note, setNote] = useState('');
  // Mốc 'bây giờ' cho cột "cách đây" — cố định lúc mở ngăn kéo (không gọi Date.now() khi render).
  const [ageNow] = useState(() => Date.now());

  const load = useCallback(async () => {
    try {
      setError('');
      setDetail(await adminFetch<RequestDetail>(`/admin/requests/${id}`));
    } catch (err) {
      setError(adminErrorText(err));
    }
  }, [id]);

  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải chi tiết phiếu khi mount
  useEffect(() => { void load(); }, [load]);

  const run = useCallback(async (path: string, body?: unknown) => {
    setBusy(true); setError('');
    try {
      const next = await adminFetch<RequestDetail>(`/admin/requests/${id}/${path}`, body !== undefined ? { method: 'POST', json: body } : { method: 'POST' });
      setDetail(next);
      onChanged?.();
    } catch (err) {
      if (err instanceof AdminApiError) setError(adminErrorText(err)); else setError(adminErrorText(err));
    } finally { setBusy(false); }
  }, [id, onChanged]);

  if (error && !detail) {
    return (
      <div className="fixed inset-0 z-50 flex justify-end bg-black/50" onClick={onClose}>
        <aside className="w-full max-w-md bg-white p-6 shadow-xl" onClick={e => e.stopPropagation()}>
          <p role="alert" className="text-sm text-red-700">{error}</p>
          <button type="button" onClick={onClose} className="mt-4 text-sm text-muc hover:underline">Đóng</button>
        </aside>
      </div>
    );
  }
  if (!detail) {
    return (
      <div className="fixed inset-0 z-50 flex justify-end bg-black/50" onClick={onClose}>
        <aside className="w-full max-w-md bg-white p-6 shadow-xl" onClick={e => e.stopPropagation()}>
          <p className="text-sm text-chu-phu">Đang tải…</p>
        </aside>
      </div>
    );
  }

  const waDigits = detail.contactChannel === 'whatsapp' && detail.phone ? detail.phone.replace(/\D/g, '') : '';
  const showStaffInput = detail.allowedNextStatuses.length > 0;
  const isTerminal = TERMINAL.has(detail.status);

  return (
    <div className="fixed inset-0 z-50 flex justify-end bg-black/50" onClick={onClose}>
      <aside className="flex h-full w-full max-w-md flex-col overflow-y-auto bg-white shadow-xl" onClick={e => e.stopPropagation()}>
        <header className="sticky top-0 z-10 flex items-center justify-between border-b border-stone-200 bg-white p-4">
          <div>
            <p className="font-mono text-xs text-chu-phu">{detail.code}</p>
            <div className="mt-1 flex items-center gap-2">
              <span className="text-sm font-semibold text-muc">{REQUEST_TYPE_LABEL[detail.type] ?? detail.type}</span>
              <span className={`inline-flex rounded-full px-2 py-0.5 text-[11px] font-semibold ring-1 ${statusChipClass(detail.status)}`}>{REQUEST_STATUS_LABEL[detail.status] ?? detail.status}</span>
            </div>
          </div>
          <button type="button" onClick={onClose} className="rounded-full p-2 text-chu-phu hover:bg-stone-100">✕</button>
        </header>

        <section className="space-y-4 p-4 text-sm">
          <div className="rounded-xl border border-stone-200 bg-stone-50 p-3">
            <p className="text-xs font-semibold text-chu-phu">Khách</p>
            <p className="mt-1 font-semibold text-muc">{detail.name}</p>
            <p className="text-chu-phu">{detail.email} · {detail.language.toUpperCase()}</p>
            <div className="mt-1.5 flex flex-wrap gap-x-3 gap-y-1 text-xs">
              <a href={`mailto:${detail.email}?subject=Re: ${encodeURIComponent(detail.code)}`} className="text-blue-700 hover:underline">Email</a>
              {detail.phone && <a href={`tel:${detail.phone}`} className="text-blue-700 hover:underline">Gọi {detail.phone}</a>}
              {waDigits && <a href={`https://wa.me/${waDigits}`} target="_blank" rel="noreferrer" className="text-blue-700 hover:underline">WhatsApp</a>}
              {detail.contactChannel === 'zalo' && detail.phone && (
                <button type="button" onClick={() => void navigator.clipboard.writeText(detail.phone!)} className="text-blue-700 hover:underline">Sao chép số Zalo</button>
              )}
            </div>
          </div>

          {detail.type === 'Order' && (
            <div className="rounded-xl border border-amber-200/60 bg-amber-50/40 p-3">
              <p className="text-xs font-semibold text-chu-phu">Đặt mua búp bê</p>
              <p>Búp bê: <strong>{detail.productName ?? '—'}</strong></p>
              {detail.quantity != null && <p>Số lượng: {detail.quantity}</p>}
              {detail.deliveryPlace && <p>Nơi nhận: {detail.deliveryPlace}</p>}
              {detail.desiredDate && <p>Ngày mong muốn: {detail.desiredDate}</p>}
            </div>
          )}

          {detail.type === 'AccountSupport' && (
            <div className="rounded-xl border border-blue-200/60 bg-blue-50/40 p-3">
              <p className="text-xs font-semibold text-chu-phu">Hỗ trợ tài khoản</p>
              <p>Email tài khoản: {detail.accountEmail ?? '—'}</p>
              {detail.accountUserId && (
                <Link href={`/admin/users/detail?id=${detail.accountUserId}`} className="text-blue-700 hover:underline">Mở hồ sơ người dùng →</Link>
              )}
            </div>
          )}

          <div className="rounded-xl border border-stone-200 bg-white p-3">
            <p className="text-xs font-semibold text-chu-phu">Lời nhắn</p>
            <p className="mt-1 whitespace-pre-wrap text-muc">{detail.message}</p>
          </div>

          <div className="flex items-center gap-2 text-xs text-chu-phu">
            <span>Người xử lý: <strong>{detail.assigneeName ?? 'Chưa ai'}</strong></span>
            {detail.assigneeStaffId === currentStaffId ? (
              <button type="button" disabled={busy} onClick={() => void run('assign', { staffId: null })}
                className="rounded border border-stone-300 px-2 py-0.5 hover:bg-stone-100 disabled:opacity-60">Bỏ nhận</button>
            ) : (
              <button type="button" disabled={busy} onClick={() => void run('assign', { staffId: currentStaffId })}
                className="rounded border border-blue-300 px-2 py-0.5 text-blue-700 hover:bg-blue-50 disabled:opacity-60">Nhận phiếu</button>
            )}
          </div>

          {showStaffInput && (
            <div className="rounded-xl border border-stone-200 bg-white p-3">
              <p className="text-xs font-semibold text-chu-phu">Đổi trạng thái</p>
              <textarea value={statusNote} onChange={e => setStatusNote(e.target.value)} rows={2}
                placeholder="Ghi chú (tuỳ chọn)"
                className="mt-2 w-full rounded-md border border-stone-300 px-2 py-1.5 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-300 focus:outline-none" />
              <div className="mt-2 flex flex-wrap gap-1.5">
                {detail.allowedNextStatuses.map(s => (
                  <button key={s} type="button" disabled={busy}
                    onClick={() => { if (s === 'Cancelled' && !window.confirm('Huỷ phiếu này?')) return; void run('status', { status: s, note: statusNote || null }); }}
                    className={`rounded-md px-3 py-1.5 text-xs font-semibold ring-1 ${s === 'Cancelled' ? 'bg-do-son/10 text-do-son ring-do-son/30' : statusChipClass(s)}`}>
                    {REQUEST_STATUS_LABEL[s] ?? s}
                  </button>
                ))}
              </div>
            </div>
          )}

          <div className="rounded-xl border border-stone-200 bg-white p-3">
            <p className="text-xs font-semibold text-chu-phu">Ghi chú nội bộ</p>
            <textarea value={note} onChange={e => setNote(e.target.value)} rows={2}
              placeholder="Nhập ghi chú…"
              className="mt-2 w-full rounded-md border border-stone-300 px-2 py-1.5 text-sm focus:border-blue-500 focus:ring-1 focus:ring-blue-300 focus:outline-none" />
            <button type="button" disabled={busy || note.trim().length === 0}
              onClick={async () => { await run('notes', { body: note.trim() }); setNote(''); }}
              className="mt-2 rounded-md bg-hong-sen px-3 py-1.5 text-xs font-semibold text-white hover:opacity-90 disabled:opacity-60">Lưu ghi chú</button>
          </div>

          {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-2 text-xs text-red-700">{error}</p>}

          <div>
            <p className="mb-2 text-xs font-semibold text-chu-phu">Dòng thời gian</p>
            <ol className="space-y-2">
              {[...detail.events].reverse().map((ev, i) => (
                <li key={i} className="flex gap-2 border-l-2 border-stone-200 pl-3 text-xs">
                  <div>
                    <p className="text-muc">
                      {ev.kind === 'status' && `Đổi ${REQUEST_STATUS_LABEL[ev.fromStatus ?? ''] ?? ev.fromStatus} → ${REQUEST_STATUS_LABEL[ev.toStatus ?? ''] ?? ev.toStatus}`}
                      {ev.kind === 'assigned' && (ev.body === 'Chuang' || ev.body === 'unassigned' ? 'Bỏ nhận' : `Gán ${ev.staffName ?? ''}`)}
                      {ev.kind === 'note' && `Ghi chú: ${ev.body}`}
                      {ev.kind === 'email' && 'Email xác nhận đã gửi'}
                      {ev.kind === 'created' && 'Khách tạo phiếu'}
                    </p>
                    {ev.staffName && ev.kind !== 'assigned' && <p className="text-chu-phu">{ev.staffName}</p>}
                    <p className="text-chu-phu" title={new Date(ev.createdAt).toLocaleString('vi-VN')}>{formatAgeHours((ageNow - new Date(ev.createdAt).getTime()) / 36e5)}</p>
                  </div>
                </li>
              ))}
            </ol>
            {isTerminal && (
              <p className="mt-2 text-[10px] text-chu-phu">Phiếu đã đóng — chỉ thêm ghi chú được phép.</p>
            )}
          </div>
        </section>
      </aside>
    </div>
  );
}