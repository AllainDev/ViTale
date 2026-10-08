'use client';

import { useState } from 'react';
import { Crosshair, Loader2 } from 'lucide-react';
import { getBestPosition } from '@/lib/geolocation';
import { checkinVerdict, distanceMeters, MAX_ACCEPTABLE_ACCURACY_M } from './parseCoordinates';

interface Props { latitude: number; longitude: number; radius: number }

const ERRORS: Record<string, string> = {
  denied: 'Trình duyệt chưa cho phép định vị.',
  unavailable: 'Không lấy được vị trí.',
  timeout: 'Hết thời gian chờ GPS.',
  unsupported: 'Thiết bị không hỗ trợ định vị.',
};

/** V3-18: Manager đứng tại chỗ bấm thử — cùng công thức với server (bán kính + min(độ chính xác, 50), độ chính xác ≤ 150). */
export function GpsCheckButton({ latitude, longitude, radius }: Props) {
  const [busy, setBusy] = useState(false);
  const [result, setResult] = useState<{ text: string; ok: boolean } | null>(null);

  const check = async () => {
    setBusy(true);
    setResult(null);
    const r = await getBestPosition();
    setBusy(false);
    if (!r.ok) { setResult({ text: ERRORS[r.code], ok: false }); return; }
    const dist = Math.round(distanceMeters({ lat: latitude, lng: longitude }, { lat: r.fix.latitude, lng: r.fix.longitude }));
    const acc = Math.round(r.fix.accuracy);
    const verdict = checkinVerdict(dist, acc, radius);
    const tail = verdict === 'ok' ? 'check-in sẽ ĐƯỢC chấp nhận'
      : verdict === 'inaccurate' ? `GPS kém (> ${MAX_ACCEPTABLE_ACCURACY_M} m) — check-in sẽ BỊ TỪ CHỐI`
      : 'check-in sẽ BỊ TỪ CHỐI (ngoài bán kính)';
    setResult({ text: `Cách điểm ${dist} m (±${acc} m) — ${tail}`, ok: verdict === 'ok' });
  };

  return (
    <div className="space-y-1">
      <button type="button" onClick={check} disabled={busy || isNaN(latitude) || isNaN(longitude)}
        className="flex items-center gap-2 px-3 py-1.5 text-sm border border-gray-300 rounded-lg hover:bg-gray-50 disabled:opacity-50">
        {busy ? <Loader2 className="w-4 h-4 animate-spin" /> : <Crosshair className="w-4 h-4" />}
        Kiểm tra GPS tại đây
      </button>
      {result && (
        <p role="status" className={`text-xs ${result.ok ? 'text-emerald-700' : 'text-red-600'}`}>{result.text}</p>
      )}
    </div>
  );
}
