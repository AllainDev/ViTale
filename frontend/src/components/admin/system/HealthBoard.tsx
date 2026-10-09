'use client';

import { useCallback, useEffect, useState } from 'react';
import { RefreshCw } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { adminSystemApi, type HealthDetailResponse, type HealthItem, type HealthLevel } from '@/lib/adminReports';

// V3-21: trả lời trong 5 giây "có gì đang lỗi, quá tải, hoặc sắp chạm giới hạn miễn phí?".
const LEVEL: Record<HealthLevel, { label: string; chip: string; bar: string }> = {
  crit: { label: 'Nguy cấp', chip: 'bg-red-100 text-red-700', bar: 'border-l-red-500' },
  warn: { label: 'Cần để ý', chip: 'bg-amber-100 text-amber-800', bar: 'border-l-amber-400' },
  ok: { label: 'Ổn', chip: 'bg-emerald-100 text-emerald-700', bar: 'border-l-emerald-400' },
  skip: { label: 'Chưa đo', chip: 'bg-stone-100 text-stone-600', bar: 'border-l-stone-300' },
};
const STROKE: Record<HealthLevel, string> = { crit: '#DC2626', warn: '#D97706', ok: '#059669', skip: '#A8A29E' };

const ago = (iso: string) => {
  const m = Math.round((Date.now() - new Date(iso).getTime()) / 60000);
  return m < 1 ? 'vừa xong' : m < 60 ? `${m} phút trước` : `${Math.round(m / 60)} giờ trước`;
};

/** Sparkline 24 h bằng SVG thuần. */
function Spark({ points, status }: { points: { v: number | null }[]; status: HealthLevel }) {
  const vs = points.map(p => p.v).filter((v): v is number => v != null);
  if (vs.length < 2) return null;
  const max = Math.max(...vs), min = Math.min(...vs), span = max - min || 1;
  const d = vs.map((v, i) => `${(i / (vs.length - 1)) * 100},${28 - ((v - min) / span) * 26}`).join(' ');
  return (
    <svg viewBox="0 0 100 30" preserveAspectRatio="none" className="h-8 w-full" aria-label="Diễn biến 24 giờ">
      <polyline points={d} fill="none" stroke={STROKE[status]} strokeWidth={1.5} vectorEffect="non-scaling-stroke" />
    </svg>
  );
}

function ItemCard({ item, history }: { item: HealthItem; history?: { v: number | null }[] }) {
  const l = LEVEL[item.status] ?? LEVEL.skip;
  return (
    <article className={`rounded-xl border border-l-4 border-stone-200 bg-white p-4 shadow-sm ${l.bar}`} aria-label={item.title}>
      <div className="flex items-center gap-2">
        <h2 className="text-sm font-semibold text-muc">{item.title}</h2>
        <span className={`ml-auto rounded-full px-2 py-0.5 text-[11px] font-medium ${l.chip}`}>{l.label}</span>
      </div>
      <p className="mt-1.5 text-sm text-stone-700">{item.summary}</p>
      {item.lines && item.lines.length > 0 && (
        <ul className="mt-2 space-y-0.5 text-xs text-chu-phu">{item.lines.map(x => <li key={x}>{x}</li>)}</ul>
      )}
      {item.note && <p className="mt-2 text-[11px] text-chu-phu">{item.note}</p>}
      {history && <div className="mt-2"><Spark points={history} status={item.status} /></div>}
    </article>
  );
}

export default function HealthBoard() {
  const [data, setData] = useState<HealthDetailResponse | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    try { setData(await adminSystemApi.healthDetail()); setError(''); }
    catch (e) { setError(adminErrorText(e)); }
  }, []);

  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải khi mở trang
  useEffect(() => { void load(); }, [load]);
  useEffect(() => {
    const id = window.setInterval(() => { if (document.visibilityState === 'visible') void load(); }, 60_000);
    return () => window.clearInterval(id);
  }, [load]);

  const measure = async () => {
    setBusy(true);
    try { await adminSystemApi.snapshotNow(); await load(); }
    catch (e) { setError(adminErrorText(e)); }
    finally { setBusy(false); }
  };

  const live = data?.live;
  const liveLevel = LEVEL[live?.status ?? 'skip'];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center gap-3 text-sm">
        {data?.overall && <span className={`rounded-full px-2.5 py-1 text-xs font-semibold ${LEVEL[data.overall].chip}`}>Tổng thể: {LEVEL[data.overall].label}</span>}
        <span className="text-chu-phu">{data?.updatedAt ? `Cập nhật lúc ${new Date(data.updatedAt).toLocaleString('vi-VN')} (${ago(data.updatedAt)})` : 'Chưa có lần đo nào'}</span>
        <button type="button" onClick={() => void measure()} disabled={busy}
          className="ml-auto inline-flex items-center gap-1.5 rounded-md border border-stone-300 bg-white px-3 py-1.5 text-xs hover:bg-stone-50 disabled:opacity-60">
          <RefreshCw size={13} className={busy ? 'animate-spin' : ''} aria-hidden="true" /> {busy ? 'Đang đo…' : 'Đo ngay'}
        </button>
      </div>

      {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>}

      {live && (
        <section className={`rounded-xl border border-l-4 border-stone-200 bg-white p-4 shadow-sm ${liveLevel.bar}`} aria-label="Instance đang trả lời">
          <div className="flex items-center gap-2">
            <h2 className="text-sm font-semibold text-muc">.NET — chỉ instance đang trả lời trang này</h2>
            <span className={`ml-auto rounded-full px-2 py-0.5 text-[11px] font-medium ${liveLevel.chip}`}>{liveLevel.label}</span>
          </div>
          <dl className="mt-2 grid grid-cols-2 gap-x-6 gap-y-1 text-sm sm:grid-cols-4">
            <div><dt className="text-xs text-chu-phu">GC heap</dt><dd className="tabular-nums">{live.gcHeapMb} MB</dd></div>
            <div><dt className="text-xs text-chu-phu">Hàng đợi thread pool</dt><dd className="tabular-nums">{live.threadPoolQueue}</dd></div>
            <div><dt className="text-xs text-chu-phu">Lỗi / phút (toàn hệ thống, 10 phút)</dt><dd className="tabular-nums">{live.errorsPerMinute}</dd></div>
            <div><dt className="text-xs text-chu-phu">DB SELECT 1</dt><dd className="tabular-nums">{live.dbLatencyMs == null ? 'LỖI' : `${live.dbLatencyMs} ms`}</dd></div>
          </dl>
        </section>
      )}

      {data && data.items.length === 0 && (
        <p className="rounded-md border border-stone-200 bg-white p-4 text-sm text-chu-phu">
          Chưa có số đo. Bấm “Đo ngay” hoặc bật job GitHub <code>health-snapshot</code> (xem docs/v3/V3-21-HUONG-DAN-SUC-KHOE.md).
        </p>
      )}

      <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
        {data?.items.map(i => <ItemCard key={i.key} item={i} history={data.history[i.key]} />)}
      </div>
    </div>
  );
}
