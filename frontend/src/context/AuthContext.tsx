'use client';

import React, { createContext, useContext, useState, useEffect } from 'react';
import { refreshSession } from '../lib/api';
import { API_BASE_URL } from '@/lib/apiBase';
import { trackOnce } from '@/lib/analytics';

export interface User {
  id: string;
  email: string;
  fullName?: string;
  isRegistered: boolean;
  hasPassword?: boolean;
  avatar?: string;
}

interface AuthContextType {
  user: User | null;
  isAuthenticated: boolean;
  logout: () => Promise<void>;
  refreshProfile: () => Promise<void>;
  isLoading: boolean;
}

const AuthContext = createContext<AuthContextType>({
  user: null,
  isAuthenticated: false,
  logout: async () => {},
  refreshProfile: async () => {},
  isLoading: true,
});

export const useAuth = () => useContext(AuthContext);

function apiBase(): string {
  return API_BASE_URL;
}

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [isAuthenticated, setIsAuthenticated] = useState(false);
  const [isLoading, setIsLoading] = useState(true);

  // Auth hoàn toàn dựa vào cookie HttpOnly. Không đọc/ghi token trong JS.
  const refreshProfile = React.useCallback(async () => {
    const baseUrl = apiBase();

    const fetchProfile = () =>
      fetch(`${baseUrl}/auth/profile`, { credentials: 'include', cache: 'no-store' });

    try {
      let res = await fetchProfile();

      // Access token hết hạn → thử refresh một lần rồi đọc lại profile.
      // Dùng CHUNG khoá single-flight với lib/api.ts: nếu lúc tải trang vừa có
      // request khác cũng 401, cả hai chờ MỘT lần refresh — không gửi 2 refresh
      // song song (rotation sẽ coi request thứ hai là token reuse và thu hồi mọi phiên).
      if (res.status === 401) {
        if (await refreshSession()) {
          res = await fetchProfile();
        }
      }

      if (!res.ok) {
        setUser(null);
        setIsAuthenticated(false);
        return;
      }

      let data = await res.json();

      // F-039: trang web vừa vào, server trả 200 OK nhưng isRegistered = false ⇒ cookie
      // vitale_jwt vừa hết hạn ở request khác và server chưa kịp xoay vòng. Thử refresh
      // MỘT lần rồi gọi lại profile để tránh "đăng xuất giả" khi reload.
      let triedRefresh = false;
      if (data.isRegistered === false) {
        triedRefresh = true;
        if (await refreshSession()) {
          const again = await fetchProfile();
          if (again.ok) data = await again.json();
        }
      }

      const avatarSeed = data.email || data.fullName || data.id || 'anonymous';
      setUser({
        id: data.id ?? 'unknown_id',
        email: data.email || 'Khách',
        fullName: data.fullName,
        isRegistered: data.isRegistered ?? false,
        hasPassword: data.hasPassword,
        avatar: `https://api.dicebear.com/7.x/avataaars/svg?seed=${encodeURIComponent(avatarSeed)}`,
      });
      setIsAuthenticated(data.isRegistered ?? false);
      if (data.isRegistered) trackOnce('login');
    } catch {
      setUser(null);
      setIsAuthenticated(false);
    }
  }, []);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- tải hồ sơ khi mount (cookie phiên) — setIsLoading(false) sau khi xong là chủ ý
    refreshProfile().finally(() => setIsLoading(false));
  }, [refreshProfile]);

  const logout = React.useCallback(async () => {
    try {
      // Server thu hồi refresh token trong DB rồi xoá vitale_jwt +
      // vitale_refresh_token + vitale_session
      await fetch(`${apiBase()}/auth/logout`, { method: 'POST', credentials: 'include' });
    } catch {
      // Lỗi mạng vẫn xoá state phía client
    }
    setUser(null);
    setIsAuthenticated(false);
  }, []);

  return (
    <AuthContext.Provider value={{ user, isAuthenticated, logout, refreshProfile, isLoading }}>
      {children}
    </AuthContext.Provider>
  );
}
