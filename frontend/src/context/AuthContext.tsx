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
  jwt: string | null;
  setJwt: (token: string | null) => void;
  logout: () => void;
  refreshProfile: (overrideToken?: string | null) => Promise<void>;
  isLoading: boolean;
}

const AuthContext = createContext<AuthContextType>({
  user: null,
  isAuthenticated: false,
  jwt: null,
  setJwt: () => {},
  logout: () => {},
  refreshProfile: async () => {},
  isLoading: true,
});

export const useAuth = () => useContext(AuthContext);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [isAuthenticated, setIsAuthenticated] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [jwt, setJwtState] = useState<string | null>(null);

  // Dual auth: Send both HttpOnly cookie (credentials: 'include') and Authorization header
  // when available, ensuring flawless cross-origin authentication (e.g. Vercel frontend -> Render backend).
  const refreshProfile = React.useCallback(async (overrideToken?: string | null) => {
    const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
    const baseUrl = apiUrl.endsWith('/api/v1') ? apiUrl : `${apiUrl}/api/v1`;

    try {
      const token = overrideToken !== undefined
        ? overrideToken
        : (typeof window !== 'undefined' ? localStorage.getItem('vitale_jwt') : null);

      const headers: HeadersInit = (token && token !== 'null' && token !== 'undefined')
        ? { 'Authorization': `Bearer ${token}` }
        : {};

      const res = await fetch(`${baseUrl}/auth/profile`, {
        credentials: 'include',
        cache: 'no-store',
        headers,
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
      setIsAuthenticated(data.isRegistered ?? false);
    } catch {
      setUser(null);
      setIsAuthenticated(false);
    }
  }, []);

  const setJwt = React.useCallback((token: string | null) => {
    if (typeof window !== 'undefined') {
      if (token && token !== 'null' && token !== 'undefined') {
        localStorage.setItem('vitale_jwt', token);
        setJwtState(token);
      } else {
        localStorage.removeItem('vitale_jwt');
        setJwtState(null);
      }
    }
    refreshProfile(token);
  }, [refreshProfile]);

  useEffect(() => {
    if (typeof window !== 'undefined') {
      const stored = localStorage.getItem('vitale_jwt');
      if (stored && stored !== 'null' && stored !== 'undefined') {
        setJwtState(stored);
      }
    }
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

    if (typeof window !== 'undefined') {
      localStorage.removeItem('vitale_jwt');
    }
    setJwtState(null);
    setUser(null);
    setIsAuthenticated(false);
  }, []);

  return (
    <AuthContext.Provider value={{ user, isAuthenticated, jwt, setJwt, logout, refreshProfile, isLoading }}>
      {children}
    </AuthContext.Provider>
  );
}
