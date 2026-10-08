'use client';

import { useCallback, useEffect, useState } from 'react';
import { X, Loader2, Eye, EyeOff, MonitorSmartphone } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import {
  adminCheckpoints, DEFAULT_RADIUS, RADIUS_MAX, RADIUS_MIN, type AdminCheckpointDetail,
} from '@/lib/adminCheckpoints';
import type { PlaceType } from '@/lib/destinationsApi';
import { CoordinateInput } from './CoordinateInput';
import { GpsCheckButton } from './GpsCheckButton';
import { CheckpointImages } from './CheckpointImages';
import { GuestPreview } from './GuestPreview';

export interface RegionOption { id: string; name: string; slug: string; provinceCode: string | null }

interface Props {
  /** null = tạo mới. */
  checkpointId: string | null;
  regions: RegionOption[];
  onClose: () => void;
  onSaved: (message: string) => void;
}

const PLACE_TYPES: { value: PlaceType; label: string }[] = [
  { value: 'spot', label: 'Điểm (đền, chùa, bảo tàng, cầu)' },
  { value: 'complex', label: 'Quần thể / phố cổ' },
  { value: 'town', label: 'Thị trấn / khu du lịch' },
  { value: 'vast', label: 'Vịnh, đảo, đèo (tâm tại bến/điểm đón)' },
];

const EMPTY = {
  nameVi: '', name: '', regionId: '', latitude: '', longitude: '', placeType: 'spot' as PlaceType, radius: 150,
  summaryVi: '', summaryEn: '', storyVi: '', storyEn: '', sources: '', isActive: true,
};
type Form = typeof EMPTY;

const fromDetail = (d: AdminCheckpointDetail): Form => ({
  nameVi: d.nameVi ?? '', name: d.name, regionId: d.regionId ?? '', latitude: String(d.latitude), longitude: String(d.longitude),
  placeType: d.placeType, radius: d.radius, summaryVi: d.summaryVi ?? '', summaryEn: d.summaryEn ?? '',
  storyVi: d.storyVi ?? '', storyEn: d.storyEn ?? '', sources: d.sources ?? '', isActive: d.isActive,
});

const inputCls = 'w-full mt-1 px-3 py-2 border border-gray-200 rounded-lg text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500';
const Dot = ({ show }: { show: boolean }) =>
  show ? <span className="inline-block w-2 h-2 ml-1 rounded-full bg-amber-500 align-middle" aria-label="thiếu nội dung" /> : null;

