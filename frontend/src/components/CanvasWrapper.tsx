'use client';
import React, { useState } from 'react';
import { usePathname, useRouter } from 'next/navigation';
import Canvas from './Canvas';
import { AppBackground } from './AppBackground';
import { BackToTop } from './site/BackToTop';
import { ActiveScreen, HeritageNode, HeritageEdge, BrandTheme } from '../types';
import { INITIAL_NODES, INITIAL_EDGES } from '../data';
import { useAuth } from '../context/AuthContext';
import { API_BASE_URL } from '@/lib/apiBase';
import { isHidden, pathFor, screenFromPath } from '@/lib/routes';

const API_BASE = API_BASE_URL;

const DEFAULT_THEME: BrandTheme = {
  // Tạm dùng token mới cho các màn chưa redesign (R03–R05 sẽ bỏ hẳn brandTheme)
  primaryColor: "var(--color-hong-sen)",
  secondaryColor: "var(--color-hong-sen)",
  backgroundColor: "#f5f3ef",
  fontFamilyHeading: "Playfair Display",
  fontFamilyBody: "Outfit",
};

/**
 * V3-06 (E1): màn hiện tại lấy từ URL `/{lang}/{màn}` (lib/routes). Wrapper nằm trong `app/[lang]/layout.tsx`
 * nên đổi trang con KHÔNG unmount ⇒ model 3D không tải lại. Đổi màn = router.push (Back/Forward hoạt động).
 */
export default function CanvasWrapper() {
  const pathname = usePathname();
  const router = useRouter();
  const { lang, screen: urlScreen } = screenFromPath(pathname);
  // Màn đang tạm ẩn ⇒ hiện Trợ lý và đổi URL về /{lang}.
  const activeScreen: ActiveScreen = isHidden(urlScreen) ? 'assistant' : urlScreen;
  React.useEffect(() => {
    if (isHidden(urlScreen)) router.replace(pathFor(lang, 'assistant'));
  }, [urlScreen, lang, router]);
  const [nodes, setNodes] = useState<HeritageNode[]>(INITIAL_NODES);
  const [edges, setEdges] = useState<HeritageEdge[]>(INITIAL_EDGES);
  const { refreshProfile } = useAuth();

  const setActiveScreen = React.useCallback((screen: ActiveScreen) => {
    let target = pathFor(lang, screen);
    // Đăng nhập từ trang X ⇒ quay lại X (AuthScreen đọc returnTo, kiểm bằng safeReturnTo).
    if (screen === 'auth' && activeScreen !== 'auth' && activeScreen !== 'profile') {
      const here = window.location.pathname + window.location.search;
      target += `?returnTo=${encodeURIComponent(here)}`;
    }
    router.push(target);
  }, [lang, activeScreen, router]);

  // Dev bypass: auto-login as the seeded dev user when ?dev=1 is present.
  // Lets a developer reach the 3D Assistant without scanning a QR code.
  // V3-03: chỉ ở `next dev` — bản build production loại bỏ cả khối (không còn mật khẩu trong JS công khai).
  React.useEffect(() => {
    if (process.env.NODE_ENV !== 'development') return;
    if (typeof window === 'undefined') return;
    const params = new URLSearchParams(window.location.search);
    if (params.get('dev') !== '1') return;

    (async () => {
      try {
        const res = await fetch(`${API_BASE}/auth/login`, {
          method: 'POST',
          credentials: 'include', // Let the server set the HttpOnly cookie
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ email: 'dev@vitale.vn', password: 'DevPass123!' }),
        });
        if (!res.ok) {
          console.error('[dev-bypass] login failed', res.status, await res.text());
          return;
        }
        // Cookie is set by server; refresh profile to hydrate auth context
        await refreshProfile();
      } catch (err) {
        console.error('[dev-bypass] network error', err);
      }
    })();
  }, [refreshProfile]);

  const handleSimulateQrScan = () => {
    console.log("Simulating QR scan...");
  };

  return (
    <div style={{ width: '100%', minHeight: '100vh', position: 'relative' }}>
      <AppBackground />
      <div style={{ position: 'relative', zIndex: 1 }}>
        <Canvas
          activeScreen={activeScreen}
          setActiveScreen={setActiveScreen}
          nodes={nodes}
          edges={edges}
          setNodes={setNodes}
          setEdges={setEdges}
          brandTheme={DEFAULT_THEME}
          onSimulateQrScan={handleSimulateQrScan}
        />
      </div>
      {/* Màn Hướng dẫn viên 3D là khung cố định, không cần nút lên đầu trang */}
      {activeScreen !== 'assistant' && <BackToTop />}
    </div>
  );
}
