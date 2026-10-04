/** V17: ô số liệu — số lớn tabular-nums + nhãn, không mũi tên tăng/giảm giả. */
export default function StatTile({ label, value, hint }: { label: string; value: string | number; hint?: string }) {
  return (
    <div className="rounded-xl border border-stone-200 bg-white p-4 shadow-sm">
      <div className="text-2xl font-bold tabular-nums text-muc">{value}</div>
      <div className="mt-1 text-xs font-medium text-chu-phu">{label}</div>
      {hint && <div className="mt-0.5 text-[11px] text-chu-phu/80">{hint}</div>}
    </div>
  );
}
