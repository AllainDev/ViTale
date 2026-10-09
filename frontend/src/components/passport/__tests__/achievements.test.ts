import { buildCells, zoneProgress, computeAchievements, ZONE_OF, MAP_PROVINCES, stampTilt, passportNumber } from '../achievements';

describe('passport achievements (V3-13)', () => {
  it('bảng miền khớp đủ 34 mã của vnMap34.json: Bắc 15, Trung 11, Nam 8', () => {
    expect(MAP_PROVINCES).toHaveLength(34);
    for (const p of MAP_PROVINCES) expect(ZONE_OF[p.id]).toBeDefined();
    const z = zoneProgress(buildCells([], []));
    expect([z.north.total, z.central.total, z.south.total, z.all.total]).toEqual([15, 11, 8, 34]);
  });

  const provinces = [
    { provinceCode: 'HN', pins: [{ id: 'A' }, { id: 'b' }, { id: 'c' }] },
    { provinceCode: 'HUE', pins: [{ id: 'd' }] },
    { provinceCode: 'HCM', pins: [{ id: 'e' }] },
  ];

  it('ô tỉnh: trống / mở / đã đóng dấu, đếm điểm và ngày gần nhất', () => {
    const cells = buildCells(provinces, [
      { checkpointId: 'a', unlockedAt: '2026-10-01T00:00:00Z' },
      { checkpointId: 'b', unlockedAt: '2026-10-05T00:00:00Z' },
      { checkpointId: 'zzz', unlockedAt: '2026-10-06T00:00:00Z' },
    ]);
    const hn = cells.find((c) => c.code === 'HN')!;
    expect(hn).toMatchObject({ state: 'stamped', visited: 2, total: 3, lastAt: '2026-10-05T00:00:00Z' });
    expect(cells.find((c) => c.code === 'HUE')!.state).toBe('open');
    expect(cells.find((c) => c.code === 'CM')!.state).toBe('empty');
    expect(zoneProgress(cells).all).toEqual({ done: 1, total: 34 });
  });

  it('tem: đạt / chưa đạt theo dữ liệu', () => {
    const none = computeAchievements({ stamps: [], ownedDolls: [], firstChatAt: null }, buildCells(provinces, []));
    expect(none.every((a) => !a.unlocked)).toBe(true);
    expect(none.find((a) => a.key === 'north')!.left).toBe(15);

    const stamps = [{ checkpointId: 'a', unlockedAt: 'x' }, { checkpointId: 'd', unlockedAt: 'x' }, { checkpointId: 'e', unlockedAt: 'x' }];
    const got = computeAchievements({ stamps, ownedDolls: [{}], firstChatAt: '2026-10-01' }, buildCells(provinces, stamps));
    const by = Object.fromEntries(got.map((a) => [a.key, a]));
    expect(by.firstStamp.unlocked).toBe(true);
    expect(by.crossCountry.unlocked).toBe(true);
    expect(by.metTam.unlocked).toBe(true);
    expect(by.dollOwner.unlocked).toBe(true);
    expect(by.north.unlocked).toBe(false);
    expect(by.north.progress).toEqual({ done: 1, total: 15 });
    expect(by.all34.left).toBe(31);
  });

  it('góc dấu cố định trong −8…8, số hộ chiếu 8 ký tự', () => {
    for (const p of MAP_PROVINCES) {
      expect(stampTilt(p.id)).toBeGreaterThanOrEqual(-8);
      expect(stampTilt(p.id)).toBeLessThanOrEqual(8);
    }
    expect(stampTilt('HN')).toBe(stampTilt('HN'));
    expect(passportNumber('0199c3a1-7f2e-7b44-9a1d-12ab34cd56ef')).toBe('34CD56EF');
  });
});
