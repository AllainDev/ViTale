'use client';

import type { ReactNode } from 'react';
import { Area, CartesianGrid, ComposedChart, Line, ResponsiveContainer, Tooltip, XAxis, YAxis, type TooltipContentProps } from 'recharts';
import { fmtNum, formatAt, keyLabel, SERIES_COLORS, toChartRows, type TrafficBucket, type TrafficSeries } from '@/lib/adminTraffic';

export interface TimeChartProps { title: string; series: TrafficSeries; unit: string; bucket: TrafficBucket }

const AXIS_TICK = { fontSize: 11, fill: '#78716C' };
const compact = new Intl.NumberFormat('vi-VN', { notation: 'compact', maximumFractionDigits: 1 });

export const colorOf = (i: number) => SERIES_COLORS[i % SERIES_COLORS.length];

/** Khung chung: tiêu đề, chú thích kèm tổng (≥ 2 khoá), vùng vẽ cao cố định. */
export function TimeChartCard({ title, series, children }: { title: string; series: TrafficSeries; children: ReactNode }) {
  const total = (k: string) => series.points.reduce((a, p) => a + (p.values[k] ?? 0), 0);
  return (
    <section className="rounded-xl border border-stone-200 bg-white p-4 shadow-sm">
      <h3 className="text-sm font-semibold text-muc">{title}</h3>
      {series.keys.length >= 2 && (
        <ul aria-label="Chú thích" className="mt-1.5 flex flex-wrap gap-x-3.5 gap-y-1 text-xs text-chu-phu">
          {series.keys.map((k, i) => (
            <li key={k} className="inline-flex items-center gap-1.5">
              <i className="inline-block size-2.5 rounded-[3px]" style={{ background: colorOf(i) }} aria-hidden="true" />
              {keyLabel(k)} <b className="font-semibold tabular-nums text-muc">{fmtNum(total(k))}</b>
            </li>
          ))}
        </ul>
      )}
      {series.points.length === 0
        ? <p className="flex h-52 items-center justify-center text-sm text-chu-phu">Chưa có dữ liệu trong khoảng này</p>
        : <div className="mt-2 h-52">{children}</div>}
    </section>
  );
}

/** Tooltip: thời điểm + từng khoá (ô màu, chữ màu chữ) + đơn vị. */
function TimeTooltip({ active, payload, label, bucket, unit }: TooltipContentProps & { bucket: TrafficBucket; unit: string }) {
  if (!active || !payload?.length) return null;
  return (
    <div className="rounded-lg border border-stone-200 bg-white px-3 py-2 text-xs shadow-md">
      <p className="mb-1 font-medium text-muc">{formatAt(String(label), bucket, true)}</p>
      <ul className="space-y-0.5">
        {payload.map(p => (
          <li key={String(p.dataKey)} className="flex items-center gap-1.5 text-chu-phu">
            <i className="inline-block size-2 rounded-sm" style={{ background: p.color }} aria-hidden="true" />
            {p.name}
            <span className="ml-auto pl-3 font-semibold tabular-nums text-muc">{fmtNum(Number(p.value))} {unit}</span>
          </li>
        ))}
      </ul>
    </div>
  );
}

/** Trục, lưới đứt nét nhạt và tooltip dùng chung cho biểu đồ đường và cột chồng. */
export function timeAxes(bucket: TrafficBucket, unit: string) {
  return [
    <CartesianGrid key="g" stroke="#E7E5E4" strokeDasharray="3 3" vertical={false} />,
    <XAxis key="x" dataKey="at" tickFormatter={v => formatAt(String(v), bucket)} tick={AXIS_TICK} tickLine={false}
      axisLine={false} minTickGap={24} />,
    <YAxis key="y" allowDecimals={false} tickFormatter={v => compact.format(Number(v))} tick={AXIS_TICK} tickLine={false}
      axisLine={false} width="auto" />,
    <Tooltip key="t" content={p => <TimeTooltip {...p} bucket={bucket} unit={unit} />} cursor={{ stroke: '#D6D3D1' }} />,
  ];
}

/** 1 khoá ⇒ area tô nhạt + đường 2px; ≥ 2 khoá ⇒ nhiều đường 2px. */
export default function AreaTimeChart({ title, series, unit, bucket }: TimeChartProps) {
  const single = series.keys.length === 1;
  return (
    <TimeChartCard title={title} series={series}>
      <ResponsiveContainer width="100%" height="100%">
        <ComposedChart data={toChartRows(series)} margin={{ top: 6, right: 8, left: 0, bottom: 0 }}>
          {timeAxes(bucket, unit)}
          {series.keys.map((k, i) => single
            ? <Area key={k} type="monotone" dataKey={k} name={keyLabel(k)} stroke={colorOf(i)} strokeWidth={2}
                fill={colorOf(i)} fillOpacity={0.12} dot={false} activeDot={{ r: 3 }} />
            : <Line key={k} type="monotone" dataKey={k} name={keyLabel(k)} stroke={colorOf(i)} strokeWidth={2}
                dot={false} activeDot={{ r: 3 }} />)}
        </ComposedChart>
      </ResponsiveContainer>
    </TimeChartCard>
  );
}
