'use client';

import { Area, AreaChart, ResponsiveContainer } from 'recharts';
import { deltaText, fmtNum, SERIES_COLORS } from '@/lib/adminTraffic';

/** Thẻ số: số lớn + % so kỳ trước + sparkline (không trục). `value` chuỗi ⇒ hiện nguyên, không tính %. */
export default function TrafficKpi({ label, value, previous, spark }: {
  label: string; value: string | number; previous: number | null; spark: number[];
}) {
  const delta = typeof value === 'number' && previous !== null ? deltaText(value, previous) : null;
  const color = SERIES_COLORS[0];
  return (
    <div className="rounded-xl border border-stone-200 bg-white p-4 shadow-sm">
      <p className="text-xs font-medium text-chu-phu">{label}</p>
      <div className="mt-1 flex items-baseline gap-2">
        <span className="text-2xl font-semibold tabular-nums text-muc">{typeof value === 'number' ? fmtNum(value) : value}</span>
        {delta && <span className="text-xs tabular-nums text-chu-phu" title="So với kỳ trước cùng độ dài">{delta}</span>}
      </div>
      <div className="mt-2 h-9" aria-hidden="true">
        <ResponsiveContainer width="100%" height="100%">
          <AreaChart data={spark.map(v => ({ v }))} margin={{ top: 2, right: 0, left: 0, bottom: 0 }}>
            <Area type="monotone" dataKey="v" stroke={color} strokeWidth={1.5} fill={color} fillOpacity={0.12}
              dot={false} isAnimationActive={false} />
          </AreaChart>
        </ResponsiveContainer>
      </div>
    </div>
  );
}
