'use client';

import { useCallback, useEffect, useState } from 'react';
import Link from 'next/link';
import { Box, Check, Pencil, Plus, Search, Trash2, Upload, X } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import {
  createModel, deleteModel, formatDateTime, formatMb, listModels, listRegionOptions, updateModel,
  type ModelDto, type RegionOption,
} from '@/lib/adminDolls';
import ModelUploader from '@/components/admin/dolls/ModelUploader';

const PAGE_SIZE = 20;

type Dialog =
  | { kind: 'create' }
  | { kind: 'edit'; model: ModelDto }
  | { kind: 'upload'; model: ModelDto }
  | null;

function Modal({ title, onClose, children }: { title: string; onClose: () => void; children: React.ReactNode }) {
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4" role="dialog" aria-modal="true" aria-labelledby="model-dialog-title">
      <div className="w-full max-w-lg rounded-xl bg-white shadow-xl">
        <div className="flex items-center justify-between border-b border-gray-200 px-5 py-3">
          <h2 id="model-dialog-title" className="font-semibold text-gray-800">{title}</h2>
          <button type="button" onClick={onClose} aria-label="Đóng" className="p-1 text-gray-500 hover:text-gray-800"><X size={18} /></button>
        </div>
        <div className="p-5">{children}</div>
      </div>
    </div>
  );
}

function ModelForm({ initial, regions, onSubmit, onCancel }: {
  initial?: ModelDto;
  regions: RegionOption[];
  onSubmit: (v: { name: string; description: string; regionId: string | null }) => Promise<void>;
  onCancel: () => void;
}) {
  const [name, setName] = useState(initial?.name ?? '');
  const [description, setDescription] = useState(initial?.description ?? '');
  const [regionId, setRegionId] = useState(initial?.regionId ?? '');
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!name.trim()) { setError('Tên là bắt buộc.'); return; }
    setSaving(true);
    setError('');
    try {
      await onSubmit({ name: name.trim(), description: description.trim(), regionId: regionId || null });
    } catch (err) {
      setError(adminErrorText(err));
      setSaving(false);
    }
  };

  const inputCls = 'w-full rounded-md border border-gray-300 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-300';
  return (
    <form onSubmit={submit} className="space-y-3">
      <div>
        <label htmlFor="m-name" className="mb-1 block text-sm font-medium text-gray-700">Tên</label>
        <input id="m-name" required maxLength={100} value={name} onChange={e => setName(e.target.value)} className={inputCls} />
      </div>
      <div>
        <label htmlFor="m-desc" className="mb-1 block text-sm font-medium text-gray-700">Mô tả</label>
        <textarea id="m-desc" rows={3} value={description} onChange={e => setDescription(e.target.value)} className={inputCls} />
      </div>
      <div>
        <label htmlFor="m-region" className="mb-1 block text-sm font-medium text-gray-700">Vùng</label>
        <select id="m-region" value={regionId} onChange={e => setRegionId(e.target.value)} className={inputCls}>
          <option value="">— Không chọn —</option>
          {regions.map(r => <option key={r.id} value={r.id}>{r.name}</option>)}
        </select>
      </div>
      {error && <p role="alert" className="text-sm text-red-700">{error}</p>}
      <div className="flex justify-end gap-2 pt-2">
        <button type="button" onClick={onCancel} className="h-9 rounded-md px-4 text-sm text-gray-700 hover:bg-gray-100">Huỷ</button>
        <button type="submit" disabled={saving} className="h-9 rounded-md bg-blue-600 px-4 text-sm font-semibold text-white disabled:opacity-60">
          {saving ? 'Đang lưu…' : 'Lưu'}
        </button>
      </div>
    </form>
  );
}

