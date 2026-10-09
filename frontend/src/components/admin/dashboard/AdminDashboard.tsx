'use client';

import { useCallback, useEffect, useState } from 'react';
import Link from 'next/link';
import { adminErrorText } from '@/lib/adminApi';
import { adminSystemApi, type AuditLogItem, type ErrorLogItem, type HealthResponse } from '@/lib/adminReports';
import { auditLabel, shortTraceId } from '@/components/admin/auditLabels';
import StatTile from './StatTile';

const DOT: Record<string, { cls: string; label: string }> = {
  ok: { cls: 'bg-emerald-500', label: 'Ổn' },
  skipped: { cls: 'bg-amber-400', label: 'Chưa cấu hình' },
  down: { cls: 'bg-red-500', label: 'Lỗi' },
};

export function formatUptime(sec: number): string {
  const d = Math.floor(sec / 86400), h = Math.floor((sec % 86400) / 3600), m = Math.floor((sec % 3600) / 60);
  if (d > 0) return `${d} ngày ${h} giờ`;
  if (h > 0) return `${h} giờ ${m} phút`;
  return `${m} phút`;
}

const fmt = (iso: string) => new Date(iso).toLocaleString('vi-VN');

export default function AdminDashboard() {
  const [health, setHealth] = useState<HealthResponse | null>(null);
  const [errors, setErrors] = useState<ErrorLogItem[]>([]);
  const [audit, setAudit] = useState<AuditLogItem[]>([]);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    const [h, e, a] = await Promise.allSettled([
      adminSystemApi.health(),
      adminSystemApi.errors({ pageSize: 10 }),
      adminSystemApi.audit({ pageSize: 10 }),
    ]);
    if (h.status === 'fulfilled') setHealth(h.value);
    if (e.status === 'fulfilled') setErrors(e.value.items);
    if (a.status === 'fulfilled') setAudit(a.value.items);
    const failed = [h, e, a].find(r => r.status === 'rejected') as PromiseRejectedResult | undefined;
    setError(failed ? adminErrorText(failed.reason) : '');
  }, []);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- tải lần đầu rồi tự làm mới 60 s
    void load();
    const id = window.setInterval(() => void load(), 60_000);
    return () => window.clearInterval(id);
  }, [load]);

  const rows: [string, keyof Pick<HealthResponse, 'database' | 'storage' | 'email' | 'ai'>][] =
    [['Cơ sở dữ liệu', 'database'], ['Lưu trữ R2', 'storage'], ['Email', 'email'], ['AI', 'ai']];

  return (
    <div className="space-y-5">
      {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>}

      <div className="grid gap-4 lg:grid-cols-3">
        <section className="rounded-xl border border-stone-200 bg-white p-4 shadow-sm lg:col-span-2">
          <h2 className="mb-3 flex items-center gap-2 text-sm font-semibold text-muc">
            Sức khoẻ hệ thống
            {health && (
              <span className={`rounded-full px-2 py-0.5 text-[11px] ${health.status === 'ok' ? 'bg-emerald-100 text-emerald-700' : 'bg-red-100 text-red-700'}`}>
                {health.status === 'ok' ? 'Bình thường' : 'Suy giảm'}
              </span>
            )}
            <Link href="/admin/system/health" className="ml-auto text-xs font-normal text-blue-700 hover:underline">Xem chi tiết</Link>
          </h2>
          {!health ? <p className="text-sm text-chu-phu">Đang tải…</p> : (
            <ul className="divide-y divide-stone-100 text-sm">
              {rows.map(([label, key]) => {
                const c = health[key];
                const dot = DOT[c.status] ?? DOT.down;
                return (
                  <li key={key} className="flex items-center gap-3 py-2">
                    <span className={`h-2.5 w-2.5 shrink-0 rounded-full ${dot.cls}`} aria-hidden="true" />
                    <span className="w-32 text-muc">{label}</span>
                    <span className="text-xs font-medium text-stone-700">{dot.label}</span>
                    <span className="ml-auto text-xs text-chu-phu">{c.detail}</span>
                  </li>
                );
              })}
            </ul>
          )}
        </section>
        <div className="grid grid-cols-2 gap-3 lg:grid-cols-1">
          <StatTile label="Lỗi 24 giờ qua" value={health?.errorsLast24h ?? '—'} />
          <StatTile label="Thời gian chạy" value={health ? formatUptime(health.uptimeSeconds) : '—'} hint={health ? `Phiên bản ${health.version}` : undefined} />
        </div>
      </div>

      <div className="grid gap-4 lg:grid-cols-2">
        <section className="rounded-xl border border-stone-200 bg-white p-4 shadow-sm">
          <div className="mb-3 flex items-center justify-between">
            <h2 className="text-sm font-semibold text-muc">Lỗi mới nhất</h2>
            <Link href="/admin/system/errors" className="text-xs text-blue-700 hover:underline">Xem tất cả</Link>
          </div>
          {errors.length === 0 ? <p className="text-sm text-chu-phu">Không có lỗi nào.</p> : (
            <ul className="divide-y divide-stone-100 text-sm">
              {errors.map(e => (
                <li key={e.id}>
                  <Link href={`/admin/system/errors?traceId=${shortTraceId(e.traceId)}`} className="flex items-center gap-2 py-2 hover:bg-stone-50">
                    <code className="rounded bg-stone-100 px-1.5 py-0.5 text-[11px]">{shortTraceId(e.traceId)}</code>
                    <span className="truncate text-muc">{e.path ?? e.message}</span>
                    <span className="ml-auto shrink-0 text-[11px] text-chu-phu">{e.errorCode ?? e.statusCode} · {fmt(e.createdAt)}</span>
                  </Link>
                </li>
              ))}
            </ul>
          )}
        </section>
        <section className="rounded-xl border border-stone-200 bg-white p-4 shadow-sm">
          <div className="mb-3 flex items-center justify-between">
            <h2 className="text-sm font-semibold text-muc">Thao tác nhân viên mới nhất</h2>
            <Link href="/admin/system/audit" className="text-xs text-blue-700 hover:underline">Xem tất cả</Link>
          </div>
          {audit.length === 0 ? <p className="text-sm text-chu-phu">Chưa có thao tác nào.</p> : (
            <ul className="divide-y divide-stone-100 text-sm">
              {audit.map(a => (
                <li key={a.id} className="flex items-center gap-2 py-2">
                  <span className={`h-2 w-2 shrink-0 rounded-full ${a.success ? 'bg-emerald-500' : 'bg-red-500'}`} aria-label={a.success ? 'Thành công' : 'Thất bại'} />
                  <span className="text-muc">{a.staffUsername ?? '—'}</span>
                  <span className="truncate text-stone-700">{auditLabel(a.action)}</span>
                  <span className="ml-auto shrink-0 text-[11px] text-chu-phu">{fmt(a.createdAt)}</span>
                </li>
              ))}
            </ul>
          )}
        </section>
      </div>
    </div>
  );
}
