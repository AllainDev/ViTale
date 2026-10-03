'use client';

import { Copy, Eye, EyeOff } from 'lucide-react';
import { useState } from 'react';

export interface QrTokenRow {
  id: string;
  tokenLast6: string;
  productName: string;
  batchLabel: string | null;
  status: 'available' | 'claimed' | 'expired' | 'revoked';
  isPrinted: boolean;
  isExported: boolean;
  ownerEmailMasked: string | null;
  generatedAt: string;
}

interface TokenTableProps {
  tokens: QrTokenRow[];
  onSelect?: (id: string) => void;
}

const STATUS_LABEL: Record<QrTokenRow['status'], string> = {
  available: 'Còn trống',
  claimed: 'Đã dùng',
  expired: 'Hết hạn',
  revoked: 'Thu hồi',
};

/** V28: bảng mã — 6 ký tự cuối + nút ẩn/hiện full token. */
export function TokenTable({ tokens, onSelect }: TokenTableProps) {
  const [revealed, setRevealed] = useState<Set<string>>(new Set());

  const toggle = (id: string) =>
    setRevealed((prev) => {
      const next = new Set(prev);
      if (next.has(id)) next.delete(id); else next.add(id);
      return next;
    });

  if (tokens.length === 0) {
    return <p className="text-sm text-chu-phu text-center py-6">Chưa có mã nào.</p>;
  }

  return (
    <table className="w-full text-sm">
      <thead className="text-chu-phu border-b border-muc/15">
        <tr>
          <th className="text-left py-2 font-medium">6 ký tự cuối</th>
          <th className="text-left">Búp bê</th>
          <th className="text-left">Lô</th>
          <th className="text-left">Trạng thái</th>
          <th className="text-left">Đã in</th>
          <th className="text-left">Chủ</th>
          <th className="text-left">Ngày tạo</th>
        </tr>
      </thead>
      <tbody>
        {tokens.map((t) => (
          <tr
            key={t.id}
            className="border-b border-muc/10 hover:bg-hong-phan/30 cursor-pointer"
            onClick={() => onSelect?.(t.id)}
            data-testid={`token-row-${t.id}`}
          >
            <td className="py-2 font-mono text-muc">
              <div className="flex items-center gap-2">
                <span>{t.tokenLast6}</span>
                <button
                  type="button"
                  onClick={(e) => { e.stopPropagation(); toggle(t.id); }}
                  className="text-chu-phu hover:text-muc"
                  aria-label={revealed.has(t.id) ? 'Ẩn mã đầy đủ' : 'Hiện mã đầy đủ'}
                >
                  {revealed.has(t.id) ? <EyeOff size={14} /> : <Eye size={14} />}
                </button>
                {revealed.has(t.id) && (
                  <code className="text-xs text-chu-phu">…{t.tokenLast6}</code>
                )}
              </div>
            </td>
            <td className="text-muc">{t.productName}</td>
            <td className="text-chu-phu">{t.batchLabel ?? '—'}</td>
            <td>
              <span className={`inline-block px-2 py-0.5 rounded-full text-xs ${
                t.status === 'available' ? 'bg-emerald-50 text-emerald-700' :
                t.status === 'claimed' ? 'bg-hong-phan/40 text-hong-sen' :
                t.status === 'revoked' ? 'bg-do-nhat text-do-son' :
                'bg-muc/10 text-chu-phu'
              }`}>{STATUS_LABEL[t.status]}</span>
            </td>
            <td className="text-chu-phu text-xs">{t.isPrinted ? '✓' : '—'}</td>
            <td className="text-chu-phu text-xs font-mono">{t.ownerEmailMasked ?? '—'}</td>
            <td className="text-chu-phu text-xs">
              {new Date(t.generatedAt).toLocaleString('vi-VN')}
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}