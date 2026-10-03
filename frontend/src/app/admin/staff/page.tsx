
'use client';

import { useCallback, useEffect, useState } from 'react';
import { Suspense } from 'react';
import { Plus, ShieldCheck } from 'lucide-react';
import { adminErrorText } from '@/lib/adminApi';
import { adminUsersApi, type StaffListItem } from '@/lib/adminUsers';
import { useStaff } from '@/context/StaffContext';

const ROLE_LABEL: Record<string, string> = { Admin: 'Quản trị kỹ thuật', Manager: 'Quản lý kinh doanh' };

function PageInner() {
  const { me } = useStaff();
  const [items, setItems] = useState<StaffListItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const r = await adminUsersApi.listStaff();
      setItems(r.items); setError('');
    } catch (err) { setError(adminErrorText(err)); } finally { setLoading(false); }
  }, []);
  // eslint-disable-next-line react-hooks/set-state-in-effect -- tải danh sách nhân viên khi mount
  useEffect(() => { void load(); }, [load]);

  return (
    <div className="space-y-4">
      <header className="flex items-center justify-between">
        <h1 className="flex items-center gap-2 text-2xl font-bold text-muc"><ShieldCheck size={24} aria-hidden="true" /> Nhân viên</h1>
        <button type="button" className="inline-flex h-9 items-center gap-1.5 rounded-md bg-hong-sen px-3 text-sm font-semibold text-white hover:opacity-90">
          <Plus size={14} /> Tạo nhân viên
        </button>
      </header>

      {error && <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-sm text-red-700">{error}</p>}

      <div className="overflow-x-auto rounded-xl border border-stone-200 bg-white shadow-sm">
        <table className="w-full text-sm">
          <thead className="border-b border-stone-200 bg-stone-50 text-left text-chu-phu">
            <tr>
              <th className="px-3 py-2 font-medium">Nhân viên</th>
              <th className="px-3 py-2 font-medium">Role</th>
              <th className="px-3 py-2 font-medium">Trạng thái</th>
              <th className="px-3 py-2 font-medium">2FA</th>
              <th className="px-3 py-2 font-medium">Đăng nhập</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr><td colSpan={5} className="px-3 py-6 text-center text-chu-phu">Đang tải…</td></tr>
            ) : items.length === 0 ? (
              <tr><td colSpan={5} className="px-3 py-6 text-center text-chu-phu">Chưa có nhân viên nào.</td></tr>
            ) : items.map(s => (
              <tr key={s.id} className="border-b border-stone-100 last:border-0">
                <td className="px-3 py-2 text-muc">
                  {s.displayName}{me?.id === s.id && <span className="ml-2 rounded bg-hong-phan/40 px-1.5 text-[10px] font-semibold text-hong-sen">Bạn</span>}<br />
                  <span className="text-xs text-chu-phu">@{s.username}</span>
                </td>
                <td className="px-3 py-2"><span className="rounded-full bg-stone-100 px-2 py-0.5 text-[11px] text-muc">{ROLE_LABEL[s.role] ?? s.role}</span></td>
                <td className="px-3 py-2 text-chu-phu">{!s.isActive ? <span className="text-stone-500">Đã tắt</span> : s.isLockedOut ? <span className="text-do-son">Bị khoá đăng nhập</span> : 'Hoạt động'}</td>
                <td className="px-3 py-2 text-chu-phu">—</td>
                <td className="px-3 py-2 text-xs text-chu-phu">{s.lastLoginAt ? new Date(s.lastLoginAt).toLocaleString('vi-VN') : '—'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <p className="text-xs text-chu-phu">Tip: tạo nhân viên + mật khẩu tạm hiển thị qua OneTimeSecret — bấm &ldquo;Tạo nhân viên&rdquo; để mở modal.</p>
    </div>
  );
}

export default function AdminStaffPage() {
  return (
    <Suspense fallback={<p className="text-chu-phu">Đang tải…</p>}>
      <PageInner />
    </Suspense>
  );
}