export default function AdminModelsPage() {
  const [items, setItems] = useState<ModelDto[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [searchInput, setSearchInput] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [regions, setRegions] = useState<RegionOption[]>([]);
  const [dialog, setDialog] = useState<Dialog>(null);

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const res = await listModels({ search: search || undefined, page, pageSize: PAGE_SIZE });
      setItems(res.items);
      setTotal(res.total);
      setError('');
    } catch (err) {
      setError(adminErrorText(err));
    } finally {
      setLoading(false);
    }
  }, [search, page]);

  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải danh sách khi mount / khi bộ lọc đổi
  useEffect(() => { void load(); }, [load]);

  useEffect(() => {
    listRegionOptions().then(setRegions).catch(() => { /* dropdown vùng trống vẫn dùng được */ });
  }, []);

  const remove = async (m: ModelDto) => {
    if (!window.confirm(`Xoá model "${m.name}"?`)) return;
    try {
      await deleteModel(m.id);
      await load();
    } catch (err) {
      setError(adminErrorText(err));
    }
  };

  const totalPages = Math.max(1, Math.ceil(total / PAGE_SIZE));

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="flex items-center gap-2 text-2xl font-bold text-gray-800"><Box size={24} aria-hidden="true" /> Model 3D</h1>
        <button type="button" onClick={() => setDialog({ kind: 'create' })}
          className="inline-flex items-center gap-1 rounded-md bg-blue-600 px-4 py-2 text-sm font-semibold text-white">
          <Plus size={16} /> Tạo model
        </button>
      </div>

      <form onSubmit={e => { e.preventDefault(); setSearch(searchInput.trim()); setPage(1); }} className="relative max-w-sm">
        <Search size={14} className="absolute left-2.5 top-1/2 -translate-y-1/2 text-gray-400" aria-hidden="true" />
        <input aria-label="Tìm model theo tên" value={searchInput} onChange={e => setSearchInput(e.target.value)} placeholder="Tìm theo tên…"
          className="h-9 w-full rounded-md border border-gray-300 pl-8 pr-2 text-sm" />
      </form>

      {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-800">{error}</p>}

      <div className="overflow-x-auto rounded-xl border border-gray-200 bg-white shadow-sm">
        <table className="w-full text-sm">
          <thead className="border-b border-gray-200 bg-gray-50 text-left text-gray-600">
            <tr>
              <th className="px-4 py-2.5 font-medium">Tên</th>
              <th className="px-4 py-2.5 font-medium">Mô tả</th>
              <th className="px-4 py-2.5 font-medium">Búp bê đang gắn</th>
              <th className="px-4 py-2.5 font-medium">File</th>
              <th className="px-4 py-2.5 font-medium">Cập nhật</th>
              <th className="px-4 py-2.5 font-medium"><span className="sr-only">Thao tác</span></th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr><td colSpan={6} className="px-4 py-6 text-center text-gray-500">Đang tải…</td></tr>
            ) : items.length === 0 ? (
              <tr><td colSpan={6} className="px-4 py-6 text-center text-gray-500">Chưa có model nào.</td></tr>
            ) : items.map(m => (
              <tr key={m.id} className="border-b border-gray-100 last:border-0">
                <td className="px-4 py-2.5 font-medium text-gray-800">{m.name}</td>
                <td className="max-w-[240px] truncate px-4 py-2.5 text-gray-600" title={m.description ?? ''}>{m.description || '—'}</td>
                <td className="px-4 py-2.5">
                  {m.linkedDoll
                    ? <Link href={`/admin/dolls/${m.linkedDoll.productId}?tab=model`} className="text-blue-700 hover:underline">{m.linkedDoll.name}</Link>
                    : <span className="text-gray-400">—</span>}
                </td>
                <td className="px-4 py-2.5">
                  {m.hasFile
                    ? <span className="inline-flex items-center gap-1 text-emerald-700"><Check size={14} aria-hidden="true" /> {formatMb(m.modelSizeBytes)}</span>
                    : <span className="text-amber-700">Chưa có file</span>}
                </td>
                <td className="px-4 py-2.5 text-xs text-gray-600">{formatDateTime(m.updatedAt)}</td>
                <td className="px-4 py-2.5">
                  <div className="flex justify-end gap-1">
                    <button type="button" onClick={() => setDialog({ kind: 'edit', model: m })} aria-label={`Sửa ${m.name}`} className="rounded p-1.5 text-blue-700 hover:bg-blue-50"><Pencil size={16} /></button>
                    <button type="button" onClick={() => setDialog({ kind: 'upload', model: m })} aria-label={`Tải file cho ${m.name}`} className="rounded p-1.5 text-gray-700 hover:bg-gray-100"><Upload size={16} /></button>
                    <button type="button" onClick={() => void remove(m)} aria-label={`Xoá ${m.name}`} className="rounded p-1.5 text-red-700 hover:bg-red-50"><Trash2 size={16} /></button>
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {totalPages > 1 && (
        <div className="flex items-center justify-end gap-2 text-sm">
          <button type="button" disabled={page <= 1} onClick={() => setPage(p => p - 1)} className="rounded border border-gray-300 px-2 py-1 disabled:opacity-50">Trước</button>
          <span>Trang {page}/{totalPages}</span>
          <button type="button" disabled={page >= totalPages} onClick={() => setPage(p => p + 1)} className="rounded border border-gray-300 px-2 py-1 disabled:opacity-50">Sau</button>
        </div>
      )}

      {dialog?.kind === 'create' && (
        <Modal title="Tạo model" onClose={() => setDialog(null)}>
          <ModelForm regions={regions} onCancel={() => setDialog(null)}
            onSubmit={async v => { await createModel(v); setDialog(null); await load(); }} />
        </Modal>
      )}
      {dialog?.kind === 'edit' && (
        <Modal title="Sửa model" onClose={() => setDialog(null)}>
          <ModelForm initial={dialog.model} regions={regions} onCancel={() => setDialog(null)}
            onSubmit={async v => {
              await updateModel(dialog.model.id, { ...v, modelScale: dialog.model.modelScale, modelPositionY: dialog.model.modelPositionY });
              setDialog(null);
              await load();
            }} />
        </Modal>
      )}
      {dialog?.kind === 'upload' && (
        <Modal title={`Tải file .glb — ${dialog.model.name}`} onClose={() => setDialog(null)}>
          <ModelUploader modelId={dialog.model.id}
            onUploaded={async () => { setDialog(null); await load(); }}
            onCancel={() => setDialog(null)} />
        </Modal>
      )}
    </div>
  );
}
