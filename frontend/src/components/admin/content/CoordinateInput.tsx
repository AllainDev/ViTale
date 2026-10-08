'use client';

import { useState } from 'react';
import { AlertTriangle } from 'lucide-react';
import { distanceMeters, parseCoordinates, provinceCentroid } from './parseCoordinates';

interface Props {
  latitude: string;
  longitude: string;
  provinceCode: string | null;
  onChange: (latitude: string, longitude: string) => void;
}

const inputCls = 'w-full px-3 py-2 border border-gray-200 rounded-lg text-sm focus:outline-none focus:ring-2 focus:ring-emerald-500';

/** V3-18: dán link Google Maps / "lat, lng" ⇒ tự điền; bản đồ OSM để tự xác nhận; cảnh báo nếu xa tâm tỉnh. */
export function CoordinateInput({ latitude, longitude, provinceCode, onChange }: Props) {
  const [paste, setPaste] = useState('');
  const [pasteError, setPasteError] = useState(false);

  const lat = parseFloat(latitude);
  const lng = parseFloat(longitude);
  const valid = !isNaN(lat) && !isNaN(lng);
  const centroid = provinceCode ? provinceCentroid(provinceCode) : null;
  const farKm = valid && centroid ? distanceMeters(centroid, { lat, lng }) / 1000 : 0;

  const handlePaste = (value: string) => {
    setPaste(value);
    if (!value.trim()) { setPasteError(false); return; }
    const p = parseCoordinates(value);
    setPasteError(!p);
    if (p) onChange(String(p.lat), String(p.lng));
  };

  const d = 0.004;
  const mapUrl = valid
    ? `https://www.openstreetmap.org/export/embed.html?bbox=${lng - d},${lat - d},${lng + d},${lat + d}&layer=mapnik&marker=${lat},${lng}`
    : null;

  return (
    <div className="space-y-2">
      <label className="block text-sm font-medium text-gray-700">
        Dán link Google Maps hoặc &quot;lat, lng&quot;
        <input value={paste} onChange={(e) => handlePaste(e.target.value)} placeholder="https://www.google.com/maps/@21.0287,105.8524,17z"
          className={`${inputCls} mt-1`} aria-invalid={pasteError} />
      </label>
      {pasteError && <p className="text-xs text-red-600">Không đọc được tọa độ (hoặc ngoài Việt Nam).</p>}
      <div className="grid grid-cols-2 gap-2">
        <label className="text-sm font-medium text-gray-700">Vĩ độ (lat)
          <input type="number" step="any" value={latitude} onChange={(e) => onChange(e.target.value, longitude)} className={`${inputCls} mt-1`} />
        </label>
        <label className="text-sm font-medium text-gray-700">Kinh độ (lng)
          <input type="number" step="any" value={longitude} onChange={(e) => onChange(latitude, e.target.value)} className={`${inputCls} mt-1`} />
        </label>
      </div>
      {farKm > 250 && (
        <p className="flex items-center gap-1 text-xs text-amber-700">
          <AlertTriangle className="w-4 h-4" aria-hidden="true" />
          Cách tâm tỉnh đã chọn {Math.round(farKm)} km — kiểm lại tỉnh hoặc tọa độ.
        </p>
      )}
      {mapUrl && (
        <iframe title="Bản đồ vị trí điểm check-in" src={mapUrl} className="w-full h-48 rounded-lg border border-gray-200" loading="lazy" />
      )}
    </div>
  );
}
