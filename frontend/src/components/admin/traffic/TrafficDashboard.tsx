'use client';

import { useEffect, useState, type ReactNode } from 'react';
import { adminErrorText } from '@/lib/adminApi';
import { adminTrafficApi, fmtNum, keyLabel, pointSums, type TrafficResponse, type TrafficSeries } from '@/lib/adminTraffic';
import { vnToday } from '@/components/admin/dashboard/ManagerDashboard';
import AreaTimeChart from './AreaTimeChart';
import RankList from './RankList';
import StackedTimeChart from './StackedTimeChart';
import TrafficKpi from './TrafficKpi';

type Range = '24h' | '7d' | '30d' | 'custom';
const RANGES: [Range, string][] = [['24h', '24 giờ'], ['7d', '7 ngày'], ['30d', '30 ngày'], ['custom', 'Tuỳ chọn']];
const DEVICES = ['mobile', 'desktop', 'tablet'];
const REFRESH_MS = 60_000;

/** TB câu / người chat, 1 chữ số thập phân; không ai chat ⇒ null. */
const avg = (questions: number, chatters: number) => (chatters ? Math.round((questions / chatters) * 10) / 10 : null);

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="space-y-3">
      <h2 className="font-heading text-lg text-muc">{title}</h2>
      {children}
    </section>
  );
}

function FilterSelect({ label, all, value, options, onChange }: {
  label: string; all: string; value: string; options: string[]; onChange: (v: string) => void;
}) {
  const opts = options.filter(k => k !== 'other');
  if (value && !opts.includes(value)) opts.unshift(value);
  return (
    <select aria-label={label} value={value} onChange={e => onChange(e.target.value)}
      className="h-8 rounded-lg border border-stone-300 bg-white px-2 text-sm">
      <option value="">{all}</option>
      {opts.map(k => <option key={k} value={k}>{keyLabel(k)}</option>)}
    </select>
  );
}

