import vnMap from '@/data/vnMap34.json';

// V3-18 — tiện ích thuần cho form điểm check-in (có test).

export interface LatLng { lat: number; lng: number }

const inVietnam = (p: LatLng) => p.lat >= 8 && p.lat <= 24 && p.lng >= 102 && p.lng <= 118;

/**
 * Đọc tọa độ từ chuỗi dán vào: "21.0287, 105.8524", link Google Maps dạng `@lat,lng,17z`,
 * `?q=lat,lng` / `query=` / `ll=`, hoặc `!3dlat!4dlng`. Ưu tiên `!3d!4d` (vị trí ghim) hơn `@` (tâm bản đồ).
 * Trả null nếu không đọc được hoặc ngoài khung Việt Nam.
 */
export function parseCoordinates(input: string): LatLng | null {
  const s = decodeURIComponent(input.trim().replace(/\+/g, ' '));
  const num = String.raw`(-?\d{1,3}(?:\.\d+)?)`;
  const patterns = [
    new RegExp(String.raw`!3d${num}!4d${num}`),
    new RegExp(String.raw`[?&](?:q|query|ll|destination)=${num}\s*,\s*${num}`),
    new RegExp(String.raw`@${num},${num}`),
    new RegExp(String.raw`^${num}\s*[,;\s]\s*${num}$`),
  ];
  for (const re of patterns) {
    const m = s.match(re);
    if (!m) continue;
    const p = { lat: Number(m[1]), lng: Number(m[2]) };
    return inVietnam(p) ? p : null;
  }
  return null;
}

/** Khoảng cách mặt đất (m) — haversine, giống phía server. */
export function distanceMeters(a: LatLng, b: LatLng): number {
  const r = Math.PI / 180;
  const dLat = (b.lat - a.lat) * r;
  const dLng = (b.lng - a.lng) * r;
  const h = Math.sin(dLat / 2) ** 2 + Math.cos(a.lat * r) * Math.cos(b.lat * r) * Math.sin(dLng / 2) ** 2;
  return 2 * 6_371_000 * Math.asin(Math.sqrt(h));
}

export { MAX_ACCURACY_BUFFER_M, MAX_ACCEPTABLE_ACCURACY_M, checkinVerdict } from '@/lib/geolocation';

/** 34 tỉnh theo thứ tự bản đồ (Bắc → Nam). */
export const PROVINCES: { code: string; name: string }[] = vnMap.provinces.map((p) => ({ code: p.id, name: p.name }));

/** Tâm tỉnh từ `vnMap34.json` (chiếu Mercator ngược). */
export function provinceCentroid(code: string): LatLng | null {
  const p = vnMap.provinces.find((x) => x.id === code);
  if (!p) return null;
  const { scale, translate: [tx, ty] } = vnMap.projection;
  const [x, y] = p.centroid as number[];
  return {
    lng: ((x - tx) / scale) * 180 / Math.PI,
    lat: (2 * Math.atan(Math.exp((ty - y) / scale)) - Math.PI / 2) * 180 / Math.PI,
  };
}
