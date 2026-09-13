'use client';

import React, { createContext, useContext, useState, useEffect } from 'react';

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
  logout: () => void;
  refreshProfile: () => Promise<void>;
  isLoading: boolean;
}

const AuthContext = createContext<AuthContextType>({
  user: null,
  isAuthenticated: false,
  logout: () => {},
  refreshProfile: async () => {},
  isLoading: true,
});

export const useAuth = () => useContext(AuthContext);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [isAuthenticated, setIsAuthenticated] = useState(false);
  const [isLoading, setIsLoading] = useState(true);

  // OWASP A02 + A07: NEVER store JWT in localStorage/sessionStorage.
  // The server sets an HttpOnly `vitale_jwt` cookie on successful login/refresh,
  // and `credentials: 'include'` sends it automatically on every request.
  // We resolve identity solely via GET /auth/profile — no client-side token handling.
  const refreshProfile = React.useCallback(async () => {
    const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
    const baseUrl = apiUrl.endsWith('/api/v1') ? apiUrl : `${apiUrl}/api/v1`;

    try {
      const res = await fetch(`${baseUrl}/auth/profile`, {
        credentials: 'include',
        cache: 'no-store',
      });

      if (!res.ok) {
        setUser(null);
        setIsAuthenticated(false);
        return;
      }

      const data = await res.json();
      const avatarSeed = data.email || data.fullName || data.id || 'anonymous';
      setUser({
        id: data.id ?? 'unknown_id',
        email: data.email || 'Khách',
        fullName: data.fullName,
        isRegistered: data.isRegistered ?? false,
        hasPassword: data.hasPassword,
        avatar: `https://api.dicebear.com/7.x/avataaars/svg?seed=${encodeURIComponent(avatarSeed)}`,
      });
      setIsAuthenticated(true);
    } catch {
      setUser(null);
      setIsAuthenticated(false);
    }
  }, []);

  useEffect(() => {
    refreshProfile().finally(() => setIsLoading(false));
  }, [refreshProfile]);

  const logout = React.useCallback(async () => {
    const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
    const baseUrl = apiUrl.endsWith('/api/v1') ? apiUrl : `${apiUrl}/api/v1`;

    try {
      // Server will clear vitale_jwt + vitale_refresh_token + vitale_session cookies
      await fetch(`${baseUrl}/auth/logout`, {
        method: 'POST',
        credentials: 'include',
      });
    } catch {
      // Ignore network errors — we still clear local state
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
