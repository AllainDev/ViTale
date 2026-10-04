'use client';

import { useStaff } from '@/context/StaffContext';
import AdminDashboard from '@/components/admin/dashboard/AdminDashboard';
import ManagerDashboard from '@/components/admin/dashboard/ManagerDashboard';

/** V17: tổng quan theo role — Manager = số liệu kinh doanh, Admin = sức khoẻ hệ thống + nhật ký. */
export default function AdminDashboardPage() {
  const { me } = useStaff();
  if (!me) return null;
  return (
    <div className="space-y-4">
      <h1 className="text-2xl font-bold text-muc">Tổng quan</h1>
      {me.role === 'Manager' ? <ManagerDashboard /> : <AdminDashboard />}
    </div>
  );
}
