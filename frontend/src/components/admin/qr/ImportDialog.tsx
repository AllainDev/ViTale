'use client';

import { useEffect, useId, useRef, useState } from 'react';
import { FileSpreadsheet, ImageIcon, Upload, X } from 'lucide-react';
import { pickCodes, type PickedCodes } from './qrFiles';
import {
  adminQrApi,
  type QrImportCommitResultDto,
  type QrImportPreviewDto,
  type QrImportResult,
} from '../../../lib/adminQr';
import { adminErrorText } from '../../../lib/adminApi';

interface ImportDialogProps {
  open: boolean;
  products: { id: string; name: string }[];
  onClose: () => void;
  /** Đã nhập xong — trang mở lô vừa tạo. */
  onImported: (batchId: string, message: string) => void;
}

/** Nhãn + màu theo loại: xanh = sẽ ghi, xám = đã có, đỏ = lỗi. */
const RESULTS: { key: QrImportResult; label: string; tone: 'ok' | 'muted' | 'bad' }[] = [
  { key: 'new', label: 'Mã mới', tone: 'ok' },
  { key: 'attach', label: 'Gắn vào lô', tone: 'ok' },
  { key: 'existsSameBatch', label: 'Đã nhập trước đó', tone: 'muted' },
  { key: 'conflict', label: 'Thuộc búp bê/lô khác', tone: 'bad' },
  { key: 'invalidFormat', label: 'Sai định dạng', tone: 'bad' },
  { key: 'invalidSignature', label: 'Sai chữ ký', tone: 'bad' },
  { key: 'duplicateInFile', label: 'Trùng trong file', tone: 'bad' },
];

const TONE = {
  ok: 'bg-emerald-50 text-emerald-800 border-emerald-200',
  muted: 'bg-stone-100 text-stone-700 border-stone-200',
  bad: 'bg-do-nhat text-do-son border-red-200',
};

const BAD = new Set<QrImportResult>(['conflict', 'invalidFormat', 'invalidSignature', 'duplicateInFile']);

export function suggestBatchLabel(fileName: string): string {
  return /lo-01/i.test(fileName) ? 'Lô 01 — Nàng Tấm' : '';
}

