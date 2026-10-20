'use client';

import { useRef, useState } from 'react';
import { ChevronUp, ChevronDown, Trash2, Upload, Loader2 } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { adminCheckpoints, type AdminCheckpointImage } from '@/lib/adminCheckpoints';

interface Props {
  checkpointId: string;
  images: AdminCheckpointImage[];
  onChange: () => void;
}

const inputCls = 'w-full px-2 py-1.5 border border-gray-200 rounded text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500';
const EMPTY = { credit: '', license: 'CC BY 4.0', sourceUrl: '', altVi: '', altEn: '' };

/** Thu nhỏ ảnh bằng canvas (cạnh dài ≤ maxSide) ⇒ JPEG. */
async function resize(file: File, maxSide: number): Promise<{ blob: Blob; width: number; height: number }> {
  const bmp = await createImageBitmap(file);
  const scale = Math.min(1, maxSide / Math.max(bmp.width, bmp.height));
  const width = Math.round(bmp.width * scale);
  const height = Math.round(bmp.height * scale);
  const canvas = document.createElement('canvas');
  canvas.width = width;
  canvas.height = height;
  canvas.getContext('2d')!.drawImage(bmp, 0, 0, width, height);
  const blob = await new Promise<Blob>((ok, fail) => canvas.toBlob((b) => (b ? ok(b) : fail(new Error('toBlob'))), 'image/jpeg', 0.85));
  return { blob, width, height };
}

async function put(checkpointId: string, blob: Blob): Promise<string> {
  const { uploadUrl, key } = await adminCheckpoints.imageUploadUrl(checkpointId, 'image/jpeg', blob.size);
  const res = await fetch(uploadUrl, { method: 'PUT', body: blob, headers: { 'Content-Type': 'image/jpeg' } });
  if (!res.ok) throw new Error(`Tải ảnh lên R2 lỗi (${res.status}).`);
  return key;
}

/** V3-18: ảnh điểm đến (2–4 ảnh, bắt buộc tác giả + giấy phép). */
export function CheckpointImages({ checkpointId, images, onChange }: Props) {
  const picker = useRef<HTMLInputElement>(null);
  const [file, setFile] = useState<File | null>(null);
  const [meta, setMeta] = useState(EMPTY);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  const run = async (fn: () => Promise<unknown>) => {
    setBusy(true);
    setError('');
    try { await fn(); onChange(); } catch (e) { setError(adminErrorText(e)); }
    setBusy(false);
  };

  const upload = () => run(async () => {
    if (!file) return;
    if (!meta.credit.trim() || !meta.license.trim()) throw new Error('Cần tác giả và giấy phép.');
    const full = await resize(file, 1600);
    const thumb = await resize(file, 480);
    const key = await put(checkpointId, full.blob);
    const thumbKey = await put(checkpointId, thumb.blob);
    await adminCheckpoints.addImage(checkpointId, {
      key, thumbKey, width: full.width, height: full.height, credit: meta.credit.trim(), license: meta.license.trim(),
      altVi: meta.altVi.trim() || null, altEn: meta.altEn.trim() || null, sourceUrl: meta.sourceUrl.trim() || null,
    });
    setFile(null);
    if (picker.current) picker.current.value = '';
    setMeta(EMPTY);
  });

  const move = (index: number, dir: -1 | 1) => run(async () => {
    const next = [...images];
    [next[index], next[index + dir]] = [next[index + dir], next[index]];
    await adminCheckpoints.reorderImages(checkpointId, next.map((img, i) => ({ id: img.id, sortOrder: i })));
  });

  return (
    <div className="space-y-3">
      <p className="text-xs text-gray-500">{images.length} ảnh — nên 2–4 ảnh ngang. Cần ≥ 1 ảnh để công khai; xoá ảnh cuối sẽ tự gỡ công khai.</p>
      <ul className="space-y-2">
        {images.map((img, i) => (
          <li key={img.id} className="flex items-center gap-3 p-2 border border-gray-200 rounded-lg">
            {/* eslint-disable-next-line @next/next/no-img-element -- ảnh R2 công khai, kích thước nhỏ */}
            <img src={img.thumbUrl ?? img.url} alt={img.altVi ?? img.altEn ?? ''} className="w-24 h-16 object-cover rounded" />
            <div className="flex-1 min-w-0 text-xs text-gray-600">
              <p className="truncate font-medium text-gray-800">{img.altVi || img.altEn || '(chưa có mô tả)'}</p>
              <p className="truncate">{img.credit} · {img.license}</p>
            </div>
            <button type="button" aria-label="Lên" disabled={busy || i === 0} onClick={() => move(i, -1)} className="p-1 text-gray-500 hover:text-gray-900 disabled:opacity-30"><ChevronUp className="w-4 h-4" /></button>
            <button type="button" aria-label="Xuống" disabled={busy || i === images.length - 1} onClick={() => move(i, 1)} className="p-1 text-gray-500 hover:text-gray-900 disabled:opacity-30"><ChevronDown className="w-4 h-4" /></button>
            <button type="button" aria-label="Xoá ảnh" disabled={busy}
              onClick={() => confirm('Xoá ảnh này?') && run(() => adminCheckpoints.deleteImage(checkpointId, img.id))}
              className="p-1 text-red-500 hover:text-red-700 disabled:opacity-30"><Trash2 className="w-4 h-4" /></button>
          </li>
        ))}
      </ul>

      <fieldset className="p-3 border border-dashed border-gray-300 rounded-lg space-y-2">
        <legend className="px-1 text-sm font-medium text-gray-700">Thêm ảnh</legend>
        <input ref={picker} type="file" accept="image/jpeg,image/png,image/webp" aria-label="Chọn ảnh" onChange={(e) => setFile(e.target.files?.[0] ?? null)} className="text-sm" />
        <div className="grid grid-cols-2 gap-2">
          <input placeholder="Tác giả *" value={meta.credit} onChange={(e) => setMeta({ ...meta, credit: e.target.value })} className={inputCls} />
          <input placeholder="Giấy phép * (CC BY 4.0…)" value={meta.license} onChange={(e) => setMeta({ ...meta, license: e.target.value })} className={inputCls} />
          <input placeholder="Mô tả ảnh (VI)" value={meta.altVi} onChange={(e) => setMeta({ ...meta, altVi: e.target.value })} className={inputCls} />
          <input placeholder="Alt text (EN)" value={meta.altEn} onChange={(e) => setMeta({ ...meta, altEn: e.target.value })} className={inputCls} />
          <input placeholder="Link nguồn ảnh" value={meta.sourceUrl} onChange={(e) => setMeta({ ...meta, sourceUrl: e.target.value })} className={`${inputCls} col-span-2`} />
        </div>
        {/* Chưa chọn file ⇒ nút mở hộp chọn ảnh (trước đây nút xám, tưởng hỏng). */}
        <button type="button" onClick={() => (file ? upload() : picker.current?.click())} disabled={busy}
          className="flex items-center gap-2 px-3 py-1.5 text-sm bg-emerald-600 text-white rounded-lg hover:bg-emerald-700 disabled:opacity-50">
          {busy ? <Loader2 className="w-4 h-4 animate-spin" /> : <Upload className="w-4 h-4" />} {file ? 'Tải lên' : 'Chọn ảnh…'}
        </button>
      </fieldset>
      {error && <p role="alert" className="text-xs text-red-600">{error}</p>}
    </div>
  );
}
