import {
  ACCESSORY_STORIES,
  ACCESSORY_DISPLAY,
  ACCESSORY_ZONES,
  ALL_ACCESSORY_KEYS,
  getAccessoryPrompt,
  getAccessoryDisplay,
  type AccessoryKey,
} from '../accessoryStories';

describe('accessoryStories', () => {
  // V-32.9e: chỉ còn 2 accessory (avatar model nàng Tấm đội nón ba tầm +
  // mặc áo tứ thân). ĐÃ BỎ dây đeo eo (không có trên model).
  const VALID_KEYS = ['nonBaTam', 'aoTuThan'] as const;

  describe('ACCESSORY_STORIES', () => {
    it('has exactly 2 keys (nonBaTam / aoTuThan)', () => {
      expect(Object.keys(ACCESSORY_STORIES).sort()).toEqual(
        [...VALID_KEYS].sort(),
      );
    });

    it.each(VALID_KEYS)('%s has both vi and en prompts ≥ 80 chars', (key) => {
      const stories = ACCESSORY_STORIES[key];
      expect(stories.vi.length).toBeGreaterThanOrEqual(80);
      expect(stories.en.length).toBeGreaterThanOrEqual(80);
      expect(typeof stories.vi).toBe('string');
      expect(typeof stories.en).toBe('string');
    });

    it.each(VALID_KEYS)('%s prompt contains the accessory keyword', (key) => {
      const keyword = key === 'nonBaTam' ? 'nón ba tầm' : 'áo tứ thân';
      expect(ACCESSORY_STORIES[key].vi).toContain(keyword);
      const enKey = key === 'nonBaTam' ? 'three-tier' : 'four-panel';
      expect(ACCESSORY_STORIES[key].en.toLowerCase()).toContain(enKey.toLowerCase());
    });

    it('vi and en prompts are different', () => {
      VALID_KEYS.forEach((key) => {
        expect(ACCESSORY_STORIES[key].vi).not.toBe(ACCESSORY_STORIES[key].en);
      });
    });
  });

  describe('ACCESSORY_DISPLAY', () => {
    it('has matching keys', () => {
      expect(Object.keys(ACCESSORY_DISPLAY).sort()).toEqual(
        [...VALID_KEYS].sort(),
      );
    });
  });

  describe('ACCESSORY_ZONES', () => {
    it('zones are positioned within the canvas (0-100 %)', () => {
      VALID_KEYS.forEach((key) => {
        const z = ACCESSORY_ZONES[key];
        expect(z.topPct).toBeGreaterThanOrEqual(0);
        expect(z.topPct).toBeLessThanOrEqual(100);
        expect(z.leftPct).toBeGreaterThanOrEqual(0);
        expect(z.leftPct).toBeLessThanOrEqual(100);
        expect(z.sizePx).toBeGreaterThan(20);
        expect(z.sizePx).toBeLessThan(160);
      });
    });

    // V-32.9e: thứ tự vẫn nonBaTam trên, aoTuThan dưới.
    it('nonBaTam is above aoTuThan (topographically consistent)', () => {
      expect(ACCESSORY_ZONES.nonBaTam.topPct).toBeLessThan(ACCESSORY_ZONES.aoTuThan.topPct);
    });
  });

  describe('ALL_ACCESSORY_KEYS', () => {
    it('exposes the 2 keys', () => {
      expect([...ALL_ACCESSORY_KEYS].sort()).toEqual(
        [...VALID_KEYS].sort(),
      );
    });

    it('does NOT contain the dropped dayDeoEo', () => {
      expect([...ALL_ACCESSORY_KEYS]).not.toContain('dayDeoEo');
    });
  });

  describe('getAccessoryPrompt', () => {
    it('returns vi prompt by default', () => {
      expect(getAccessoryPrompt('nonBaTam', 'vi')).toBe(ACCESSORY_STORIES.nonBaTam.vi);
    });
    it('returns en prompt when language=en', () => {
      expect(getAccessoryPrompt('nonBaTam', 'en')).toBe(ACCESSORY_STORIES.nonBaTam.en);
    });
    it('falls back to vi for unknown language', () => {
      expect(getAccessoryPrompt('aoTuThan', 'fr')).toBe(ACCESSORY_STORIES.aoTuThan.vi);
    });
    it('throws on unknown key', () => {
      expect(() => getAccessoryPrompt('xx' as AccessoryKey, 'vi')).toThrow(/Unknown accessory key/);
    });
    it('throws on dropped dayDeoEo key', () => {
      expect(() => getAccessoryPrompt('dayDeoEo' as AccessoryKey, 'vi')).toThrow(/Unknown accessory key/);
    });
  });

  describe('getAccessoryDisplay', () => {
    it('returns correct display for vi and en', () => {
      expect(getAccessoryDisplay('nonBaTam', 'vi')).toBe('Nón ba tầm');
      expect(getAccessoryDisplay('nonBaTam', 'en')).toBe('Three-tier hat');
      expect(getAccessoryDisplay('aoTuThan', 'vi')).toBe('Áo tứ thân');
      expect(getAccessoryDisplay('aoTuThan', 'en')).toBe('Four-panel dress');
    });
  });
});
