'use client';
import { useEffect, useState, useCallback } from 'react';

export interface GeoState {
  latitude: number | null;
  longitude: number | null;
  accuracy: number | null;
  error: string | null;
  loading: boolean;
}

/**
 * Theo dõi GPS độ chính xác cao trong tối đa `timeoutMs`, trả ngay khi accuracy ≤
 * `targetAccuracy`, hết giờ thì trả bản đo tốt nhất đã có. Không có bản đo nào
 * ⇒ thử 1 lần độ chính xác thường (10 s). KHÔNG dùng vị trí cache (maximumAge 0).
 */
export type GeoErrorCode = 'denied' | 'unavailable' | 'timeout' | 'unsupported';
export interface GeoFix { latitude: number; longitude: number; accuracy: number; timestamp: number }
export type GeoResult = { ok: true; fix: GeoFix } | { ok: false; code: GeoErrorCode };

export function getBestPosition(
  opts: { timeoutMs?: number; targetAccuracy?: number; onProgress?: (fix: GeoFix) => void } = {}
): Promise<GeoResult> {
  const { timeoutMs = 12000, targetAccuracy = 30, onProgress } = opts;
  if (typeof navigator === 'undefined' || !navigator.geolocation) {
    return Promise.resolve({ ok: false, code: 'unsupported' });
  }

  return new Promise((resolve) => {
    let done = false;
    let best: GeoFix | null = null;
    let watchId = 0;
    let timer: ReturnType<typeof setTimeout> | null = null;

    const finish = (result: GeoResult) => {
      if (done) return;
      done = true;
      if (watchId) navigator.geolocation.clearWatch(watchId);
      if (timer) clearTimeout(timer);
      resolve(result);
    };

    const onFix = (pos: GeolocationPosition) => {
      const fix: GeoFix = {
        latitude: pos.coords.latitude,
        longitude: pos.coords.longitude,
        accuracy: pos.coords.accuracy,
        timestamp: pos.timestamp,
      };
      if (!best || fix.accuracy < best.accuracy) best = fix;
      onProgress?.(fix);
      if (best && best.accuracy <= targetAccuracy) finish({ ok: true, fix: best });
    };

    const onErr = (err: GeolocationPositionError) => {
      if (err.code === 1) finish({ ok: false, code: 'denied' });
      else if (err.code === 2) finish({ ok: false, code: 'unavailable' });
      else finish({ ok: false, code: 'timeout' });
    };

    watchId = navigator.geolocation.watchPosition(onFix, onErr, {
      enableHighAccuracy: true,
      maximumAge: 0,
      timeout: timeoutMs,
    });

    timer = setTimeout(() => {
      if (best) finish({ ok: true, fix: best });
      else {
        // Fallback: 1 lần độ chính xác thường.
        navigator.geolocation.getCurrentPosition(
          (pos) => finish({
            ok: true,
            fix: {
              latitude: pos.coords.latitude,
              longitude: pos.coords.longitude,
              accuracy: pos.coords.accuracy,
              timestamp: pos.timestamp,
            },
          }),
          () => finish({ ok: false, code: 'timeout' }),
          { enableHighAccuracy: false, maximumAge: 0, timeout: 10000 }
        );
      }
    }, timeoutMs);
  });
}

export function useGeolocation() {
  const [state, setState] = useState<GeoState>({
    latitude: null, longitude: null, accuracy: null, error: null, loading: false,
  });

  const requestPosition = useCallback(async (opts?: { highAccuracy?: boolean; timeoutMs?: number }): Promise<GeoState> => {
    setState(s => ({ ...s, loading: true, error: null }));
    const r = await getBestPosition({ timeoutMs: opts?.timeoutMs });
    if (r.ok) {
      const next = { latitude: r.fix.latitude, longitude: r.fix.longitude, accuracy: r.fix.accuracy, error: null, loading: false };
      setState(next);
      return next;
    }
    const next = { latitude: null, longitude: null, accuracy: null, error: r.code, loading: false };
    setState(next);
    return next;
  }, []);

  useEffect(() => () => { /* nothing to clean */ }, []);

  return { ...state, requestPosition };
}

export function haversineDistance(
  lat1: number, lon1: number, lat2: number, lon2: number
): number {
  const R = 6371000;
  const dLat = ((lat2 - lat1) * Math.PI) / 180;
  const dLon = ((lon2 - lon1) * Math.PI) / 180;
  const a =
    Math.sin(dLat / 2) ** 2 +
    Math.cos((lat1 * Math.PI) / 180) * Math.cos((lat2 * Math.PI) / 180) * Math.sin(dLon / 2) ** 2;
  return R * 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a));
}

/** Hằng số check-in — khớp `GamificationConstants` ở backend. */
export const MAX_ACCURACY_BUFFER_M = 50;
export const MAX_ACCEPTABLE_ACCURACY_M = 150;

/** Server chấp nhận khi accuracy ≤ 150 và khoảng cách ≤ bán kính + min(accuracy, 50). */
export function checkinVerdict(distance: number, accuracy: number, radius: number): 'ok' | 'too-far' | 'inaccurate' {
  if (accuracy > MAX_ACCEPTABLE_ACCURACY_M) return 'inaccurate';
  return distance <= radius + Math.min(accuracy, MAX_ACCURACY_BUFFER_M) ? 'ok' : 'too-far';
}
