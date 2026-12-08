import { API_BASE_URL } from './apiBase';
import { gamificationApi } from './api';

// V3-10 — API công khai điểm đến theo tỉnh (docs/v3/01-CONTRACTS.md). Chỉ điểm đã công khai.

export type PlaceType = 'spot' | 'complex' | 'town' | 'vast';

export interface ProvinceSummary {
  provinceCode: string;
  name: string;
  destinationCount: number;
  coverThumbUrl: string | null;
  /** V3-12: ghim cho bản đồ toàn quốc. */
  pins: { id: string; name: string; latitude: number; longitude: number; visited?: boolean }[];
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
  /** Slug điểm check-in — Hành trình mở thẳng điểm này trong Hộ chiếu. */
  slug?: string | null;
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

/** Cùng hình dạng API điểm đến, nguồn dữ liệu cho bản đồ (công khai hoặc mọi điểm check-in). */
export type MapSource = Pick<typeof destinationsApi, 'provinces' | 'province'>;

/**
 * Hộ chiếu số: MỌI điểm check-in đang hoạt động (kể cả chưa có ảnh/câu chuyện), gom theo tỉnh,
 * kèm đã ghé hay chưa. Cần đăng nhập. Gọi API một lần cho mỗi nguồn.
 */
export function checkpointSource(): MapSource {
  let all: ReturnType<typeof gamificationApi.getCheckpoints> | null = null;
  const load = () => (all ??= gamificationApi.getCheckpoints());
  const name = (c: { name: string; nameVi?: string | null }, lang: 'en' | 'vi') => (lang === 'vi' && c.nameVi) || c.name;
  return {
    provinces: async (lang) => {
      const byCode = new Map<string, ProvinceSummary>();
      for (const c of (await load()).checkpoints) {
        if (!c.provinceCode) continue;
        const p = byCode.get(c.provinceCode)
          ?? { provinceCode: c.provinceCode, name: c.provinceCode, destinationCount: 0, coverThumbUrl: null, pins: [] };
        p.destinationCount++;
        p.pins.push({ id: c.id, name: name(c, lang), latitude: c.latitude, longitude: c.longitude, visited: c.isVisited });
        byCode.set(c.provinceCode, p);
      }
      return [...byCode.values()];
    },
    province: async (code, lang) => {
      // Điểm đã công khai có ảnh + câu chuyện ⇒ lấy bản đầy đủ; điểm chưa công khai chỉ có tên + toạ độ.
      const [all, published] = await Promise.all([load(), destinationsApi.province(code, lang).catch(() => null)]);
      const full = new Map((published?.destinations ?? []).map((d) => [d.id, d]));
      const list = all.checkpoints.filter((c) => c.provinceCode === code);
      if (list.length === 0) return null;
      return {
        provinceCode: code, name: published?.name ?? code,
        destinations: list.map((c) => full.get(c.id) ?? {
          id: c.id, name: name(c, lang), placeType: 'spot' as const, latitude: c.latitude, longitude: c.longitude,
          radiusMeters: c.radiusMeters ?? 100, summary: null, story: null, images: [],
        }),
      };
    },
  };
}
