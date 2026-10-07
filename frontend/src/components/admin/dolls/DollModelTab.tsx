'use client';

import { useEffect, useState } from 'react';
import { Copy, Check } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import {
  createModel, formatDateTime, formatMb, linkModel, listModels, updateModel,
  type DollAdminDetail, type ModelDto,
} from '@/lib/adminDolls';
import ModelPreview from './ModelPreview';
import ModelUploader from './ModelUploader';

interface Props {
  doll: DollAdminDetail;
  /** Tải lại búp bê sau khi gắn/gỡ/đổi model hoặc upload file. */
  onChanged: () => Promise<void> | void;
}

const cardCls = 'rounded-xl border border-gray-200 bg-white p-5 shadow-sm';
const btnPrimary = 'inline-flex h-9 items-center rounded-md bg-blue-600 px-4 text-sm font-semibold text-white disabled:opacity-60';
const btnGhost = 'inline-flex h-9 items-center rounded-md border border-gray-300 bg-white px-3 text-sm text-gray-700 hover:bg-gray-50 disabled:opacity-60';

/** Model chưa gắn búp bê nào — để chọn "model có sẵn". */
function useFreeModels(enabled: boolean) {
  const [models, setModels] = useState<ModelDto[]>([]);
  useEffect(() => {
    if (!enabled) return;
    let cancelled = false;
    listModels({ page: 1, pageSize: 100 })
      .then(p => { if (!cancelled) setModels(p.items.filter(m => m.linkedDoll == null)); })
      .catch(() => { /* dropdown trống — người dùng vẫn tạo model mới được */ });
    return () => { cancelled = true; };
  }, [enabled]);
  return models;
}

