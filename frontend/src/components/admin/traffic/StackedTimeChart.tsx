'use client';

import { Bar, BarChart, BarStack, ResponsiveContainer } from 'recharts';
import { keyLabel, toChartRows } from '@/lib/adminTraffic';
import { colorOf, timeAxes, TimeChartCard, type TimeChartProps } from './AreaTimeChart';

/** Cột chồng theo thời gian: khoá đầu ở đáy, viền trắng 2px (1px mỗi phía cạnh chung) ⇒ khe 2px giữa 2 đoạn; bo góc đỉnh cả cột. */
export default function StackedTimeChart({ title, series, unit, bucket }: TimeChartProps) {
  return (
    <TimeChartCard title={title} series={series}>
      <ResponsiveContainer width="100%" height="100%">
        <BarChart data={toChartRows(series)} margin={{ top: 6, right: 8, left: -8, bottom: 0 }}>
          {timeAxes(bucket, unit)}
          <BarStack radius={[3, 3, 0, 0]}>
            {series.keys.map((k, i) => (
              <Bar key={k} dataKey={k} name={keyLabel(k)} fill={colorOf(i)} stroke="#fff" strokeWidth={2} maxBarSize={28} />
            ))}
          </BarStack>
        </BarChart>
      </ResponsiveContainer>
    </TimeChartCard>
  );
}