/** V3-18: form điểm check-in / điểm đến — tab Chung, Nội dung (VI/EN), Ảnh. */
export function CheckpointForm({ checkpointId, regions, onClose, onSaved }: Props) {
  const [id, setId] = useState(checkpointId);
  const [detail, setDetail] = useState<AdminCheckpointDetail | null>(null);
  const [form, setForm] = useState<Form>(EMPTY);
  const [tab, setTab] = useState<'general' | 'content' | 'images'>('general');
  const [lang, setLang] = useState<'vi' | 'en'>('vi');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [preview, setPreview] = useState(false);

  const load = useCallback(async (cid: string) => {
    const d = await adminCheckpoints.get(cid);
    setDetail(d);
    setForm(fromDetail(d));
  }, []);

  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải chi tiết khi mở form sửa
  useEffect(() => { if (checkpointId) void load(checkpointId); }, [checkpointId, load]);

  const set = <K extends keyof Form>(key: K, value: Form[K]) => setForm((f) => ({ ...f, [key]: value }));
  const region = regions.find((r) => r.id === form.regionId);
  const missVi = !form.nameVi.trim() || !form.summaryVi.trim() || !form.storyVi.trim();
  const missEn = !form.name.trim() || !form.summaryEn.trim() || !form.storyEn.trim();

  const save = async () => {
    setError('');
    const latitude = parseFloat(form.latitude);
    const longitude = parseFloat(form.longitude);
    if (!form.name.trim()) { setError('Cần tên tiếng Anh (tab Nội dung → EN).'); return; }
    if (isNaN(latitude) || isNaN(longitude)) { setError('Tọa độ chưa hợp lệ.'); return; }
    setBusy(true);
    const body = {
      name: form.name.trim(), nameVi: form.nameVi.trim(), regionId: form.regionId || undefined,
      latitude, longitude, radius: form.radius, placeType: form.placeType,
      summaryVi: form.summaryVi, summaryEn: form.summaryEn, storyVi: form.storyVi, storyEn: form.storyEn,
      sources: form.sources, isActive: form.isActive,
    };
    try {
      if (id) {
        await adminCheckpoints.patch(id, body);
        await load(id);
        onSaved('Đã lưu điểm đến.');
      } else {
        const created = await adminCheckpoints.create({ ...body, region: region?.name ?? '' });
        setId(created.id);
        await load(created.id);
        setTab('images');
        onSaved('Đã tạo điểm đến — thêm ảnh rồi bật công khai.');
      }
    } catch (e) { setError(adminErrorText(e)); }
    setBusy(false);
  };

  const togglePublish = async () => {
    if (!id || !detail) return;
    setBusy(true);
    setError('');
    try {
      await adminCheckpoints.patch(id, { isPublished: !detail.isPublished });
      await load(id);
      onSaved(detail.isPublished ? 'Đã gỡ công khai.' : 'Đã công khai điểm đến.');
    } catch (e) { setError(adminErrorText(e)); }
    setBusy(false);
  };

  const tabBtn = (key: typeof tab, label: React.ReactNode) => (
    <button type="button" role="tab" aria-selected={tab === key} onClick={() => setTab(key)} disabled={key === 'images' && !id}
      className={`px-3 py-2 text-sm border-b-2 ${tab === key ? 'border-emerald-600 text-emerald-700 font-semibold' : 'border-transparent text-gray-500'} disabled:opacity-40`}>
      {label}
    </button>
  );

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4" role="dialog" aria-modal="true" aria-labelledby="cp-form-title">
      <div className="bg-white rounded-2xl shadow-xl w-full max-w-2xl max-h-[92vh] flex flex-col">
        <div className="flex items-center justify-between p-5 border-b border-gray-100">
          <div>
            <h2 id="cp-form-title" className="font-bold text-gray-900 text-lg">{id ? (form.nameVi || form.name) : 'Thêm điểm đến'}</h2>
            {detail && (
              <p className="text-xs text-gray-500">
                {detail.isPublished ? 'Đang công khai' : 'Chưa công khai'}{detail.slug ? ` · slug: ${detail.slug}` : ''}
              </p>
            )}
          </div>
          <button onClick={onClose} aria-label="Đóng" className="p-1 text-gray-400 hover:text-gray-700 rounded-lg"><X className="w-5 h-5" /></button>
        </div>

        <div role="tablist" className="flex gap-1 px-5 border-b border-gray-100">
          {tabBtn('general', 'Chung')}
          {tabBtn('content', <>Nội dung<Dot show={missVi || missEn} /></>)}
          {tabBtn('images', `Ảnh${detail ? ` (${detail.images.length})` : ''}`)}
        </div>

        <div className="p-5 overflow-y-auto space-y-4 flex-1">
          {tab === 'general' && (
            <>
              <label className="block text-sm font-medium text-gray-700">Tỉnh / thành
                <select value={form.regionId} onChange={(e) => set('regionId', e.target.value)} className={inputCls}>
                  <option value="">— Chọn tỉnh —</option>
                  {regions.map((r) => <option key={r.id} value={r.id}>{r.name}{r.provinceCode ? '' : ' (chưa gắn mã tỉnh)'}</option>)}
                </select>
              </label>
              <label className="block text-sm font-medium text-gray-700">Loại điểm
                <select value={form.placeType}
                  onChange={(e) => { const t = e.target.value as PlaceType; setForm((f) => ({ ...f, placeType: t, radius: DEFAULT_RADIUS[t] })); }}
                  className={inputCls}>
                  {PLACE_TYPES.map((t) => <option key={t.value} value={t.value}>{t.label} — {DEFAULT_RADIUS[t.value]} m</option>)}
                </select>
              </label>
              <label className="block text-sm font-medium text-gray-700">Bán kính check-in: <strong>{form.radius} m</strong>
                <input type="range" min={RADIUS_MIN} max={RADIUS_MAX} step={10} value={form.radius}
                  onChange={(e) => set('radius', Number(e.target.value))} className="w-full mt-1 accent-emerald-600" />
              </label>
              <CoordinateInput latitude={form.latitude} longitude={form.longitude} provinceCode={region?.provinceCode ?? null}
                onChange={(la, lo) => setForm((f) => ({ ...f, latitude: la, longitude: lo }))} />
              <GpsCheckButton latitude={parseFloat(form.latitude)} longitude={parseFloat(form.longitude)} radius={form.radius} />
              <label className="flex items-center gap-2 text-sm text-gray-700">
                <input type="checkbox" checked={form.isActive} onChange={(e) => set('isActive', e.target.checked)} />
                Cho phép check-in
              </label>
            </>
          )}

          {tab === 'content' && (
            <>
              <div className="flex gap-2" role="tablist" aria-label="Ngôn ngữ">
                {(['vi', 'en'] as const).map((l) => (
                  <button key={l} type="button" role="tab" aria-selected={lang === l} onClick={() => setLang(l)}
                    className={`px-3 py-1 text-sm rounded-full border ${lang === l ? 'bg-emerald-600 text-white border-emerald-600' : 'border-gray-300 text-gray-600'}`}>
                    {l === 'vi' ? 'Tiếng Việt' : 'English'}<Dot show={l === 'vi' ? missVi : missEn} />
                  </button>
                ))}
              </div>
              {lang === 'vi' ? (
                <>
                  <label className="block text-sm font-medium text-gray-700">Tên
                    <input value={form.nameVi} onChange={(e) => set('nameVi', e.target.value)} className={inputCls} /></label>
                  <label className="block text-sm font-medium text-gray-700">Tóm tắt (≤ 25 từ)
                    <textarea rows={2} value={form.summaryVi} onChange={(e) => set('summaryVi', e.target.value)} className={inputCls} /></label>
                  <label className="block text-sm font-medium text-gray-700">Câu chuyện (180–300 từ, markdown nhẹ)
                    <textarea rows={12} value={form.storyVi} onChange={(e) => set('storyVi', e.target.value)} className={inputCls} /></label>
                </>
              ) : (
                <>
                  <label className="block text-sm font-medium text-gray-700">Name *
                    <input value={form.name} onChange={(e) => set('name', e.target.value)} className={inputCls} /></label>
                  <label className="block text-sm font-medium text-gray-700">Summary (≤ 25 words)
                    <textarea rows={2} value={form.summaryEn} onChange={(e) => set('summaryEn', e.target.value)} className={inputCls} /></label>
                  <label className="block text-sm font-medium text-gray-700">Story (160–260 words, light markdown)
                    <textarea rows={12} value={form.storyEn} onChange={(e) => set('storyEn', e.target.value)} className={inputCls} /></label>
                </>
              )}
              <label className="block text-sm font-medium text-gray-700">Nguồn (mỗi dòng 1 URL)
                <textarea rows={3} value={form.sources} onChange={(e) => set('sources', e.target.value)} className={inputCls} /></label>
            </>
          )}

          {tab === 'images' && id && detail && (
            <CheckpointImages checkpointId={id} images={detail.images} onChange={() => void load(id)} />
          )}

          {error && <p role="alert" className="text-sm text-red-600">{error}</p>}
        </div>

        <div className="flex items-center justify-between gap-2 p-5 border-t border-gray-100">
          {detail ? (
            <div className="flex gap-2">
              <button type="button" onClick={togglePublish} disabled={busy}
                className="flex items-center gap-2 px-3 py-2 text-sm border border-gray-300 rounded-lg hover:bg-gray-50 disabled:opacity-50">
                {detail.isPublished ? <><EyeOff className="w-4 h-4" /> Gỡ công khai</> : <><Eye className="w-4 h-4" /> Công khai</>}
              </button>
              <button type="button" onClick={() => setPreview(true)} title="Popup y như khách sẽ thấy trên bản đồ (bản đã lưu)"
                className="flex items-center gap-2 px-3 py-2 text-sm border border-gray-300 rounded-lg hover:bg-gray-50">
                <MonitorSmartphone className="w-4 h-4" /> Xem trước như khách
              </button>
            </div>
          ) : <span />}
          <div className="flex gap-2">
            <button onClick={onClose} className="px-4 py-2 text-sm text-gray-600 hover:bg-gray-100 rounded-lg">Đóng</button>
            <button onClick={save} disabled={busy}
              className="flex items-center gap-2 px-4 py-2 text-sm bg-emerald-600 hover:bg-emerald-700 text-white rounded-lg disabled:opacity-50">
              {busy && <Loader2 className="w-4 h-4 animate-spin" />} {id ? 'Lưu' : 'Tạo'}
            </button>
          </div>
        </div>
      </div>
      {preview && detail && <GuestPreview detail={detail} onClose={() => setPreview(false)} />}
    </div>
  );
}
