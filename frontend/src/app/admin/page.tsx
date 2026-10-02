'use client';

import { useEffect } from 'react';
import { useRouter } from 'next/navigation';
import { useStaff } from '@/context/StaffContext';
import { HOME_BY_ROLE } from '@/components/admin/adminNav';

export default function AdminIndexPage() {
  const router = useRouter();
  const { me, status } = useStaff();

  useEffect(() => {
    if (status === 'authenticated' && me) router.replace(HOME_BY_ROLE[me.role]);
  }, [status, me, router]);

  return null;
}
