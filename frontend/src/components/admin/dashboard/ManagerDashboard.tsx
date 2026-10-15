'use client';

import { useCallback, useEffect, useState } from 'react';
import Link from 'next/link';
import { Download } from 'lucide-react';
import { Bar, BarChart, CartesianGrid, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { adminErrorText, downloadAdminFile } from '@/lib/adminApi';
import { adminReportsApi, type InsightsResponse, type KeyCount, type OverviewResponse } from '@/lib/adminReports';
import { REQUEST_STATUS_LABEL, REQUEST_TYPE_LABEL } from '@/components/admin/requests/requestLabels';
import { formatMinor } from '@/lib/adminPayments';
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

const FUNNEL_LABEL: Record<string, string> = {
  guide_open: 'Mở hướng dẫn viên', demo_question: 'Hỏi câu demo', login: 'Đăng nhập',
  unlock: 'Mở khoá búp bê', chat_3: 'Trò chuyện ≥ 3 câu',
};
const pct = (x: number) => `${Math.round(x * 1000) / 10}%`;

/** V3-19: nhóm số liệu trả lời 1 câu hỏi kinh doanh. */
function Group({ title, question, children }: { title: string; question: string; children: React.ReactNode }) {
  return (
    <section className="space-y-3">
      <div>
        <h2 className="font-heading text-lg text-muc">{title}</h2>
        <p className="text-xs text-chu-phu">{question}</p>
      </div>
      {children}
    </section>
  );
}

function SplitList({ title, rows, total }: { title: string; rows: KeyCount[]; total: number }) {
  return (
    <div className="rounded-xl border border-stone-200 bg-white p-4 shadow-sm">
      <h3 className="mb-2 text-sm font-semibold text-muc">{title}</h3>
      {rows.length === 0 ? <p className="text-sm text-chu-phu">Chưa có dữ liệu</p> : (
        <ul className="space-y-1.5 text-sm">
          {rows.map(r => (
            <li key={r.key} className="flex items-center gap-2">
              <span className="w-28 shrink-0 truncate text-muc" title={r.key}>{r.key}</span>
              <span className="h-2 flex-1 overflow-hidden rounded bg-stone-100">
                <span className="block h-full bg-hong-sen" style={{ width: `${total ? (r.count / total) * 100 : 0}%` }} />
              </span>
              <span className="w-10 text-right tabular-nums text-chu-phu">{r.count}</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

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
  const [ins, setIns] = useState<InsightsResponse | null>(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);

  const choose = (p: Preset) => {
    setPreset(p);
    if (p !== 'custom') { setFrom(vnToday(-(p - 1))); setTo(vnToday()); }
  };

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const [o, i] = await Promise.all([adminReportsApi.overview({ from, to }), adminReportsApi.insights({ from, to })]);
      setData(o); setIns(i); setError('');
    }
    catch (e) { setError(adminErrorText(e)); }
    finally { setLoading(false); }
  }, [from, to]);
  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải số liệu khi đổi khoảng ngày
  useEffect(() => { void load(); }, [load]);

  const exportCsv = (dataset: 'claims' | 'requests' | 'checkins') =>
    downloadAdminFile(adminReportsApi.exportPath({ dataset, from, to }), `report-${dataset}.csv`).catch(e => setError(adminErrorText(e)));

  const shortDate = (d: string) => d.slice(8, 10) + '/' + d.slice(5, 7);
  const sum = (xs: { count: number }[]) => xs.reduce((a, x) => a + x.count, 0);
  const statusRows = (ins?.requests.byStatus ?? []).map(s => ({ ...s, label: REQUEST_STATUS_LABEL[s.status] ?? s.status }));
  const newRequests = sum(ins?.requests.byType ?? []);

  return (
    <div className="space-y-8">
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
      {loading && !ins && <p className="text-sm text-chu-phu">Đang tải…</p>}

      {data && ins && (
        <>
          <Group title="Bán hàng & lô QR" question="Lô nào bán chậm? Búp bê nào được mở khoá nhiều?">
            <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
              <StatTile label="Mã QR đã tạo" value={data.tokens.generated} />
              <StatTile label="Kích hoạt trong kỳ" value={ins.sales.claimed} />
              <StatTile label="Tỉ lệ kích hoạt (toàn bộ)" value={pct(data.tokens.claimRate)} />
              <StatTile label="Lô đang theo dõi" value={ins.sales.batches.length} />
            </div>
            <div className="grid gap-4 lg:grid-cols-2">
              <ChartCard title="Kích hoạt búp bê theo ngày" empty={sum(ins.sales.claimsByDay) === 0}>
                <ResponsiveContainer width="100%" height="100%">
                  <LineChart data={ins.sales.claimsByDay} margin={{ top: 4, right: 8, left: -20, bottom: 0 }}>
                    <CartesianGrid stroke={GRID} vertical={false} />
                    <XAxis dataKey="date" tickFormatter={shortDate} tick={AXIS} tickLine={false} axisLine={false} minTickGap={16} />
                    <YAxis allowDecimals={false} tick={AXIS} tickLine={false} axisLine={false} />
                    <Tooltip labelFormatter={l => shortDate(String(l))} formatter={v => [v, 'Kích hoạt']} />
                    <Line type="monotone" dataKey="count" stroke={PRIMARY} strokeWidth={2} dot={false} activeDot={{ r: 4 }} />
                  </LineChart>
                </ResponsiveContainer>
              </ChartCard>
              <ChartCard title="Top búp bê được kích hoạt" empty={ins.sales.claimsByDoll.length === 0}>
                <ResponsiveContainer width="100%" height="100%">
                  <BarChart data={ins.sales.claimsByDoll} layout="vertical" margin={{ top: 4, right: 16, left: 8, bottom: 0 }}>
                    <CartesianGrid stroke={GRID} horizontal={false} />
                    <XAxis type="number" allowDecimals={false} tick={AXIS} tickLine={false} axisLine={false} />
                    <YAxis type="category" dataKey="name" width={110} tick={AXIS} tickLine={false} axisLine={false} />
                    <Tooltip formatter={v => [v, 'Kích hoạt']} cursor={{ fill: '#F5F5F4' }} />
                    <Bar dataKey="count" fill={PRIMARY} radius={[0, 4, 4, 0]} maxBarSize={18} />
                  </BarChart>
                </ResponsiveContainer>
              </ChartCard>
            </div>
            <div className="overflow-x-auto rounded-xl border border-stone-200 bg-white shadow-sm">
              <table className="w-full text-sm">
                <caption className="px-4 pt-3 text-left text-sm font-semibold text-muc">Tỉ lệ kích hoạt theo lô (thấp nhất trước)</caption>
                <thead className="text-left text-xs text-chu-phu">
                  <tr><th className="px-4 py-2">Lô</th><th className="px-2 py-2">Búp bê</th><th className="px-2 py-2 text-right">Phát hành</th><th className="px-2 py-2 text-right">Kích hoạt</th><th className="px-2 py-2 text-right">Tỉ lệ</th><th className="px-4 py-2 text-right">Trung vị ngày tới kích hoạt</th></tr>
                </thead>
                <tbody>
                  {ins.sales.batches.length === 0 && <tr><td colSpan={6} className="px-4 py-3 text-chu-phu">Chưa có lô</td></tr>}
                  {ins.sales.batches.map(b => (
                    <tr key={b.id} className="border-t border-stone-100">
                      <td className="px-4 py-2 text-muc">{b.label}</td>
                      <td className="px-2 py-2">{b.doll}</td>
                      <td className="px-2 py-2 text-right tabular-nums">{b.issued}</td>
                      <td className="px-2 py-2 text-right tabular-nums">{b.claimed}</td>
                      <td className="px-2 py-2 text-right tabular-nums">{pct(b.rate)}</td>
                      <td className="px-4 py-2 text-right tabular-nums">{b.medianDaysToClaim ?? '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </Group>

          <Group title="Thanh toán Premium" question="Tháng này thu được bao nhiêu? (tháng hiện tại giờ VN, không theo khoảng ngày đã chọn)">
            <div className="grid gap-3 md:grid-cols-2">
              <StatTile label="Doanh thu tháng này"
                value={`${formatMinor(data.paymentsMonthUsdCents, 'USD')} · ${formatMinor(data.paymentsMonthVnd, 'VND')}`}
                hint="Chỉ đơn đã trả — không tính đơn đã hoàn / bị rút lại" />
              <Link href="/admin/payments" className="flex items-center rounded-xl border border-stone-200 bg-white p-4 text-sm font-medium text-hong-sen shadow-sm hover:bg-stone-50">
                Mở trang Thanh toán (đơn, giao dịch chưa khớp) →
              </Link>
            </div>
          </Group>

          <Group title="Phễu khách" question="Khách rơi ở bước nào? (số phiên trình duyệt có làm bước đó)">
            <div className="rounded-xl border border-stone-200 bg-white p-4 shadow-sm">
              <ol className="space-y-2 text-sm">
                {ins.funnel.map((f, i) => {
                  const top = ins.funnel[0].sessions || 1;
                  const prev = i > 0 ? ins.funnel[i - 1].sessions : 0;
                  return (
                    <li key={f.step} className="flex items-center gap-3">
                      <span className="w-40 shrink-0 text-muc">{FUNNEL_LABEL[f.step] ?? f.step}</span>
                      <span className="h-3 flex-1 overflow-hidden rounded bg-stone-100">
                        <span className="block h-full bg-hong-sen" style={{ width: `${(f.sessions / top) * 100}%` }} />
                      </span>
                      <span className="w-12 text-right tabular-nums">{f.sessions}</span>
                      <span className="w-16 text-right text-xs tabular-nums text-chu-phu">{i > 0 && prev > 0 ? pct(f.sessions / prev) : ''}</span>
                    </li>
                  );
                })}
              </ol>
            </div>
          </Group>

          <Group title="Phiếu yêu cầu" question="Có phiếu nào bị bỏ quên? Phản hồi có kịp trong 24 giờ?">
            <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
              <StatTile label="Phiếu mới" value={newRequests} />
              <StatTile label="Phản hồi đầu (trung vị)" value={ins.requests.medianFirstResponseHours == null ? '—' : `${ins.requests.medianFirstResponseHours} giờ`} />
              <StatTile label="Chờ quá 24 giờ" value={pct(ins.requests.over24hRate)} />
              <StatTile label="Đang quá hạn" value={ins.requests.overdue.length} hint="Mới, chưa ai nhận, > 24 giờ" />
            </div>
            <div className="grid gap-4 lg:grid-cols-2">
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
              <div className="rounded-xl border border-stone-200 bg-white p-4 shadow-sm">
                <h3 className="mb-2 text-sm font-semibold text-muc">Phiếu quá hạn — xử lý ngay</h3>
                {ins.requests.overdue.length === 0 ? <p className="text-sm text-chu-phu">Không có phiếu nào quá hạn 🎉</p> : (
                  <ul className="divide-y divide-stone-100 text-sm">
                    {ins.requests.overdue.map(r => (
                      <li key={r.id} className="flex items-center gap-2 py-1.5">
                        <Link href={`/admin/requests?id=${r.id}`} className="font-mono text-xs text-hong-sen underline-offset-2 hover:underline">{r.code}</Link>
                        <span className="text-chu-phu">{REQUEST_TYPE_LABEL[r.type] ?? r.type}</span>
                        <span className="ml-auto tabular-nums text-do-son">{Math.round(r.hoursWaiting)} giờ</span>
                      </li>
                    ))}
                  </ul>
                )}
              </div>
            </div>
          </Group>

          <Group title="Du lịch & check-in" question="Tỉnh nào đông? Khách có hay bị từ chối check-in (GPS lệch, quá xa)?">
            <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
              <StatTile label="Check-in thành công" value={ins.checkins.total} />
              <StatTile label="Lượt thử" value={ins.checkins.attempts} />
              <StatTile label="Bị từ chối / lỗi" value={ins.checkins.rejected} hint={ins.checkins.attempts ? pct(ins.checkins.rejected / ins.checkins.attempts) : undefined} />
              <StatTile label="Tỉnh có check-in" value={ins.checkins.byProvince.length} />
            </div>
            <div className="grid gap-4 lg:grid-cols-3">
              <SplitList title="Theo tỉnh" rows={ins.checkins.byProvince.map(x => ({ key: x.province, count: x.count }))} total={ins.checkins.total} />
              <SplitList title="Top điểm" rows={ins.checkins.topCheckpoints.map(x => ({ key: x.name, count: x.count }))} total={ins.checkins.total} />
              <SplitList title="Lý do bị từ chối" rows={ins.checkins.reasons.map(x => ({ key: x.reason, count: x.count }))} total={ins.checkins.rejected} />
            </div>
          </Group>

          <Group title="Khách là ai" question="Ngôn ngữ, quốc gia, thiết bị (theo phiên)">
            <div className="grid gap-4 lg:grid-cols-3">
              <SplitList title="Ngôn ngữ" rows={ins.audience.lang} total={ins.audience.sessions} />
              <SplitList title="Quốc gia" rows={ins.audience.country} total={ins.audience.sessions} />
              <SplitList title="Thiết bị" rows={ins.audience.device} total={ins.audience.sessions} />
            </div>
          </Group>

          <Group title="Chi phí chat" question="Mỗi ngày bao nhiêu câu, tốn bao nhiêu token so với ngân sách?">
            <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
              <StatTile label="Câu hỏi (thành viên)" value={ins.chat.byDay.reduce((a, d) => a + d.member, 0)} />
              <StatTile label="Câu hỏi (có búp bê)" value={ins.chat.byDay.reduce((a, d) => a + d.premium, 0)} />
              <StatTile label="Ngân sách token / ngày" value={ins.chat.dailyTokenBudget.toLocaleString('vi-VN')} />
              <StatTile label="Nghi chèn lệnh (prompt injection)" value={ins.chat.injectionFlags} hint="Nhật ký lỗi giữ 30 ngày" />
            </div>
            <div className="grid gap-4 lg:grid-cols-2">
              <ChartCard title="Câu hỏi mỗi ngày" empty={ins.chat.byDay.every(d => d.member + d.premium === 0)}>
                <ResponsiveContainer width="100%" height="100%">
                  <BarChart data={ins.chat.byDay} margin={{ top: 4, right: 8, left: -20, bottom: 0 }}>
                    <CartesianGrid stroke={GRID} vertical={false} />
                    <XAxis dataKey="date" tickFormatter={shortDate} tick={AXIS} tickLine={false} axisLine={false} minTickGap={16} />
                    <YAxis allowDecimals={false} tick={AXIS} tickLine={false} axisLine={false} />
                    <Tooltip labelFormatter={l => shortDate(String(l))} />
                    <Bar dataKey="member" name="Thành viên" stackId="q" fill="#D6A85B" />
                    <Bar dataKey="premium" name="Có búp bê" stackId="q" fill={PRIMARY} />
                  </BarChart>
                </ResponsiveContainer>
              </ChartCard>
              <ChartCard title="Token mỗi ngày (đường ngang = ngân sách)" empty={ins.chat.byDay.every(d => d.tokens === 0)}>
                <ResponsiveContainer width="100%" height="100%">
                  <LineChart data={ins.chat.byDay.map(d => ({ ...d, budget: ins.chat.dailyTokenBudget }))} margin={{ top: 4, right: 8, left: 8, bottom: 0 }}>
                    <CartesianGrid stroke={GRID} vertical={false} />
                    <XAxis dataKey="date" tickFormatter={shortDate} tick={AXIS} tickLine={false} axisLine={false} minTickGap={16} />
                    <YAxis tick={AXIS} tickLine={false} axisLine={false} />
                    <Tooltip labelFormatter={l => shortDate(String(l))} />
                    <Line type="monotone" dataKey="tokens" name="Token" stroke={PRIMARY} strokeWidth={2} dot={false} />
                    <Line type="monotone" dataKey="budget" name="Ngân sách" stroke="#A8A29E" strokeDasharray="4 4" dot={false} />
                  </LineChart>
                </ResponsiveContainer>
              </ChartCard>
            </div>
          </Group>
        </>
      )}
    </div>
  );
}
