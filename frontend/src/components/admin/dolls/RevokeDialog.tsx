'use client';

import { useState } from 'react';
import { X } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { revokeToken, type TokenDto } from '@/lib/adminDolls';

interface Props {
  productId: string;
  token: TokenDto;
  onClose: () => void;
  onRevoked: (t: TokenDto) => void;
}

/** Hộp thoại thu hồi mã: lý do bắt buộc; mã đã kích hoạt có cảnh báo người sở hữu mất búp bê. */
export default function RevokeDialog({ productId, token, onClose, onRevoked }: Props) {
  const [reason, setReason] = useState('');
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!reason.trim()) { setError('Vui lòng nhập lý do thu hồi.'); return; }
    setSaving(true);
    setError('');
    try {
      onRevoked(await revokeToken(productId, token.id, reason.trim()));
    } catch (err) {
      setError(adminErrorText(err));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4" role="dialog" aria-modal="true" aria-labelledby="revoke-title">
      <form onSubmit={submit} className="w-full max-w-md rounded-xl bg-white shadow-xl">
        <div className="flex items-center justify-between border-b border-gray-200 px-5 py-3">
          <h2 id="revoke-title" className="font-semibold text-gray-800">Thu hồi mã QR</h2>
          <button type="button" onClick={onClose} aria-label="Đóng" className="p-1 text-gray-500 hover:text-gray-800"><X size={18} /></button>
        </div>
        <div className="space-y-3 p-5">
          <p className="font-mono text-xs text-gray-600 break-all">{token.token}</p>
          {token.status === 'Claimed' && (
            <p className="rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-800">
              Người sở hữu sẽ mất búp bê này trong tài khoản.
            </p>
          )}
          <label htmlFor="revoke-reason" className="block text-sm font-medium text-gray-700">Lý do (bắt buộc)</label>
          <textarea
            id="revoke-reason"
            required
            maxLength={300}
            rows={3}
            value={reason}
            onChange={e => setReason(e.target.value)}
            className="w-full rounded-md border border-gray-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-red-300"
            placeholder="VD: thiệp in lỗi, hộp bị thất lạc…"
          />
          {error && <p role="alert" className="text-sm text-red-700">{error}</p>}
        </div>
        <div className="flex justify-end gap-2 border-t border-gray-200 px-5 py-3">
          <button type="button" onClick={onClose} className="h-9 rounded-md px-4 text-sm text-gray-700 hover:bg-gray-100">Huỷ</button>
          <button type="submit" disabled={saving} className="h-9 rounded-md bg-red-600 px-4 text-sm font-semibold text-white disabled:opacity-60">
            {saving ? 'Đang thu hồi…' : 'Thu hồi'}
          </button>
        </div>
      </form>
    </div>
  );
}
