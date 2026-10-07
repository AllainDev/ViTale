'use client';

import { useCallback, useEffect, useState } from 'react';
import { Download } from 'lucide-react';
import { Bar, BarChart, CartesianGrid, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { adminErrorText, downloadAdminFile } from '@/lib/adminApi';
import { adminReportsApi, type OverviewResponse } from '@/lib/adminReports';
import { REQUEST_STATUS_LABEL } from '@/components/admin/requests/requestLabels';
import StatTile from './StatTile';

const PRIMARY = '#B83A72';
const GRID = '#E7E5E4';
const AXIS = { fontSize: 11, fill: '#78716C' };

/** Ngày hôm nay theo giờ VN, dạng YYYY-MM-DD. */
export function vnToday(offsetDays = 0): string {
  const d = new Date(Date.now() + 7 * 3600_000 + offsetDays * 86_400_000);
  return d.toISOString().slice(0, 10);
}

type Preset = 7 | 30 | 90 | 'custom';

function ChartCard({ title, empty, children }: { title: string; empty: boolean; children: React.ReactNode }) {
  return (
    <section className="rounded-xl border border-stone-200 bg-white p-4 shadow-sm">
      <h2 className="mb-3 text-sm font-semibold text-muc">{title}</h2>
      {empty
        ? <p className="flex h-56 items-center justify-center text-sm text-chu-phu">Chưa có dữ liệu trong khoảng này</p>
        : <div className="h-56">{children}</div>}
    </section>
  );
}

export default function ManagerDashboard() {
  const [preset, setPreset] = useState<Preset>(30);
  const [from, setFrom] = useState(vnToday(-29));
  const [to, setTo] = useState(vnToday());
  const [data, setData] = useState<OverviewResponse | null>(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);

  const choose = (p: Preset) => {
    setPreset(p);
    if (p !== 'custom') { setFrom(vnToday(-(p - 1))); setTo(vnToday()); }
  };

  const load = useCallback(async () => {
    setLoading(true);
    try { setData(await adminReportsApi.overview({ from, to })); setError(''); }
    catch (e) { setError(adminErrorText(e)); }
    finally { setLoading(false); }
  }, [from, to]);
  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải số liệu khi đổi khoảng ngày
  useEffect(() => { void load(); }, [load]);

  const exportCsv = (dataset: 'claims' | 'requests' | 'checkins') =>
    downloadAdminFile(adminReportsApi.exportPath({ dataset, from, to }), `report-${dataset}.csv`).catch(e => setError(adminErrorText(e)));

  const shortDate = (d: string) => d.slice(8, 10) + '/' + d.slice(5, 7);
  const sum = (xs: { count: number }[]) => xs.reduce((a, x) => a + x.count, 0);
  const statusRows = (data?.requests.byStatus ?? []).map(s => ({ ...s, label: REQUEST_STATUS_LABEL[s.status] ?? s.status }));
  const newRequests = sum(data?.requests.byType ?? []);

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-end gap-2">
        <div role="group" aria-label="Khoảng thời gian" className="inline-flex overflow-hidden rounded-lg border border-stone-300 bg-white text-sm">
          {([7, 30, 90, 'custom'] as Preset[]).map(p => (
            <button key={p} type="button" aria-pressed={preset === p} onClick={() => choose(p)}
              className={`px-3 py-1.5 ${preset === p ? 'bg-hong-sen text-white' : 'hover:bg-stone-50'}`}>
              {p === 'custom' ? 'Tuỳ chọn' : `${p} ngày`}
            </button>
          ))}
        </div>
        {preset === 'custom' && (
          <>
            <label className="text-xs text-chu-phu">Từ <input type="date" value={from} max={to} onChange={e => setFrom(e.target.value)} className="ml-1 h-8 rounded-md border border-stone-300 px-2 text-sm" /></label>
            <label className="text-xs text-chu-phu">Đến <input type="date" value={to} min={from} onChange={e => setTo(e.target.value)} className="ml-1 h-8 rounded-md border border-stone-300 px-2 text-sm" /></label>
          </>
        )}
        <div className="ml-auto flex flex-wrap gap-1.5">
          {(['claims', 'requests', 'checkins'] as const).map(d => (
            <button key={d} type="button" onClick={() => void exportCsv(d)}
              className="inline-flex items-center gap-1 rounded-md border border-stone-300 bg-white px-2.5 py-1.5 text-xs hover:bg-stone-50">
              <Download size={13} aria-hidden="true" /> CSV {d === 'claims' ? 'kích hoạt' : d === 'requests' ? 'phiếu' : 'check-in'}
            </button>
          ))}
        </div>
      </div>

      {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>}
      {loading && !data && <p className="text-sm text-chu-phu">Đang tải…</p>}

      {data && (
        <>
          <div className="grid grid-cols-2 gap-3 md:grid-cols-4 xl:grid-cols-7">
            <StatTile label="Mã QR đã tạo" value={data.tokens.generated} />
            <StatTile label="Đã kích hoạt" value={data.tokens.claimed} />
            <StatTile label="Tỉ lệ kích hoạt" value={`${Math.round(data.tokens.claimRate * 1000) / 10}%`} />
            <StatTile label="Phiếu mới" value={newRequests} />
            <StatTile label="Phản hồi trung vị" value={data.requests.medianFirstResponseHours == null ? '—' : `${data.requests.medianFirstResponseHours} giờ`} />
            <StatTile label="Check-in" value={data.checkins.total} />
            <StatTile label="Người dùng mới" value={data.newUsers.total} />
          </div>

          <div className="grid gap-4 lg:grid-cols-2">
            <ChartCard title="Kích hoạt búp bê theo ngày" empty={sum(data.claimsByDay) === 0}>
              <ResponsiveContainer width="100%" height="100%">
                <LineChart data={data.claimsByDay} margin={{ top: 4, right: 8, left: -20, bottom: 0 }}>
                  <CartesianGrid stroke={GRID} vertical={false} />
                  <XAxis dataKey="date" tickFormatter={shortDate} tick={AXIS} tickLine={false} axisLine={false} minTickGap={16} />
                  <YAxis allowDecimals={false} tick={AXIS} tickLine={false} axisLine={false} />
                  <Tooltip labelFormatter={l => shortDate(String(l))} formatter={v => [v, 'Kích hoạt']} />
                  <Line type="monotone" dataKey="count" stroke={PRIMARY} strokeWidth={2} dot={false} activeDot={{ r: 4 }} />
                </LineChart>
              </ResponsiveContainer>
            </ChartCard>

            <ChartCard title="Top búp bê được kích hoạt" empty={data.claimsByDoll.length === 0}>
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={data.claimsByDoll} layout="vertical" margin={{ top: 4, right: 16, left: 8, bottom: 0 }}>
                  <CartesianGrid stroke={GRID} horizontal={false} />
                  <XAxis type="number" allowDecimals={false} tick={AXIS} tickLine={false} axisLine={false} />
                  <YAxis type="category" dataKey="name" width={110} tick={AXIS} tickLine={false} axisLine={false} />
                  <Tooltip formatter={v => [v, 'Kích hoạt']} cursor={{ fill: '#F5F5F4' }} />
                  <Bar dataKey="count" fill={PRIMARY} radius={[0, 4, 4, 0]} maxBarSize={18} />
                </BarChart>
              </ResponsiveContainer>
            </ChartCard>

            <ChartCard title="Phiếu theo trạng thái" empty={statusRows.length === 0}>
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={statusRows} margin={{ top: 4, right: 8, left: -20, bottom: 0 }}>
                  <CartesianGrid stroke={GRID} vertical={false} />
                  <XAxis dataKey="label" tick={AXIS} tickLine={false} axisLine={false} interval={0} />
                  <YAxis allowDecimals={false} tick={AXIS} tickLine={false} axisLine={false} />
                  <Tooltip formatter={v => [v, 'Phiếu']} cursor={{ fill: '#F5F5F4' }} />
                  <Bar dataKey="count" fill={PRIMARY} radius={[4, 4, 0, 0]} maxBarSize={32} />
                </BarChart>
              </ResponsiveContainer>
            </ChartCard>

            <ChartCard title="Top điểm check-in" empty={data.topCheckpoints.length === 0}>
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={data.topCheckpoints} layout="vertical" margin={{ top: 4, right: 16, left: 8, bottom: 0 }}>
                  <CartesianGrid stroke={GRID} horizontal={false} />
                  <XAxis type="number" allowDecimals={false} tick={AXIS} tickLine={false} axisLine={false} />
                  <YAxis type="category" dataKey="name" width={110} tick={AXIS} tickLine={false} axisLine={false} />
                  <Tooltip formatter={v => [v, 'Check-in']} cursor={{ fill: '#F5F5F4' }} />
                  <Bar dataKey="count" fill={PRIMARY} radius={[0, 4, 4, 0]} maxBarSize={18} />
                </BarChart>
              </ResponsiveContainer>
            </ChartCard>
          </div>
        </>
      )}
    </div>
  );
}
