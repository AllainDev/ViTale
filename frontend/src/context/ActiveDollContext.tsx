'use client';

import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react';
import { useAuth } from './AuthContext';
import { useChat } from './ChatContext';
import { dollsApi, type OwnedDoll } from '../lib/api';

/** V12: búp bê đang chọn trong Trợ lý 3D (01-CONTRACTS mục D: GET /me/dolls, PUT /me/active-doll). */
export interface ActiveDollState {
  status: 'loading' | 'ready' | 'none' | 'error';
  dolls: OwnedDoll[];
  active: OwnedDoll | null;
  select: (productId: string) => Promise<void>;
  reload: () => Promise<void>;
}

const ActiveDollContext = createContext<ActiveDollState>({
  status: 'none',
  dolls: [],
  active: null,
  select: async () => {},
  reload: async () => {},
});

export function ActiveDollProvider({ children }: { children: React.ReactNode }) {
  const { isAuthenticated } = useAuth();
  const { setDollProductId } = useChat();
  const [status, setStatus] = useState<ActiveDollState['status']>('loading');
  const [dolls, setDolls] = useState<OwnedDoll[]>([]);
  const [activeId, setActiveId] = useState<string | null>(null);
  // ?unlocked=<productId> (V11) — đọc MỘT lần khi mount rồi xoá khỏi URL.
  const overrideRef = useRef<string | null | undefined>(undefined);

  const reload = useCallback(async () => {
    if (overrideRef.current === undefined) {
      const params = new URLSearchParams(window.location.search);
      overrideRef.current = params.get('unlocked');
      if (overrideRef.current) {
        params.delete('unlocked');
        const qs = params.toString();
        window.history.replaceState(null, '', window.location.pathname + (qs ? `?${qs}` : ''));
      }
    }
    try {
      const res = await dollsApi.mine();
      const override = overrideRef.current;
      overrideRef.current = null;
      const wanted = override && res.dolls.some(d => d.productId === override) ? override : res.activeDollId;
      setDolls(res.dolls);
      setActiveId(wanted ?? res.dolls.at(-1)?.productId ?? null);
      setStatus(res.dolls.length === 0 ? 'none' : 'ready');
      // Server chưa biết lựa chọn từ ?unlocked= (thường đã đúng sau claim) — đồng bộ lặng lẽ.
      if (wanted && wanted !== res.activeDollId) dollsApi.setActive(wanted).catch(() => { /* lần sau chọn lại */ });
    } catch {
      setStatus('error');
    }
  }, []);

  useEffect(() => {
    if (!isAuthenticated) return;
    // eslint-disable-next-line react-hooks/set-state-in-effect -- tải danh sách búp bê khi đã đăng nhập
    void reload();
  }, [isAuthenticated, reload]);

  const active = useMemo(() => dolls.find(d => d.productId === activeId) ?? null, [dolls, activeId]);

  useEffect(() => {
    setDollProductId?.(active?.productId ?? null);
    return () => setDollProductId?.(null);
  }, [active, setDollProductId]);

  // Tải trước model của các búp bê khác để đổi nhanh (chỉ client).
  useEffect(() => {
    const others = dolls.filter(d => d.productId !== activeId && d.model?.url).map(d => d.model!.url);
    if (others.length === 0) return;
    let cancelled = false;
    import('@react-three/drei').then(({ useGLTF }) => {
      if (!cancelled) others.forEach(url => useGLTF.preload(url, true));
    }).catch(() => { /* chỉ là tối ưu */ });
    return () => { cancelled = true; };
  }, [dolls, activeId]);

  const select = useCallback(async (productId: string) => {
    const previous = activeId;
    if (productId === previous) return;
    setActiveId(productId);
    try {
      await dollsApi.setActive(productId);
    } catch (err) {
      setActiveId(previous);
      throw err;
    }
  }, [activeId]);

  const value = useMemo(() => ({ status, dolls, active, select, reload }), [status, dolls, active, select, reload]);
  return <ActiveDollContext.Provider value={value}>{children}</ActiveDollContext.Provider>;
}

export const useActiveDoll = () => useContext(ActiveDollContext);
