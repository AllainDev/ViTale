'use client';

import { useState } from 'react';
import { Crosshair, Loader2, Navigation, MapPinCheck, LogIn } from 'lucide-react';
import { format, type Language, type Translations } from '../../../lib/i18n';
import { getBestPosition, haversineDistance, checkinVerdict, type GeoErrorCode } from '../../../lib/geolocation';
import { gamificationApi, type CheckinResult } from '../../../lib/api';
import type { Destination } from '../../../lib/destinationsApi';
import CheckinResultModal from '../../CheckinResultModal';
import { track } from '../../../lib/analytics';

interface Props {
  destination: Destination;
  isAuthenticated: boolean;
  language: Language;
  t: Translations['journey']['map']['popup'];
}

type Fix = { distance: number; accuracy: number; latitude: number; longitude: number };

const fmtDistance = (m: number, lang: Language) =>
  m < 1000 ? `${Math.round(m)} m` : `${(m / 1000).toLocaleString(lang === 'vi' ? 'vi-VN' : 'en-US', { maximumFractionDigits: 1 })} km`;

/** V3-12: khoảng cách từ bạn, Chỉ đường (Google Maps), Check-in khi trong bán kính (cùng công thức server). */
export function LocationTab({ destination: d, isAuthenticated, language, t }: Props) {
  const [busy, setBusy] = useState(false);
  const [fix, setFix] = useState<Fix | null>(null);
  const [gpsError, setGpsError] = useState<GeoErrorCode | null>(null);
  const [checking, setChecking] = useState(false);
  const [result, setResult] = useState<CheckinResult | null>(null);
  const [checkinError, setCheckinError] = useState(false);

  const locate = async () => {
    setBusy(true);
    setGpsError(null);
    const r = await getBestPosition();
    setBusy(false);
    if (!r.ok) { setGpsError(r.code); return; }
    setFix({
      latitude: r.fix.latitude, longitude: r.fix.longitude, accuracy: Math.round(r.fix.accuracy),
      distance: haversineDistance(r.fix.latitude, r.fix.longitude, d.latitude, d.longitude),
    });
  };

  const checkin = async () => {
    if (!fix) return;
    setChecking(true);
    setCheckinError(false);
    try {
      const r = await gamificationApi.checkin({
        latitude: fix.latitude, longitude: fix.longitude, accuracyMeters: fix.accuracy, checkpointId: d.id,
      });
      setResult(r);
      track('checkin_attempt', r.success ? { result: 'ok' } : { result: 'rejected', reason: r.errorCode ?? 'UNKNOWN' });
      // V3-13: hộ chiếu (nếu đang mở) tải lại và đóng dấu ô tỉnh.
      if (r.success) window.dispatchEvent(new CustomEvent('vitale:checkin', { detail: { ...r, checkpointId: r.checkpointId ?? d.id } }));
    } catch {
      track('checkin_attempt', { result: 'error', reason: 'NETWORK' });
      setCheckinError(true);
    }
    setChecking(false);
  };

  const verdict = fix ? checkinVerdict(fix.distance, fix.accuracy, d.radiusMeters) : null;
  const here = typeof window === 'undefined' ? '' : window.location.pathname + window.location.search;
  const btn = 'inline-flex min-h-11 items-center justify-center gap-2 rounded-full px-5 text-sm font-medium transition-colors focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-hong-sen';

  return (
    <div className="space-y-5">
      <iframe
        title={d.name}
        loading="lazy"
        className="h-48 w-full rounded-xl border border-muc/10"
        src={`https://www.openstreetmap.org/export/embed.html?bbox=${d.longitude - 0.02},${d.latitude - 0.015},${d.longitude + 0.02},${d.latitude + 0.015}&layer=mapnik&marker=${d.latitude},${d.longitude}`}
      />

      <div className="flex flex-wrap gap-3">
        <button type="button" onClick={locate} disabled={busy} className={`${btn} border border-muc/20 bg-white text-muc hover:bg-kem disabled:opacity-60`}>
          {busy ? <Loader2 className="h-4 w-4 animate-spin" /> : <Crosshair className="h-4 w-4" strokeWidth={1.75} />}
          {busy ? t.locating : t.useLocation}
        </button>
        <a
          href={`https://www.google.com/maps/dir/?api=1&destination=${d.latitude},${d.longitude}`}
          target="_blank"
          rel="noopener noreferrer"
          className={`${btn} border border-muc/20 bg-white text-muc hover:bg-kem`}
        >
          <Navigation className="h-4 w-4" strokeWidth={1.75} /> {t.directions}
        </a>
      </div>

      <div aria-live="polite" className="space-y-3 text-sm">
        {gpsError && <p className="text-hong-sen">{t.gps[gpsError]}</p>}
        {fix && (
          <p className="text-muc">
            {format(t.distance, { distance: fmtDistance(fix.distance, language), accuracy: fix.accuracy })}
          </p>
        )}
        {verdict === 'inaccurate' && fix && <p className="text-nau-go">{format(t.inaccurate, { accuracy: fix.accuracy })}</p>}
        {verdict === 'too-far' && <p className="text-nau-go">{format(t.outside, { radius: d.radiusMeters })}</p>}
        {verdict === 'ok' && (isAuthenticated
          ? (
            <button type="button" onClick={checkin} disabled={checking} className={`${btn} bg-hong-sen text-white hover:bg-hong-sen/90 disabled:opacity-60`}>
              {checking ? <Loader2 className="h-4 w-4 animate-spin" /> : <MapPinCheck className="h-4 w-4" strokeWidth={1.75} />}
              {checking ? t.checkingIn : t.checkin}
            </button>
          )
          : (
            <a href={`/${language}/login?returnTo=${encodeURIComponent(here)}`} className={`${btn} bg-hong-sen text-white hover:bg-hong-sen/90`}>
              <LogIn className="h-4 w-4" strokeWidth={1.75} /> {t.loginToCheckin}
            </a>
          ))}
        {checkinError && <p className="text-hong-sen">{t.checkinFailed}</p>}
      </div>

      <CheckinResultModal result={result} onClose={() => setResult(null)} />
    </div>
  );
}
