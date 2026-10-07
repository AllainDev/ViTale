'use client';

import { Copy, Link2 } from 'lucide-react';
import { QRCodeSVG } from 'qrcode.react';
import type { QrTokenSummaryDto } from '../../../lib/adminQr';
import { qrStatusBadgeClass, qrStatusLabel } from './qrStatus';

interface TokenTableProps {
  tokens: QrTokenSummaryDto[];
  selected: Set<string>;
  onToggleSelect: (id: string) => void;
  onToggleAll: () => void;
  onSelect: (id: string) => void;
}

/** `VID-HRJHW-…-0CBQB2` ⇒ `VID-HRJHW…0CBQB2`. */
export function shortToken(token: string): string {
  return token.length > 16 ? `${token.slice(0, 9)}…${token.slice(-6)}` : token;
}

async function copy(text: string) {
  try { await navigator.clipboard.writeText(text); } catch { /* clipboard bị chặn */ }
}

const fmt = (iso: string | null) => (iso ? new Date(iso).toLocaleString('vi-VN') : '—');

const iconBtn = 'rounded p-1 text-chu-phu hover:bg-hong-phan/40 hover:text-muc';

/** V3-02: bảng mã duy nhất của trang Mã QR — chọn nhiều, QR nhỏ, mã rút gọn + copy, email chủ đầy đủ. */
export function TokenTable({ tokens, selected, onToggleSelect, onToggleAll, onSelect }: TokenTableProps) {
  if (tokens.length === 0) return <p className="py-6 text-center text-sm text-chu-phu">Không có mã nào khớp bộ lọc.</p>;
  const allSelected = tokens.every((t) => selected.has(t.id));
  return (
    <div className="overflow-x-auto">
      <table className="w-full text-sm">
        <thead className="border-b border-muc/15 text-left text-chu-phu">
          <tr>
            <th className="w-8 py-2">
              <input type="checkbox" checked={allSelected} onChange={onToggleAll} aria-label="Chọn tất cả mã trên trang"
                className="h-4 w-4 accent-hong-sen" />
            </th>
            <th className="py-2 pr-3 font-medium">QR</th>
            <th className="pr-3 font-medium">Mã</th>
            <th className="pr-3 font-medium">Búp bê · Lô</th>
            <th className="pr-3 font-medium">Trạng thái</th>
            <th className="pr-3 font-medium">Chủ</th>
            <th className="pr-3 font-medium">Kích hoạt lúc</th>
            <th className="font-medium">Ngày tạo</th>
          </tr>
        </thead>
        <tbody>
          {tokens.map((t) => (
            <tr key={t.id} data-testid={`token-row-${t.id}`}
              className="cursor-pointer border-b border-muc/10 align-middle hover:bg-hong-phan/30"
              onClick={() => onSelect(t.id)}>
              <td className="py-2" onClick={(e) => e.stopPropagation()}>
                <input type="checkbox" checked={selected.has(t.id)} onChange={() => onToggleSelect(t.id)}
                  aria-label={`Chọn mã …${t.tokenLast6}`} className="h-4 w-4 accent-hong-sen" />
              </td>
              <td className="py-2 pr-3">
                <span className="inline-block rounded border border-muc/15 bg-white p-0.5" aria-hidden="true">
                  <QRCodeSVG value={t.qrUrl} size={36} />
                </span>
              </td>
              <td className="pr-3" onClick={(e) => e.stopPropagation()}>
                <div className="flex items-center gap-0.5">
                  <span className="font-mono text-xs text-muc" title={t.token}>{shortToken(t.token)}</span>
                  <button type="button" onClick={() => copy(t.token)} aria-label="Sao chép mã đầy đủ" className={iconBtn}><Copy size={12} /></button>
                  <button type="button" onClick={() => copy(t.qrUrl)} aria-label="Sao chép link quét" className={iconBtn}><Link2 size={12} /></button>
                </div>
              </td>
              <td className="pr-3 text-xs">
                <div className="text-muc">{t.productName}</div>
                <div className="text-chu-phu">{t.batchLabel ?? '—'}</div>
              </td>
              <td className="pr-3"><span className={qrStatusBadgeClass(t.status)}>{qrStatusLabel(t.status)}</span></td>
              <td className="pr-3 text-xs" onClick={(e) => e.stopPropagation()}>
                {t.ownerEmail ? (
                  <div className="flex items-center gap-0.5">
                    <span className="text-muc">{t.ownerEmail}</span>
                    <button type="button" onClick={() => copy(t.ownerEmail!)} aria-label="Sao chép email chủ" className={iconBtn}><Copy size={12} /></button>
                  </div>
                ) : <span className="text-chu-phu">—</span>}
              </td>
              <td className="pr-3 text-xs text-chu-phu">{fmt(t.claimedAt)}</td>
              <td className="text-xs text-chu-phu">{fmt(t.generatedAt)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
