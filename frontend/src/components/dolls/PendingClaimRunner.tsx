'use client';

import { useEffect, useRef } from 'react';
import { useAuth } from '../../context/AuthContext';
import { ApiError, dollsApi, type OwnedDoll } from '../../lib/api';
import { reportClientError } from '../../lib/clientLog';
import { track } from '../../lib/analytics';
import { TERMINAL_CLAIM_ERRORS, clearPendingClaim, getPendingClaim, savePendingClaim } from '../../lib/pendingClaim';
import { pathFor, preferredLang } from '../../lib/routes';

export type ClaimOutcome =
  | { kind: 'ok'; alreadyOwned: boolean; doll: OwnedDoll; bonusXp: number }
  | { kind: 'login' }
  | { kind: 'error'; err: unknown; terminal: boolean };

/** V11: mở khoá một mã — dùng chung cho trang /scan và máy quét trong app. Không bao giờ ném. */
export async function claimToken(token: string): Promise<ClaimOutcome> {
  try {
    const r = await dollsApi.claim(token);
    clearPendingClaim();
    if (!r.alreadyOwned) track('unlock');
    return { kind: 'ok', alreadyOwned: r.alreadyOwned, doll: r.doll, bonusXp: r.retroactiveBonusXp };
  } catch (err) {
    if (err instanceof ApiError && (err.code === 'LOGIN_REQUIRED' || err.status === 401)) {
      savePendingClaim(token);
      return { kind: 'login' };
    }
    const terminal = err instanceof ApiError && !!err.code && TERMINAL_CLAIM_ERRORS.has(err.code);
    if (terminal) clearPendingClaim();
    else if (!(err instanceof ApiError) || err.status >= 500) {
      // Không gửi chuỗi mã lên log.
      reportClientError({ message: `claim failed: ${String(err)}`, traceId: (err as ApiError)?.traceId });
    }
    return { kind: 'error', err, terminal };
  }
}

/** Full navigation (tải lại trang — dùng khi rời /scan hoặc cần mở máy quét). Tách hàm để test mock được. */
export function navigateTo(url: string): void {
  window.location.assign(url);
}

/** Vào Trợ lý 3D với búp bê vừa mở khoá. */
export function goToAssistant(productId: string): void {
  navigateTo(`${pathFor(preferredLang(), 'assistant')}?unlocked=${encodeURIComponent(productId)}`);
}

/**
 * Gắn toàn cục: khách vừa đăng nhập (email / Google / Facebook / sau xác minh email)
 * mà còn mã chờ ⇒ chuyển sang /scan?resume=1 để dùng chung UI & luồng mở khoá.
 */
export default function PendingClaimRunner() {
  const { isAuthenticated, isLoading } = useAuth();
  const running = useRef(false);

  useEffect(() => {
    if (isLoading || !isAuthenticated || running.current) return;
    const path = window.location.pathname;
    if (path.startsWith('/scan') || path.startsWith('/admin')) return; // /scan tự xử lý
    if (!getPendingClaim()) return;
    running.current = true;
    navigateTo('/scan?resume=1');
  }, [isAuthenticated, isLoading]);

  return null;
}
