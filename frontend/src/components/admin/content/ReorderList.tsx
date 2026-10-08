'use client';

import { useState } from 'react';
import { ChevronUp, ChevronDown, GripVertical, Loader2 } from 'lucide-react';

export interface ReorderItem { id: string; label: string; sub?: string }

interface Props {
  items: ReorderItem[];
  /** Lưu thứ tự mới (toàn bộ danh sách, sortOrder = vị trí) — 1 request ⇒ không trùng sort_order. */
  onSave: (ids: string[]) => Promise<void>;
}

/** V3-18: kéo-thả (chuột) + nút ↑↓ (bàn phím) để sắp xếp điểm đến trong 1 tỉnh. */
export function ReorderList({ items: initial, onSave }: Props) {
  const [items, setItems] = useState(initial);
  const [dragId, setDragId] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const dirty = items.some((it, i) => it.id !== initial[i]?.id);

  const moveTo = (from: number, to: number) => {
    if (to < 0 || to >= items.length || from === to) return;
    const next = [...items];
    const [it] = next.splice(from, 1);
    next.splice(to, 0, it);
    setItems(next);
  };

  const save = async () => {
    setSaving(true);
    try { await onSave(items.map((i) => i.id)); } finally { setSaving(false); }
  };

  return (
    <div className="space-y-3">
      <ol className="space-y-1" aria-label="Thứ tự điểm đến">
        {items.map((it, i) => (
          <li key={it.id} draggable
            onDragStart={() => setDragId(it.id)}
            onDragOver={(e) => { e.preventDefault(); if (dragId && dragId !== it.id) moveTo(items.findIndex((x) => x.id === dragId), i); }}
            onDragEnd={() => setDragId(null)}
            className={`flex items-center gap-2 p-2 bg-white border rounded-lg ${dragId === it.id ? 'border-emerald-500 opacity-60' : 'border-gray-200'}`}>
            <GripVertical className="w-4 h-4 text-gray-400 cursor-grab" aria-hidden="true" />
            <span className="w-6 text-xs text-gray-400">{i + 1}</span>
            <span className="flex-1 text-sm text-gray-800">{it.label}{it.sub && <span className="ml-2 text-xs text-gray-500">{it.sub}</span>}</span>
            <button type="button" aria-label={`Đưa ${it.label} lên`} disabled={i === 0} onClick={() => moveTo(i, i - 1)}
              className="p-1 text-gray-500 hover:text-gray-900 disabled:opacity-30"><ChevronUp className="w-4 h-4" /></button>
            <button type="button" aria-label={`Đưa ${it.label} xuống`} disabled={i === items.length - 1} onClick={() => moveTo(i, i + 1)}
              className="p-1 text-gray-500 hover:text-gray-900 disabled:opacity-30"><ChevronDown className="w-4 h-4" /></button>
          </li>
        ))}
      </ol>
      <button type="button" onClick={save} disabled={!dirty || saving}
        className="flex items-center gap-2 px-4 py-2 text-sm bg-emerald-600 text-white rounded-lg hover:bg-emerald-700 disabled:opacity-50">
        {saving && <Loader2 className="w-4 h-4 animate-spin" />} Lưu thứ tự
      </button>
    </div>
  );
}
