// V3-13: quy tắc thuần của hộ chiếu — ô tỉnh, tiến độ theo miền, tem thị thực. Không tự cộng XP:
// mọi thứ suy ra từ dữ liệu server (dấu = user stamps, điểm đến = API công khai).
import mapData from '../../data/vnMap34.json';

export type Zone = 'north' | 'central' | 'south';

/** 34 tỉnh (2025) → miền. Mã khớp `vnMap34.json` — test kiểm đủ 34 mã. */
export const ZONE_OF: Record<string, Zone> = {
  TQ: 'north', CB: 'north', LC: 'north', LCAI: 'north', TN: 'north', DB: 'north', LS: 'north', SL: 'north',
  PT: 'north', BN: 'north', QN: 'north', HN: 'north', HP: 'north', HY: 'north', NB: 'north',
  TH: 'central', NA: 'central', HT: 'central', QT: 'central', HUE: 'central', DN: 'central', QNG: 'central',
  GL: 'central', DL: 'central', KH: 'central', LD: 'central',
  DNI: 'south', TNI: 'south', HCM: 'south', DT: 'south', AG: 'south', VL: 'south', CT: 'south', CM: 'south',
};

export const ZONES: Zone[] = ['north', 'central', 'south'];

type MapProvince = { id: string; name: string; nameEn: string; centroid: [number, number] };
/** Tỉnh theo thứ tự Bắc → Nam (tâm y tăng dần). */
export const MAP_PROVINCES: MapProvince[] = [...(mapData as unknown as { provinces: MapProvince[] }).provinces]
  .sort((a, b) => a.centroid[1] - b.centroid[1]);

export interface StampInput { checkpointId: string; unlockedAt: string }
export interface ProvinceInput { provinceCode: string; pins: { id: string }[] }

export interface ProvinceCell {
  code: string;
  zone: Zone;
  total: number;
  visited: number;
  /** Ngày check-in gần nhất trong tỉnh (ISO) — null nếu chưa có dấu. */
  lastAt: string | null;
  state: 'empty' | 'open' | 'stamped';
}

export function buildCells(provinces: ProvinceInput[], stamps: StampInput[]): ProvinceCell[] {
  const at = new Map(stamps.map((s) => [s.checkpointId.toLowerCase(), s.unlockedAt]));
  const byCode = new Map(provinces.map((p) => [p.provinceCode, p]));
  return MAP_PROVINCES.map(({ id }) => {
    const pins = byCode.get(id)?.pins ?? [];
    const dates = pins.map((p) => at.get(p.id.toLowerCase())).filter((d): d is string => !!d).sort();
    const visited = dates.length;
    return {
      code: id,
      zone: ZONE_OF[id],
      total: pins.length,
      visited,
      lastAt: dates.at(-1) ?? null,
      state: visited > 0 ? 'stamped' : pins.length > 0 ? 'open' : 'empty',
    };
  });
}

export interface Progress { done: number; total: number }

export function zoneProgress(cells: ProvinceCell[]): Record<Zone | 'all', Progress> {
  const count = (list: ProvinceCell[]) => ({ done: list.filter((c) => c.state === 'stamped').length, total: list.length });
  return {
    all: count(cells),
    north: count(cells.filter((c) => c.zone === 'north')),
    central: count(cells.filter((c) => c.zone === 'central')),
    south: count(cells.filter((c) => c.zone === 'south')),
  };
}

export type AchievementKey = 'firstStamp' | 'north' | 'central' | 'south' | 'crossCountry' | 'metTam' | 'dollOwner' | 'all34';

export interface Achievement {
  key: AchievementKey;
  unlocked: boolean;
  progress: Progress;
  /** Số còn thiếu — điền vào gợi ý "{left}". */
  left: number;
}

export interface StatusInput { stamps: StampInput[]; ownedDolls: unknown[]; firstChatAt?: string | null }

export function computeAchievements(status: StatusInput, cells: ProvinceCell[]): Achievement[] {
  const z = zoneProgress(cells);
  const of = (key: AchievementKey, done: number, total: number): Achievement =>
    ({ key, unlocked: total > 0 && done >= total, progress: { done: Math.min(done, total), total }, left: Math.max(0, total - done) });
  const zonesWithStamp = ZONES.filter((k) => z[k].done > 0).length;
  return [
    of('firstStamp', status.stamps.length > 0 ? 1 : 0, 1),
    of('north', z.north.done, z.north.total),
    of('central', z.central.done, z.central.total),
    of('south', z.south.done, z.south.total),
    of('crossCountry', zonesWithStamp, 3),
    of('metTam', status.firstChatAt ? 1 : 0, 1),
    of('dollOwner', status.ownedDolls.length > 0 ? 1 : 0, 1),
    of('all34', z.all.done, z.all.total),
  ];
}

/** Góc nghiêng con dấu −8°…8°, cố định theo mã tỉnh. */
export function stampTilt(code: string): number {
  let h = 0;
  for (const ch of code) h = (h * 31 + ch.charCodeAt(0)) >>> 0;
  return (h % 17) - 8;
}

/** Số hộ chiếu = 8 ký tự cuối của id (bỏ gạch). */
export function passportNumber(id: string): string {
  return id.replace(/-/g, '').slice(-8).toUpperCase();
}