export default function DollModelTab({ doll, onChanged }: Props) {
  const model = doll.model;
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  // ── Chưa gắn model ──────────────────────────────────────────────────────
  const [mode, setMode] = useState<'new' | 'existing'>('new');
  const [newName, setNewName] = useState(doll.nameVi || doll.name);
  const [pickedId, setPickedId] = useState('');
  const [showSwitch, setShowSwitch] = useState(false);
  const freeModels = useFreeModels(!model || showSwitch);

  // ── Đã gắn model: tham số hiển thị ──────────────────────────────────────
  const [scale, setScale] = useState(model?.modelScale ?? 2);
  const [posY, setPosY] = useState(model?.modelPositionY ?? -1.2);
  const [showUploader, setShowUploader] = useState(false);
  const [copied, setCopied] = useState(false);
  const [saved, setSaved] = useState(false);

  const run = async (action: () => Promise<unknown>) => {
    setBusy(true);
    setError('');
    try {
      await action();
      await onChanged();
    } catch (err) {
      setError(adminErrorText(err));
    } finally {
      setBusy(false);
    }
  };

  const errorBox = error && (
    <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-800">{error}</p>
  );

  if (!model) {
    return (
      <div className={`${cardCls} space-y-4`}>
        <p className="text-sm text-gray-600">Búp bê này chưa gắn model 3D.</p>
        <fieldset className="grid gap-3 sm:grid-cols-2">
          <legend className="sr-only">Cách gắn model</legend>
          {(['new', 'existing'] as const).map(m => (
            <label key={m} className={`cursor-pointer rounded-xl border p-4 ${mode === m ? 'border-blue-500 bg-blue-50' : 'border-gray-200'}`}>
              <input type="radio" name="model-mode" className="mr-2" checked={mode === m} onChange={() => setMode(m)} />
              <span className="font-medium text-gray-800">{m === 'new' ? 'Tạo model mới cho búp bê này' : 'Chọn model có sẵn'}</span>
            </label>
          ))}
        </fieldset>

        {mode === 'new' ? (
          <div className="flex flex-wrap items-end gap-3">
            <div className="flex-1 min-w-[220px]">
              <label htmlFor="new-model-name" className="mb-1 block text-sm font-medium text-gray-700">Tên model</label>
              <input id="new-model-name" value={newName} onChange={e => setNewName(e.target.value)} maxLength={100}
                className="h-9 w-full rounded-md border border-gray-300 px-3 text-sm focus:outline-none focus:ring-2 focus:ring-blue-300" />
            </div>
            <button type="button" className={btnPrimary} disabled={busy || !newName.trim()}
              onClick={() => run(async () => {
                const created = await createModel({ name: newName.trim() });
                await linkModel(doll.productId, created.id);
              })}>
              Tạo &amp; gắn model
            </button>
          </div>
        ) : (
          <div className="flex flex-wrap items-end gap-3">
            <div className="flex-1 min-w-[220px]">
              <label htmlFor="pick-model" className="mb-1 block text-sm font-medium text-gray-700">Model chưa gắn búp bê nào</label>
              <select id="pick-model" value={pickedId} onChange={e => setPickedId(e.target.value)}
                className="h-9 w-full rounded-md border border-gray-300 px-3 text-sm">
                <option value="">— Chọn model —</option>
                {freeModels.map(m => (
                  <option key={m.id} value={m.id}>{m.name}{m.hasFile ? '' : ' (chưa có file)'}</option>
                ))}
              </select>
            </div>
            <button type="button" className={btnPrimary} disabled={busy || !pickedId}
              onClick={() => run(() => linkModel(doll.productId, pickedId))}>
              Gắn model
            </button>
          </div>
        )}
        {errorBox}
      </div>
    );
  }

  const copyUrl = async () => {
    if (!model.modelUrl) return;
    try {
      await navigator.clipboard.writeText(model.modelUrl);
      setCopied(true);
      setTimeout(() => setCopied(false), 1500);
    } catch { /* clipboard bị chặn */ }
  };

  const saveDisplay = () => run(async () => {
    await updateModel(model.id, {
      name: model.name, description: model.description, regionId: model.regionId,
      modelScale: scale, modelPositionY: posY,
    });
    setSaved(true);
    setTimeout(() => setSaved(false), 2000);
  });

  return (
    <div className="grid gap-6 lg:grid-cols-[360px_1fr]">
      <div>
        {model.modelUrl ? (
          <ModelPreview modelUrl={model.modelUrl} modelScale={scale} modelPositionY={posY} />
        ) : (
          <div className="flex h-[480px] w-full max-w-[360px] items-center justify-center rounded-xl border border-dashed border-gray-300 bg-gray-50 p-6 text-center text-sm text-gray-500">
            Model chưa có file. Tải file .glb lên để xem trước.
          </div>
        )}
      </div>

      <div className="space-y-4">
        <div className={cardCls}>
          <h3 className="text-lg font-semibold text-gray-800">{model.name}</h3>
          <dl className="mt-3 grid grid-cols-[140px_1fr] gap-y-2 text-sm">
            <dt className="text-gray-500">Kích thước file</dt><dd>{formatMb(model.modelSizeBytes)}</dd>
            <dt className="text-gray-500">Tải lên lúc</dt><dd>{formatDateTime(model.modelUploadedAt)}</dd>
            <dt className="text-gray-500">Đường dẫn</dt>
            <dd className="flex min-w-0 items-center gap-2">
              <span className="truncate font-mono text-xs text-gray-700" title={model.modelUrl ?? ''}>{model.modelUrl ?? '—'}</span>
              {model.modelUrl && (
                <button type="button" onClick={copyUrl} aria-label="Sao chép đường dẫn model" className="shrink-0 text-gray-500 hover:text-gray-800">
                  {copied ? <Check size={14} /> : <Copy size={14} />}
                </button>
              )}
            </dd>
          </dl>
        </div>

        <div className={`${cardCls} space-y-4`}>
          <h4 className="font-semibold text-gray-800">Hiển thị</h4>
          <div>
            <label htmlFor="model-scale" className="flex justify-between text-sm text-gray-700"><span>Tỉ lệ</span><span className="font-mono">{scale.toFixed(2)}</span></label>
            <input id="model-scale" type="range" min={0.5} max={4} step={0.05} value={scale} onChange={e => setScale(Number(e.target.value))} className="w-full" />
          </div>
          <div>
            <label htmlFor="model-posy" className="flex justify-between text-sm text-gray-700"><span>Độ cao</span><span className="font-mono">{posY.toFixed(2)}</span></label>
            <input id="model-posy" type="range" min={-3} max={1} step={0.05} value={posY} onChange={e => setPosY(Number(e.target.value))} className="w-full" />
          </div>
          <div className="flex items-center gap-3">
            <button type="button" className={btnPrimary} disabled={busy} onClick={saveDisplay}>Lưu hiển thị</button>
            {saved && <span role="status" className="text-sm text-emerald-700">Đã lưu</span>}
          </div>
        </div>

        <div className={`${cardCls} space-y-3`}>
          {showUploader ? (
            <ModelUploader
              modelId={model.id}
              onUploaded={async () => { setShowUploader(false); await onChanged(); }}
              onCancel={() => setShowUploader(false)}
            />
          ) : (
            <div className="flex flex-wrap gap-2">
              <button type="button" className={btnPrimary} onClick={() => setShowUploader(true)}>
                {model.hasFile ? 'Thay file .glb' : 'Tải file .glb lên'}
              </button>
              <button type="button" className={btnGhost} onClick={() => setShowSwitch(s => !s)}>Đổi sang model khác</button>
              <button type="button" className={`${btnGhost} text-red-700`} disabled={busy}
                onClick={() => {
                  if (window.confirm('Gỡ model khỏi búp bê này?')) void run(() => linkModel(doll.productId, null));
                }}>
                Gỡ model
              </button>
            </div>
          )}

          {showSwitch && (
            <div className="flex flex-wrap items-end gap-3">
              <div className="flex-1 min-w-[220px]">
                <label htmlFor="switch-model" className="mb-1 block text-sm font-medium text-gray-700">Model khác (chưa gắn búp bê)</label>
                <select id="switch-model" value={pickedId} onChange={e => setPickedId(e.target.value)} className="h-9 w-full rounded-md border border-gray-300 px-3 text-sm">
                  <option value="">— Chọn model —</option>
                  {freeModels.map(m => (
                    <option key={m.id} value={m.id}>{m.name}{m.hasFile ? '' : ' (chưa có file)'}</option>
                  ))}
                </select>
              </div>
              <button type="button" className={btnPrimary} disabled={busy || !pickedId}
                onClick={() => run(async () => { await linkModel(doll.productId, pickedId); setShowSwitch(false); setPickedId(''); })}>
                Đổi model
              </button>
            </div>
          )}
          {errorBox}
        </div>
      </div>
    </div>
  );
}