/** V3-01: nhập mã QR đã in — (1) chọn búp bê + CSV, (2) xem trước, (3) kết quả. */
export function ImportDialog({ open, products, onClose, onImported }: ImportDialogProps) {
  const [productId, setProductId] = useState('');
  const [picked, setPicked] = useState<PickedCodes | null>(null);
  const [reading, setReading] = useState(false);
  const [dragging, setDragging] = useState(false);
  const inputRef = useRef<HTMLInputElement>(null);
  const hostId = `qr-decode-${useId().replace(/:/g, '')}`;
  const file = picked?.file ?? null;
  const [preview, setPreview] = useState<QrImportPreviewDto | null>(null);
  const [label, setLabel] = useState('');
  const [note, setNote] = useState('');
  const [result, setResult] = useState<QrImportCommitResultDto | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (!open) return;
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') onClose(); };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [open, onClose]);

  if (!open) return null;

  const accept = async (list: FileList | null) => {
    if (!list || list.length === 0) return;
    setError('');
    setReading(true);
    try {
      const r = await pickCodes(Array.from(list), hostId);
      if (!r) setError('Chỉ nhận file .csv hoặc ảnh QR (.png, .jpg).');
      else if (r.decoded === 0 && r.failed.length > 0) setError('Không đọc được mã QR nào trong các ảnh đã chọn.');
      setPicked(r && (r.decoded > 0 || r.failed.length === 0) ? r : null);
    } finally {
      setReading(false);
    }
  };

  const run = async (fn: () => Promise<void>) => {
    setBusy(true);
    setError('');
    try { await fn(); } catch (e) { setError(adminErrorText(e)); } finally { setBusy(false); }
  };

  const onPreview = () => run(async () => {
    if (!file || !productId) return;
    setPreview(await adminQrApi.importPreview(productId, file));
    setLabel(suggestBatchLabel(file.name));
  });

  const onCommit = () => run(async () => {
    if (!preview) return;
    setResult(await adminQrApi.importCommit(preview.previewId, label.trim(), note.trim() || undefined));
  });

  const writable = preview ? preview.counts.new + preview.counts.attach : 0;
  const badRows = preview?.rows.filter((r) => BAD.has(r.result)) ?? [];
  const resultLabel = (k: QrImportResult) => RESULTS.find((r) => r.key === k)?.label ?? k;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4" role="dialog" aria-modal="true" aria-labelledby="import-title">
      <div className="flex max-h-[90vh] w-full max-w-2xl flex-col rounded-2xl bg-white shadow-2xl">
        <header className="flex items-center justify-between border-b border-stone-200 px-5 py-3">
          <h2 id="import-title" className="font-semibold text-muc">Nhập mã đã in</h2>
          <button type="button" onClick={onClose} aria-label="Đóng" className="text-chu-phu hover:text-muc"><X size={18} /></button>
        </header>

        <div className="space-y-4 overflow-y-auto px-5 py-4 text-sm">
          {!preview && !result && (
            <>
              <div>
                <label htmlFor="import-product" className="mb-1 block text-xs font-medium text-muc">Búp bê *</label>
                <select id="import-product" value={productId} onChange={(e) => setProductId(e.target.value)}
                  className="w-full rounded-md border border-stone-300 px-2 py-1.5">
                  <option value="">Chọn búp bê…</option>
                  {products.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
                </select>
              </div>
              <div>
                <p className="mb-1 text-xs font-medium text-muc">Mã cần nhập *</p>
                <div
                  role="button"
                  tabIndex={0}
                  aria-describedby="import-drop-hint"
                  onClick={() => inputRef.current?.click()}
                  onKeyDown={(e) => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); inputRef.current?.click(); } }}
                  onDragOver={(e) => { e.preventDefault(); setDragging(true); }}
                  onDragLeave={() => setDragging(false)}
                  onDrop={(e) => { e.preventDefault(); setDragging(false); void accept(e.dataTransfer.files); }}
                  className={`flex cursor-pointer flex-col items-center justify-center gap-2 rounded-xl border-2 border-dashed px-4 py-8 text-center transition-colors focus-visible:outline focus-visible:outline-2 focus-visible:outline-hong-sen ${dragging ? 'border-hong-sen bg-hong-sen/5' : 'border-stone-300 bg-stone-50 hover:border-hong-sen/60'}`}
                >
                  <Upload className="h-7 w-7 text-hong-sen" aria-hidden />
                  {reading ? <p className="font-medium text-muc">Đang đọc mã trong ảnh…</p> : (
                    <>
                      <p className="font-medium text-muc">Kéo thả vào đây, hoặc bấm để chọn</p>
                      <p id="import-drop-hint" className="text-xs text-chu-phu">
                        1 file <strong>.csv</strong> (cột <code>token</code> hoặc <code>url_trong_qr</code>) — hoặc nhiều <strong>ảnh QR</strong> .png/.jpg cùng lúc
                      </p>
                    </>
                  )}
                  <input ref={inputRef} id="import-file" aria-label="File danh sách mã hoặc ảnh QR" type="file" multiple accept=".csv,text/csv,image/png,image/jpeg,image/webp"
                    className="sr-only" tabIndex={-1} onChange={(e) => { void accept(e.target.files); e.target.value = ''; }} />
                </div>
                {picked && (
                  <div role="status" className="mt-2 flex items-start gap-2 rounded-lg bg-emerald-50 px-3 py-2 text-xs text-emerald-800">
                    {picked.decoded > 0 ? <ImageIcon className="h-4 w-4 shrink-0" aria-hidden /> : <FileSpreadsheet className="h-4 w-4 shrink-0" aria-hidden />}
                    <span>
                      {picked.decoded > 0 ? `Đọc được ${picked.decoded} mã từ ảnh QR.` : `Đã chọn ${picked.file.name}.`}
                      {picked.failed.length > 0 && <span className="block text-do-son">Không đọc được: {picked.failed.join(', ')}</span>}
                    </span>
                  </div>
                )}
                <p className="mt-2 text-xs text-chu-phu">
                  Lô 01 có sẵn file CSV ở <code>Claude outputs\qr-lo-01-nang-tam\noi-bo\danh-sach-ma.csv</code>, hoặc kéo cả 50 ảnh trong thư mục <code>gui-designer\png</code>.
                </p>
                <div id={hostId} className="hidden" aria-hidden />
              </div>
            </>
          )}

          {preview && !result && (
            <>
              <p className="text-muc">Búp bê: <strong>{preview.productName}</strong> · {preview.rows.length} dòng</p>
              {preview.warnings.map((w) => (
                <p key={w} role="status" className="rounded-md bg-amber-50 px-3 py-2 text-xs text-amber-800">{w}</p>
              ))}
              <ul className="grid grid-cols-2 gap-2 sm:grid-cols-4" aria-label="Tổng hợp">
                {RESULTS.map((r) => (
                  <li key={r.key} data-testid={`count-${r.key}`}
                    className={`rounded-lg border px-3 py-2 ${TONE[r.tone]} ${preview.counts[r.key] === 0 ? 'opacity-50' : ''}`}>
                    <span className="block text-lg font-semibold tabular-nums">{preview.counts[r.key]}</span>
                    <span className="text-xs">{r.label}</span>
                  </li>
                ))}
              </ul>
              {badRows.length > 0 && (
                <table className="w-full text-xs">
                  <caption className="mb-1 text-left font-medium text-do-son">Dòng bị từ chối</caption>
                  <thead className="text-chu-phu"><tr><th className="text-left">Dòng</th><th className="text-left">6 ký tự cuối</th><th className="text-left">Lý do</th></tr></thead>
                  <tbody>
                    {badRows.map((r) => (
                      <tr key={r.line} className="border-t border-stone-100">
                        <td className="py-1 tabular-nums">{r.line}</td>
                        <td className="font-mono">{r.last6 ? `…${r.last6}` : '—'}</td>
                        <td>{resultLabel(r.result)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
              <div>
                <label htmlFor="import-label" className="mb-1 block text-xs font-medium text-muc">Tên lô *</label>
                <input id="import-label" type="text" maxLength={64} value={label} onChange={(e) => setLabel(e.target.value)}
                  className="w-full rounded-md border border-stone-300 px-2 py-1.5" />
              </div>
              <div>
                <label htmlFor="import-note" className="mb-1 block text-xs font-medium text-muc">Ghi chú</label>
                <textarea id="import-note" rows={2} value={note} onChange={(e) => setNote(e.target.value)}
                  className="w-full rounded-md border border-stone-300 px-2 py-1.5" />
              </div>
            </>
          )}

          {result && (
            <p role="status" className="rounded-md bg-emerald-50 px-3 py-3 text-emerald-800">
              Đã nhập {result.created} mã, gắn {result.attached} mã vào lô “{label.trim()}”
              {result.skipped > 0 ? ` (bỏ qua ${result.skipped} mã đã thay đổi trong lúc xem trước)` : ''}.
            </p>
          )}

          {error && <p role="alert" className="text-xs text-do-son">{error}</p>}
        </div>

        <footer className="flex justify-end gap-2 border-t border-stone-200 px-5 py-3">
          {!result && (
            <button type="button" onClick={preview ? () => setPreview(null) : onClose}
              className="rounded-md border border-stone-300 px-4 py-1.5 text-sm">{preview ? 'Chọn lại file' : 'Huỷ'}</button>
          )}
          {!preview && !result && (
            <button type="button" onClick={onPreview} disabled={busy || reading || !file || !productId}
              className="rounded-md bg-hong-sen px-4 py-1.5 text-sm font-semibold text-white disabled:opacity-60">
              {busy ? 'Đang đọc…' : 'Xem trước'}
            </button>
          )}
          {preview && !result && (
            <button type="button" onClick={onCommit} disabled={busy || writable === 0 || !label.trim()}
              className="rounded-md bg-hong-sen px-4 py-1.5 text-sm font-semibold text-white disabled:opacity-60">
              {busy ? 'Đang nhập…' : `Xác nhận nhập ${writable} mã`}
            </button>
          )}
          {result && (
            <button type="button"
              onClick={() => onImported(result.batchId, `Đã nhập ${result.created} mã, gắn ${result.attached} mã vào lô “${label.trim()}”.`)}
              className="rounded-md bg-hong-sen px-4 py-1.5 text-sm font-semibold text-white">Xem lô</button>
          )}
        </footer>
      </div>
    </div>
  );
}
