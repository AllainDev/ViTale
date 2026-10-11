'use client';

import { useCallback, useEffect, useRef, useState } from 'react';
import { MapPin, Search, Edit2, Trash2, Plus, FileJson, ArrowUpDown, CheckCircle2, CircleDashed } from 'lucide-react';
import { adminFetch, adminErrorText } from '@/lib/adminApi';
import { adminCheckpoints, type AdminCheckpointRow } from '@/lib/adminCheckpoints';
import { AdminPagination } from '@/components/admin/AdminPagination';
import { CheckpointForm, type RegionOption } from '@/components/admin/content/CheckpointForm';
import { ReorderList } from '@/components/admin/content/ReorderList';
import { PROVINCES } from '@/components/admin/content/parseCoordinates';

const PLACE_LABEL: Record<string, string> = { spot: 'Điểm', complex: 'Quần thể', town: 'Thị trấn', vast: 'Vùng rộng' };
const selectCls = 'px-3 py-2 border border-gray-200 rounded-lg text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500';

/** V3-18: điểm check-in / điểm đến — lọc, sửa nội dung VI/EN + ảnh, sắp xếp trong tỉnh, nhập JSON (V3-11). */
export default function AdminCheckpointsPage() {
  const [rows, setRows] = useState<AdminCheckpointRow[]>([]);
  const [regions, setRegions] = useState<RegionOption[]>([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [province, setProvince] = useState('');
  const [published, setPublished] = useState('all');
  const [placeType, setPlaceType] = useState('');
  const [page, setPage] = useState(1);
  const [total, setTotal] = useState(0);
  const [reorderMode, setReorderMode] = useState(false);
  const [editingId, setEditingId] = useState<string | null | undefined>(undefined); // undefined = đóng, null = tạo mới
  const [toast, setToast] = useState<{ text: string; type: 'success' | 'error' } | null>(null);
  const fileRef = useRef<HTMLInputElement>(null);
  const pageSize = reorderMode ? 200 : 20;

  const showToast = (text: string, type: 'success' | 'error' = 'success') => {
    setToast({ text, type });
    setTimeout(() => setToast(null), 5000);
  };

  const fetchRows = useCallback(async () => {
    setLoading(true);
    try {
      const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
      if (search) params.set('search', search);
      if (province) params.set('provinceCode', province);
      if (published !== 'all') params.set('isPublished', published);
      if (placeType) params.set('placeType', placeType);
      const data = await adminCheckpoints.list(params);
      setRows(data.checkpoints || []);
      setTotal(data.total || 0);
    } catch (e) { showToast(adminErrorText(e), 'error'); }
    setLoading(false);
  }, [search, province, published, placeType, page, pageSize]);

  const fetchRegions = useCallback(async () => {
    try {
      const data = await adminFetch<{ regions: RegionOption[] }>('/admin/regions/options');
      setRegions(data.regions || []);
    } catch { /* non-critical */ }
  }, []);

  // eslint-disable-next-line react-hooks/set-state-in-effect -- fetch khi mount/khi bộ lọc đổi
  useEffect(() => { fetchRows(); }, [fetchRows]);
  // eslint-disable-next-line react-hooks/set-state-in-effect -- fetch khi mount
  useEffect(() => { fetchRegions(); }, [fetchRegions]);

  const handleImport = async (files: FileList | null) => {
    if (!files?.length) return;
    try {
      const items = await Promise.all([...files].map(async (f) => JSON.parse(await f.text())));
      const r = await adminCheckpoints.importJson(items);
      const errs = r.errors.map((e) => `${e.slug}: ${e.message}`).join(' · ');
      showToast(`Nhập ${r.created.length} mới, bỏ qua ${r.skipped.length} đã có${errs ? ` — lỗi: ${errs}` : ''}`, errs ? 'error' : 'success');
      fetchRows(); fetchRegions();
    } catch (e) { showToast(e instanceof SyntaxError ? `File JSON lỗi: ${e.message}` : adminErrorText(e), 'error'); }
    if (fileRef.current) fileRef.current.value = '';
  };

  const handlePublishReady = async () => {
    if (!confirm('Công khai tất cả điểm chưa công khai đã đủ tỉnh, câu chuyện EN/VI và ảnh?')) return;
    try {
      const r = await adminCheckpoints.publishReady();
      showToast(`Đã công khai ${r.published} điểm${r.skipped ? ` · ${r.skipped} điểm còn thiếu nội dung, chưa công khai` : ''}.`);
      fetchRows();
    } catch (e) { showToast(adminErrorText(e), 'error'); }
  };

  const handleDelete = async (row: AdminCheckpointRow) => {
    if (!confirm(`Xoá vĩnh viễn "${row.nameVi || row.name}"? Lịch sử check-in tại điểm này có thể bị ảnh hưởng.`)) return;
    try { await adminCheckpoints.remove(row.id); showToast('Đã xoá.'); fetchRows(); }
    catch (e) { showToast(adminErrorText(e), 'error'); }
  };

  const canReorder = !!province && !search && published === 'all' && !placeType;

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-gradient-to-br from-emerald-500 to-teal-600 flex items-center justify-center shadow">
            <MapPin className="w-5 h-5 text-white" />
          </div>
          <div>
            <h1 className="text-2xl font-bold text-gray-900">Điểm đến &amp; check-in</h1>
            <p className="text-sm text-gray-500">{total} điểm</p>
          </div>
        </div>
        <div className="flex gap-2">
          <input ref={fileRef} type="file" accept="application/json,.json" multiple className="hidden" onChange={(e) => handleImport(e.target.files)} />
          <button onClick={() => fileRef.current?.click()} title="Chọn các file content/destinations/<tỉnh>/<slug>.json — điểm đã có (cùng slug) được bỏ qua"
            className="flex items-center gap-2 px-4 py-2 border border-gray-300 hover:bg-gray-50 rounded-lg text-sm font-medium">
            <FileJson className="w-4 h-4" /> Nhập JSON
          </button>
          <button onClick={handlePublishReady} title="Công khai mọi điểm đã đủ tỉnh, câu chuyện EN/VI và ít nhất 1 ảnh"
            className="flex items-center gap-2 px-4 py-2 border border-emerald-600 text-emerald-700 hover:bg-emerald-50 rounded-lg text-sm font-medium">
            <CheckCircle2 className="w-4 h-4" /> Công khai điểm đủ nội dung
          </button>
          <button id="btn-create-checkpoint" onClick={() => setEditingId(null)}
            className="flex items-center gap-2 px-4 py-2 bg-emerald-600 hover:bg-emerald-700 text-white rounded-lg font-medium shadow-sm">
            <Plus className="w-4 h-4" /> Thêm điểm đến
          </button>
        </div>
      </div>

      <div className="bg-white rounded-xl shadow-sm border border-gray-200 p-4 flex flex-wrap gap-3">
        <div className="relative flex-1 min-w-[200px]">
          <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400" />
          <input id="checkpoint-search" type="text" placeholder="Tìm theo tên (VI/EN)…" value={search}
            onChange={(e) => { setSearch(e.target.value); setPage(1); }}
            className="w-full pl-9 pr-4 py-2 border border-gray-200 rounded-lg text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500" />
        </div>
        <select aria-label="Lọc theo tỉnh" value={province} onChange={(e) => { setProvince(e.target.value); setPage(1); setReorderMode(false); }} className={selectCls}>
          <option value="">Tất cả tỉnh</option>
          {PROVINCES.map((p) => <option key={p.code} value={p.code}>{p.name}</option>)}
        </select>
        <select aria-label="Lọc công khai" value={published} onChange={(e) => { setPublished(e.target.value); setPage(1); }} className={selectCls}>
          <option value="all">Công khai: tất cả</option>
          <option value="true">Đang công khai</option>
          <option value="false">Chưa công khai</option>
        </select>
        <select aria-label="Lọc loại" value={placeType} onChange={(e) => { setPlaceType(e.target.value); setPage(1); }} className={selectCls}>
          <option value="">Mọi loại</option>
          {Object.entries(PLACE_LABEL).map(([v, l]) => <option key={v} value={v}>{l}</option>)}
        </select>
        <button type="button" disabled={!canReorder} onClick={() => setReorderMode((m) => !m)}
          title={canReorder ? 'Sắp xếp thứ tự hiển thị trong tỉnh' : 'Chọn 1 tỉnh (bỏ các bộ lọc khác) để sắp xếp'}
          className={`flex items-center gap-2 px-3 py-2 text-sm rounded-lg border disabled:opacity-40 ${reorderMode ? 'bg-emerald-50 border-emerald-400 text-emerald-700' : 'border-gray-300'}`}>
          <ArrowUpDown className="w-4 h-4" /> Sắp xếp
        </button>
      </div>

      <div className="bg-white rounded-xl shadow-sm border border-gray-200 overflow-hidden">
        {loading ? (
          <div className="flex items-center justify-center h-48 text-gray-400">Đang tải...</div>
        ) : reorderMode && canReorder ? (
          <div className="p-4">
            <ReorderList key={rows.map((r) => r.id).join()}
              items={rows.map((r) => ({ id: r.id, label: r.nameVi || r.name, sub: r.isPublished ? 'công khai' : 'nháp' }))}
              onSave={async (ids) => {
                try {
                  await adminCheckpoints.reorder(ids.map((id, i) => ({ id, sortOrder: i })));
                  showToast('Đã lưu thứ tự.'); fetchRows();
                } catch (e) { showToast(adminErrorText(e), 'error'); }
              }} />
          </div>
        ) : rows.length === 0 ? (
          <div className="flex flex-col items-center justify-center h-48 text-gray-400 gap-2">
            <MapPin className="w-10 h-10 opacity-30" />
            <p>Không có điểm nào.</p>
          </div>
        ) : (
          <>
            <table className="w-full text-sm">
              <thead className="bg-gray-50 border-b border-gray-200">
                <tr>
                  <th className="px-4 py-3 text-left font-semibold text-gray-600">Tên</th>
                  <th className="px-4 py-3 text-left font-semibold text-gray-600">Tỉnh</th>
                  <th className="px-4 py-3 text-left font-semibold text-gray-600">Loại · bán kính</th>
                  <th className="px-4 py-3 text-center font-semibold text-gray-600">Nội dung</th>
                  <th className="px-4 py-3 text-center font-semibold text-gray-600">Công khai</th>
                  <th className="px-4 py-3 text-center font-semibold text-gray-600">Hành động</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100">
                {rows.map((c) => {
                  const missing = [!c.storyVi && 'chuyện VI', !c.storyEn && 'chuyện EN', c.imageCount === 0 && 'ảnh'].filter(Boolean);
                  return (
                    <tr key={c.id} className="hover:bg-gray-50">
                      <td className="px-4 py-3">
                        <div className="font-semibold text-gray-900">{c.nameVi || c.name}</div>
                        {c.nameVi && <div className="text-xs text-gray-500">{c.name}</div>}
                        {!c.isActive && <div className="text-xs text-red-500">Tắt check-in</div>}
                      </td>
                      <td className="px-4 py-3 text-gray-700">{c.regionName || '—'}{!c.provinceCode && <span className="ml-1 text-xs text-amber-600">(chưa gắn tỉnh)</span>}</td>
                      <td className="px-4 py-3 text-gray-600">{PLACE_LABEL[c.placeType] ?? c.placeType} · {c.radius} m</td>
                      <td className="px-4 py-3 text-center text-xs">
                        {missing.length ? <span className="text-amber-700">Thiếu {missing.join(', ')}</span> : <span className="text-emerald-700">Đủ · {c.imageCount} ảnh</span>}
                      </td>
                      <td className="px-4 py-3 text-center">
                        {c.isPublished
                          ? <CheckCircle2 className="inline w-5 h-5 text-emerald-600" aria-label="Đang công khai" />
                          : <CircleDashed className="inline w-5 h-5 text-gray-400" aria-label="Chưa công khai" />}
                      </td>
                      <td className="px-4 py-3">
                        <div className="flex items-center justify-center gap-2">
                          <button id={`btn-edit-checkpoint-${c.id}`} onClick={() => setEditingId(c.id)} title="Sửa"
                            className="p-1.5 text-blue-600 hover:bg-blue-50 rounded-lg"><Edit2 className="w-4 h-4" /></button>
                          <button id={`btn-delete-checkpoint-${c.id}`} onClick={() => handleDelete(c)} title="Xoá"
                            className="p-1.5 text-red-500 hover:bg-red-50 rounded-lg"><Trash2 className="w-4 h-4" /></button>
                        </div>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
            {total > pageSize && (
              <div className="border-t border-gray-100 px-4 py-2">
                <AdminPagination page={page} pageSize={pageSize} total={total} onChange={setPage} />
              </div>
            )}
          </>
        )}
      </div>

      {editingId !== undefined && (
        <CheckpointForm checkpointId={editingId} regions={regions}
          onClose={() => { setEditingId(undefined); fetchRows(); }}
          onSaved={(msg) => showToast(msg)} />
      )}

      {toast && (
        <div role="status" className={`fixed bottom-6 right-6 z-[60] max-w-md px-4 py-3 rounded-xl shadow-lg text-sm font-medium text-white ${toast.type === 'success' ? 'bg-emerald-600' : 'bg-red-600'}`}>
          {toast.text}
        </div>
      )}
    </div>
  );
}