export default function TrafficDashboard() {
  const [range, setRange] = useState<Range>('24h');
  const [from, setFrom] = useState(vnToday(-6));
  const [to, setTo] = useState(vnToday());
  const [device, setDevice] = useState('');
  const [country, setCountry] = useState('');
  const [path, setPath] = useState('');
  const [data, setData] = useState<TrafficResponse | null>(null);
  const [error, setError] = useState('');
  // Tuỳ chọn lọc lấy từ lần tải gần nhất khi bộ lọc đó đang trống (phản hồi đã lọc chỉ còn đúng giá trị đã chọn).
  const [countryOpts, setCountryOpts] = useState<string[]>([]);
  const [pathOpts, setPathOpts] = useState<string[]>([]);

  // Tải khi đổi khoảng / bộ lọc, tự tải lại mỗi 60 giây; `alive` chặn kết quả cũ ghi đè kết quả mới.
  useEffect(() => {
    let alive = true;
    const when = range === 'custom' ? { from, to } : { range };
    const load = () => adminTrafficApi.get({ ...when, device, country, path }).then(
      d => {
        if (!alive) return;
        setData(d); setError('');
        if (!country) setCountryOpts((d.rankings.countries ?? []).map(r => r.key));
        if (!path) setPathOpts((d.rankings.pages ?? []).map(r => r.key));
      },
      e => { if (alive) setError(adminErrorText(e)); });
    void load();
    const id = setInterval(() => void load(), REFRESH_MS);
    return () => { alive = false; clearInterval(id); };
  }, [range, from, to, device, country, path]);

  const per = data?.bucket === 'day' ? 'theo ngày' : 'theo giờ';
  const tokens: TrafficSeries | null = data && {
    keys: ['tokens'],
    points: data.tokensByDay.map(d => ({ at: `${d.date}T00:00:00`, values: { tokens: d.tokens } })),
  };
  const chatSums = data ? pointSums(data.chatByTier) : [];
  const chatterSums = data ? pointSums(data.chatters) : [];

  return (
    <div className="space-y-8">
      <div className="flex flex-wrap items-end gap-2">
        <div role="group" aria-label="Khoảng thời gian" className="inline-flex overflow-hidden rounded-lg border border-stone-300 bg-white text-sm">
          {RANGES.map(([r, label]) => (
            <button key={r} type="button" aria-pressed={range === r} onClick={() => setRange(r)}
              className={`px-3 py-1.5 ${range === r ? 'bg-hong-sen text-white' : 'hover:bg-stone-50'}`}>
              {label}
            </button>
          ))}
        </div>
        {range === 'custom' && (
          <>
            <label className="text-xs text-chu-phu">Từ <input type="date" value={from} max={to} onChange={e => setFrom(e.target.value)} className="ml-1 h-8 rounded-md border border-stone-300 px-2 text-sm" /></label>
            <label className="text-xs text-chu-phu">Đến <input type="date" value={to} min={from} onChange={e => setTo(e.target.value)} className="ml-1 h-8 rounded-md border border-stone-300 px-2 text-sm" /></label>
          </>
        )}
        <div className="ml-auto flex flex-wrap gap-1.5">
          <FilterSelect label="Lọc thiết bị" all="Mọi thiết bị" value={device} options={DEVICES} onChange={setDevice} />
          <FilterSelect label="Lọc quốc gia" all="Mọi quốc gia" value={country}
            options={countryOpts} onChange={setCountry} />
          <FilterSelect label="Lọc trang" all="Mọi trang" value={path}
            options={pathOpts} onChange={setPath} />
        </div>
      </div>

      {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>}
      {!data && !error && <p className="text-sm text-chu-phu">Đang tải…</p>}

      {data && tokens && (
        <>
          <div className="grid grid-cols-2 gap-3 md:grid-cols-3 xl:grid-cols-5">
            <TrafficKpi label="Người dùng duy nhất" value={data.totals.visitors} previous={data.previous.visitors} spark={pointSums(data.visitors)} />
            <TrafficKpi label="Lượt xem trang" value={data.totals.pageViews} previous={data.previous.pageViews} spark={pointSums(data.pageViews)} />
            <TrafficKpi label="Câu chat" value={data.totals.chatQuestions} previous={data.previous.chatQuestions} spark={chatSums} />
            <TrafficKpi label="TB câu / người chat" value={avg(data.totals.chatQuestions, data.totals.chatters) ?? '—'}
              previous={avg(data.previous.chatQuestions, data.previous.chatters) ?? 0}
              spark={chatSums.map((q, i) => (chatterSums[i] ? q / chatterSums[i] : 0))} />
            <TrafficKpi label="Tài khoản mới" value={data.totals.newAccounts} previous={data.previous.newAccounts} spark={pointSums(data.newAccounts)} />
          </div>

          <Section title="Lưu lượng">
            <div className="grid gap-4 lg:grid-cols-2">
              <AreaTimeChart title={`Người dùng duy nhất ${per}`} series={data.visitors} unit="người" bucket={data.bucket} />
              <AreaTimeChart title={`Lượt xem trang ${per}`} series={data.pageViews} unit="lượt" bucket={data.bucket} />
              <StackedTimeChart title="Lượt xem theo trang" series={data.pages} unit="lượt" bucket={data.bucket} />
              <AreaTimeChart title="Người mới vs. quay lại" series={data.newVsReturning} unit="người" bucket={data.bucket} />
            </div>
          </Section>

          <Section title="Thiết bị & nơi truy cập">
            <div className="grid gap-4 lg:grid-cols-2">
              <StackedTimeChart title={`Loại thiết bị ${per}`} series={data.devices} unit="lượt xem" bucket={data.bucket} />
              <StackedTimeChart title={`Hệ điều hành ${per}`} series={data.os} unit="lượt xem" bucket={data.bucket} />
              <StackedTimeChart title={`Trình duyệt ${per}`} series={data.browsers} unit="lượt xem" bucket={data.bucket} />
              <StackedTimeChart title={`Quốc gia ${per}`} series={data.countries} unit="lượt xem" bucket={data.bucket} />
            </div>
          </Section>

          <Section title="Chat với Nàng Tấm">
            <div className="grid gap-4 lg:grid-cols-2">
              <StackedTimeChart title={`Câu chat ${per}`} series={data.chatByTier} unit="câu" bucket={data.bucket} />
              <AreaTimeChart title={`Số người chat ${per}`} series={data.chatters} unit="người" bucket={data.bucket} />
              <StackedTimeChart title="Lượt chạm hết hạn mức" series={data.limitHits} unit="lượt" bucket={data.bucket} />
              <StackedTimeChart title={`Token AI theo ngày · Ngân sách: ${fmtNum(data.dailyTokenBudget)} / ngày`}
                series={tokens} unit="token" bucket="day" />
            </div>
          </Section>

          <Section title="Xếp hạng (cả khoảng thời gian)">
            <div className="grid gap-4 lg:grid-cols-3">
              <RankList title="Trang xem nhiều nhất" rows={data.rankings.pages ?? []} />
              <RankList title="Quốc gia" rows={data.rankings.countries ?? []} />
              <RankList title="Màn hình" rows={data.rankings.screens ?? []} />
              <RankList title="Trình duyệt" rows={data.rankings.browsers ?? []} />
              <RankList title="Hệ điều hành" rows={data.rankings.os ?? []} />
            </div>
          </Section>
        </>
      )}
    </div>
  );
}
