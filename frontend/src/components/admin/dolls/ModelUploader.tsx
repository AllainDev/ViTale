'use client';

import { useRef, useState } from 'react';
import { UploadCloud, X } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { confirmModelUpload, requestModelUpload, type ModelDto } from '@/lib/adminDolls';
import { checkGlbFile } from './glbCheck';

interface Props {
  modelId: string;
  onUploaded: (model: ModelDto) => void;
  onCancel?: () => void;
}

type Phase = 'idle' | 'checking' | 'uploading' | 'confirming';

class R2UploadError extends Error {}

/**
 * Upload .glb: kiểm phía trình duyệt → xin URL ký sẵn → PUT thẳng lên R2 (XHR để có tiến trình,
 * KHÔNG gửi cookie / header admin) → server xác minh (confirm-upload).
 */
export default function ModelUploader({ modelId, onUploaded, onCancel }: Props) {
  const inputRef = useRef<HTMLInputElement>(null);
  const xhrRef = useRef<XMLHttpRequest | null>(null);
  const [phase, setPhase] = useState<Phase>('idle');
  const [progress, setProgress] = useState(0);
  const [fileName, setFileName] = useState('');
  const [error, setError] = useState('');
  const [dragging, setDragging] = useState(false);

  const putToR2 = (url: string, contentType: string, file: File) =>
    new Promise<void>((resolve, reject) => {
      const xhr = new XMLHttpRequest();
      xhrRef.current = xhr;
      xhr.open('PUT', url);
      xhr.withCredentials = false;
      xhr.setRequestHeader('Content-Type', contentType);
      xhr.upload.onprogress = e => {
        if (e.lengthComputable) setProgress(Math.round((e.loaded / e.total) * 100));
      };
      xhr.onload = () => (xhr.status >= 200 && xhr.status < 300 ? resolve() : reject(new R2UploadError(String(xhr.status))));
      xhr.onerror = () => reject(new R2UploadError('network'));
      xhr.onabort = () => reject(new DOMException('Aborted', 'AbortError'));
      xhr.send(file);
    });

  const upload = async (file: File) => {
    setError('');
    setFileName(file.name);
    setProgress(0);
    setPhase('checking');

    const check = await checkGlbFile(file);
    if (!check.ok) {
      setError(check.error);
      setPhase('idle');
      return;
    }

    try {
      const target = await requestModelUpload(modelId, file.name, file.size);
      setPhase('uploading');
      await putToR2(target.uploadUrl, target.contentType, file);
      setPhase('confirming');
      onUploaded(await confirmModelUpload(modelId, target.key));
      setPhase('idle');
    } catch (err) {
      if (err instanceof DOMException && err.name === 'AbortError') {
        setError('Đã huỷ tải lên.');
      } else if (err instanceof R2UploadError) {
        setError('Không tải lên được R2. Kiểm tra CORS của bucket (V08 mục 0).');
      } else {
        setError(adminErrorText(err));
      }
      setPhase('idle');
    } finally {
      xhrRef.current = null;
      if (inputRef.current) inputRef.current.value = '';
    }
  };

  const onFiles = (files: FileList | null) => {
    const file = files?.[0];
    if (file) void upload(file);
  };

  const busy = phase !== 'idle';

  return (
    <div className="space-y-3">
      <div
        onDragOver={e => { e.preventDefault(); setDragging(true); }}
        onDragLeave={() => setDragging(false)}
        onDrop={e => { e.preventDefault(); setDragging(false); if (!busy) onFiles(e.dataTransfer.files); }}
        className={`flex flex-col items-center justify-center gap-2 rounded-xl border-2 border-dashed p-6 text-center transition-colors ${
          dragging ? 'border-blue-500 bg-blue-50' : 'border-gray-300 bg-gray-50'
        }`}
      >
        <UploadCloud className="h-8 w-8 text-gray-400" aria-hidden="true" />
        <p className="text-sm text-gray-600">Kéo thả file <strong>.glb</strong> vào đây (tối đa 50 MB)</p>
        <label className={`cursor-pointer rounded-md bg-white px-3 py-1.5 text-sm font-medium text-blue-700 border border-blue-200 ${busy ? 'pointer-events-none opacity-60' : ''}`}>
          Chọn file
          <input
            ref={inputRef}
            type="file"
            accept=".glb,model/gltf-binary"
            className="sr-only"
            disabled={busy}
            onChange={e => onFiles(e.target.files)}
          />
        </label>
      </div>

      {busy && (
        <div className="space-y-1" aria-live="polite">
          <div className="flex items-center justify-between text-xs text-gray-600">
            <span className="truncate">{fileName}</span>
            <span>
              {phase === 'checking' && 'Đang kiểm tra file…'}
              {phase === 'uploading' && `${progress}%`}
              {phase === 'confirming' && 'Đang xác minh trên máy chủ…'}
            </span>
          </div>
          <div className="h-2 w-full overflow-hidden rounded-full bg-gray-200" role="progressbar" aria-valuemin={0} aria-valuemax={100} aria-valuenow={progress}>
            <div className="h-full bg-blue-600 transition-all" style={{ width: `${phase === 'confirming' ? 100 : progress}%` }} />
          </div>
          {phase === 'uploading' && (
            <button type="button" onClick={() => xhrRef.current?.abort()} className="inline-flex items-center gap-1 text-xs text-red-700 hover:underline">
              <X size={12} /> Huỷ
            </button>
          )}
        </div>
      )}

      {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-800">{error}</p>}

      {onCancel && !busy && (
        <button type="button" onClick={onCancel} className="text-sm text-gray-600 hover:underline">Đóng</button>
      )}
    </div>
  );
}
