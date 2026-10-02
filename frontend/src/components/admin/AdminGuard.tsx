'use client';

import { useEffect } from 'react';
import { useRouter, usePathname } from 'next/navigation';
import { useStaff } from '@/context/StaffContext';
import RoleGate from './RoleGate';

function Spinner() {
  return (
    <div className="min-h-screen bg-giay-do flex items-center justify-center" role="status" aria-label="Đang tải">
      <div className="w-8 h-8 border-4 border-hong-sen/20 border-t-hong-sen rounded-full animate-spin" />
    </div>
  );
}

export default function AdminGuard({ children }: { children: React.ReactNode }) {
  const router = useRouter();
  const pathname = usePathname();
  const { me, status } = useStaff();
  const isLoginPage = pathname === '/admin/login';
  const mustChange = status === 'authenticated' && !!me?.mustChangePassword && pathname !== '/admin/account';

  useEffect(() => {
    if (isLoginPage) return;
    if (status === 'anonymous') {
      router.replace('/admin/login?next=' + encodeURIComponent(pathname));
    } else if (mustChange) {
      router.replace('/admin/account?force=1');
    }
  }, [isLoginPage, status, mustChange, pathname, router]);

  if (isLoginPage) return <>{children}</>;
  if (status !== 'authenticated' || mustChange) return <Spinner />;
  return <RoleGate>{children}</RoleGate>;
}
