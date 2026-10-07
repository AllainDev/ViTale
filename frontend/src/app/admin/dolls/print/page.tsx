'use client';

import { Suspense, useEffect, useState } from 'react';
import Link from 'next/link';
import { usePathname, useRouter, useSearchParams } from 'next/navigation';
import { QRCodeSVG } from 'qrcode.react';
import { ArrowLeft, Printer } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { getDoll, listTokens, type DollAdminDetail, type TokenDto } from '@/lib/adminDolls';

const CARDS_PER_PAGE = 12; // 3 cột × 4 hàng trên A4

// Ẩn khung admin khi in; giữ cùng AdminShell (đã đăng nhập) theo yêu cầu task.
const PRINT_CSS = `
@page { size: A4; margin: 10mm; }
@media print {
  aside, header, .no-print { display: none !important; }
  aside + div { margin-left: 0 !important; }
  main { padding: 0 !important; }
  body, main, .print-sheet { background: #fff !important; }
}
.qr-card { break-inside: avoid; page-break-inside: avoid; }
`;

async function loadAllAvailable(productId: string, batch: string): Promise<{ tokens: TokenDto[]; batches: string[] }> {
  const all: TokenDto[] = [];
  let batches: string[] = [];
  for (let page = 1; ; page++) {
    const res = await listTokens(productId, { status: 'available', batch: batch || undefined, page, pageSize: 100 });
    batches = res.batches;
    all.push(...res.items);
    if (all.length >= res.total || res.items.length === 0) break;
  }
  return { tokens: all, batches };
}

function PrintSheet() {
  const router = useRouter();
  const pathname = usePathname();
  const params = useSearchParams();
  const id = params.get('id') ?? '';
  const batch = params.get('batch') ?? '';

  const [doll, setDoll] = useState<DollAdminDetail | null>(null);
  const [tokens, setTokens] = useState<TokenDto[] | null>(null);
  const [batches, setBatches] = useState<string[]>([]);
  const [error, setError] = useState('');

  useEffect(() => {
    let cancelled = false;
    Promise.all([getDoll(id), loadAllAvailable(id, batch)])
      .then(([d, t]) => {
        if (cancelled) return;
        setDoll(d);
        setTokens(t.tokens);
        setBatches(t.batches);
      })
      .catch(err => { if (!cancelled) setError(adminErrorText(err)); });
    return () => { cancelled = true; };
  }, [id, batch]);

  const pages = tokens ? Math.ceil(tokens.length / CARDS_PER_PAGE) : 0;

  return (
    <div className="print-sheet space-y-4">
      <style>{PRINT_CSS}</style>

      <div className="no-print flex flex-wrap items-center gap-3 rounded-xl border border-gray-200 bg-white p-4 shadow-sm">
        <Link href={`/admin/dolls/detail?id=${id}&tab=qr`} className="inline-flex items-center gap-1 text-sm text-gray-600 hover:text-gray-900">
          <ArrowLeft size={14} /> Quay lại
        </Link>
        <label htmlFor="print-batch" className="ml-4 text-sm text-gray-700">Lô</label>
        <select id="print-batch" value={batch}
          onChange={e => router.replace(`${pathname}?id=${encodeURIComponent(id)}${e.target.value ? `&batch=${encodeURIComponent(e.target.value)}` : ''}`)}
          className="h-9 rounded-md border border-gray-300 px-2 text-sm">
          <option value="">Tất cả lô</option>
          {batches.map(b => <option key={b} value={b}>{b}</option>)}
        </select>
        <span className="text-sm text-gray-600">
          {tokens ? `${tokens.length} thiệp · ${pages} trang` : 'Đang tải…'}
        </span>
        <button type="button" onClick={() => window.print()} disabled={!tokens?.length}
          className="ml-auto inline-flex items-center gap-1 rounded-md bg-blue-600 px-4 py-2 text-sm font-semibold text-white disabled:opacity-60">
          <Printer size={16} /> In
        </button>
      </div>

      {error && <p role="alert" className="no-print rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-800">{error}</p>}
      {tokens && tokens.length === 0 && (
        <p className="no-print rounded-md border border-amber-200 bg-amber-50 p-3 text-sm text-amber-900">Không có mã còn trống trong lô này.</p>
      )}

      {doll && tokens && tokens.length > 0 && (
        <div className="grid justify-center gap-0" style={{ gridTemplateColumns: 'repeat(3, 60mm)' }}>
          {tokens.map(t => (
            <div key={t.id} className="qr-card flex flex-col items-center justify-between border border-dashed border-gray-400 bg-white p-[3mm] text-center"
              style={{ width: '60mm', height: '80mm' }}>
              {/* eslint-disable-next-line @next/next/no-img-element -- in ấn: ảnh tĩnh nhỏ */}
              <img src="/brand/vitale-mark.png" alt="ViTale" style={{ width: '8mm', height: '8mm' }} />
              <QRCodeSVG value={t.qrUrl} level="M" includeMargin style={{ width: '40mm', height: '40mm' }} />
              <div className="space-y-0.5">
                <p className="text-[9pt] text-gray-800">Scan to meet {doll.name}</p>
                <p className="font-hand text-[11pt] text-gray-800">Quét để gặp {doll.nameVi || doll.name}</p>
                <p className="font-mono text-[8pt] text-gray-500">{t.token.slice(-6)}</p>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

export default function AdminDollPrintPage() {
  return (
    <Suspense fallback={<p className="text-gray-500">Đang tải…</p>}>
      <PrintSheet />
    </Suspense>
  );
}
