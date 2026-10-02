'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { Lock } from 'lucide-react';
import { useStaff } from '@/context/StaffContext';
import { ROLE_LABEL, rolesForPath } from './adminNav';

/** Chặn trang sai role: không render children (nên trang không gọi API). */
export default function RoleGate({ children }: { children: React.ReactNode }) {
  const pathname = usePathname();
  const { me } = useStaff();
  const roles = rolesForPath(pathname);

  if (!roles || !me || roles.includes(me.role)) return <>{children}</>;

  return (
    <div className="flex items-center justify-center py-20">
      <div className="max-w-md w-full rounded-2xl bg-white border border-gray-200 shadow-sm p-8 text-center">
        <div className="mx-auto mb-4 w-12 h-12 rounded-full bg-gray-100 flex items-center justify-center">
          <Lock className="w-6 h-6 text-gray-500" aria-hidden="true" />
        </div>
        <h1 className="text-lg font-semibold text-gray-900">Bạn không có quyền xem trang này</h1>
        <p className="mt-2 text-sm text-gray-500">
          Trang này dành cho vai trò: {roles.map(r => ROLE_LABEL[r]).join(', ')}
        </p>
        <Link
          href="/admin/dashboard"
          className="mt-6 inline-flex items-center justify-center rounded-full bg-hong-sen px-5 py-2 text-sm font-semibold text-white"
        >
          Về trang tổng quan
        </Link>
      </div>
    </div>
  );
}
