'use client';

import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { usePathname, useRouter } from 'next/navigation';
import { adminFetch, setAdminApiHandlers, type StaffMe } from '@/lib/adminApi';

type StaffStatus = 'loading' | 'authenticated' | 'anonymous';

interface StaffContextValue {
  me: StaffMe | null;
  status: StaffStatus;
  refresh: () => Promise<StaffMe | null>;
  logout: () => Promise<void>;
}

const StaffContext = createContext<StaffContextValue | null>(null);

export function StaffProvider({ children }: { children: React.ReactNode }) {
  const router = useRouter();
  const pathname = usePathname();
  const [me, setMe] = useState<StaffMe | null>(null);
  const [status, setStatus] = useState<StaffStatus>('loading');

  const refresh = useCallback(async () => {
    try {
      const data = await adminFetch<StaffMe>('/admin/auth/me');
      setMe(data);
      setStatus('authenticated');
      return data;
    } catch {
      setMe(null);
      setStatus('anonymous');
      return null;
    }
  }, []);

  const logout = useCallback(async () => {
    try {
      await adminFetch('/admin/auth/logout', { method: 'POST' });
    } catch {
      // bỏ qua — phiên có thể đã hết hạn
    }
    setMe(null);
    setStatus('anonymous');
    router.replace('/admin/login');
  }, [router]);

  useEffect(() => {
    setAdminApiHandlers({
      onUnauthenticated: () => router.replace('/admin/login?expired=1'),
      onPasswordChangeRequired: () => router.replace('/admin/account?force=1'),
    });
  }, [router]);

  useEffect(() => {
    // Trang login không cần kiểm phiên; các trang còn lại tải thông tin nhân viên khi mount.
    if (pathname !== '/admin/login' && status === 'loading') {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- tải phiên nhân viên khi mount; setState xảy ra sau await
      void refresh();
    }
  }, [pathname, status, refresh]);

  const value = useMemo(() => ({ me, status, refresh, logout }), [me, status, refresh, logout]);
  return <StaffContext.Provider value={value}>{children}</StaffContext.Provider>;
}

export function useStaff(): StaffContextValue {
  const ctx = useContext(StaffContext);
  if (!ctx) throw new Error('useStaff must be used inside StaffProvider');
  return ctx;
}
