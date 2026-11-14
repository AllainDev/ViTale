import { fmtNum, keyLabel, SERIES_COLORS, type TrafficKeyCount } from '@/lib/adminTraffic';

/** Thanh ngang xếp hạng (kiểu SplitList ở ManagerDashboard), độ dài theo dòng lớn nhất. */
export default function RankList({ title, rows }: { title: string; rows: TrafficKeyCount[] }) {
  const max = Math.max(1, ...rows.map(r => r.count));
  return (
    <section className="rounded-xl border border-stone-200 bg-white p-4 shadow-sm">
      <h3 className="mb-2 text-sm font-semibold text-muc">{title}</h3>
      {rows.length === 0 ? <p className="text-sm text-chu-phu">Chưa có dữ liệu</p> : (
        <ul className="space-y-1.5 text-sm">
          {rows.map(r => (
            <li key={r.key} className="grid grid-cols-[44%_1fr_3.5rem] items-center gap-2.5">
              <span className="truncate text-muc" title={r.key}>{keyLabel(r.key)}</span>
              <span className="h-1.5 overflow-hidden rounded bg-stone-100">
                <span className="block h-full rounded" style={{ width: `${(r.count / max) * 100}%`, background: SERIES_COLORS[0] }} />
              </span>
              <span className="text-right tabular-nums text-chu-phu">{fmtNum(r.count)}</span>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
