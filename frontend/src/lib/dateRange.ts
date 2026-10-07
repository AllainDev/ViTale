/** "Đến ngày" (YYYY-MM-DD) ⇒ mốc loại trừ = ngày hôm sau, cho API lọc `createdAt < to`. */
export function nextDay(date: string): string {
  if (!date) return '';
  const d = new Date(date + 'T00:00:00Z');
  d.setUTCDate(d.getUTCDate() + 1);
  return d.toISOString().slice(0, 10);
}
