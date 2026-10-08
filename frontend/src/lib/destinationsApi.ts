import { API_BASE_URL } from './apiBase';

// V3-10 — API công khai điểm đến theo tỉnh (docs/v3/01-CONTRACTS.md). Chỉ điểm đã công khai.

export type PlaceType = 'spot' | 'complex' | 'town' | 'vast';

export interface ProvinceSummary {
  provinceCode: string;
  name: string;
  destinationCount: number;
  coverThumbUrl: string | null;
  /** V3-12: ghim cho bản đồ toàn quốc. */
  pins: { id: string; name: string; latitude: number; longitude: number }[];
}

export interface DestinationImage {
  url: string;
  thumbUrl: string | null;
  width: number;
  height: number;
  alt: string | null;
  credit: string;
  license: string;
  sourceUrl: string | null;
}

export interface Destination {
  id: string;
  name: string;
  placeType: PlaceType;
  latitude: number;
  longitude: number;
  radiusMeters: number;
  summary: string | null;
  story: string | null;
  images: DestinationImage[];
}

export interface ProvinceDetail {
  provinceCode: string;
  name: string;
  destinations: Destination[];
}

async function getJson<T>(path: string): Promise<T | null> {
  const res = await fetch(`${API_BASE_URL}${path}`);
  if (res.status === 404) return null;
  if (!res.ok) throw new Error(`destinations ${res.status}`);
  return (await res.json()) as T;
}

export const destinationsApi = {
  provinces: async (lang: 'en' | 'vi') =>
    (await getJson<ProvinceSummary[]>(`/destinations/provinces?lang=${lang}`)) ?? [],
  /** null ⇒ tỉnh chưa có điểm công khai. */
  province: (code: string, lang: 'en' | 'vi') =>
    getJson<ProvinceDetail>(`/destinations/provinces/${encodeURIComponent(code)}?lang=${lang}`),
};
