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
  const VALID_KEYS = ['hat', 'ao', 'dayDeoEo'] as const;

  describe('ACCESSORY_STORIES', () => {
    it('has exactly 3 keys (hat / ao / dayDeoEo)', () => {
      expect(Object.keys(ACCESSORY_STORIES).sort()).toEqual(
        [...VALID_KEYS].sort(),
      );
    });

    it.each(VALID_KEYS)('%s has both vi and en prompts ≥ 20 chars', (key) => {
      const stories = ACCESSORY_STORIES[key];
      expect(stories.vi.length).toBeGreaterThanOrEqual(20);
      expect(stories.en.length).toBeGreaterThanOrEqual(20);
      expect(typeof stories.vi).toBe('string');
      expect(typeof stories.en).toBe('string');
    });

    it.each(VALID_KEYS)('%s prompt contains the accessory keyword', (key) => {
      // Each prompt should hint at the accessory so LLM doesn't go generic.
      const keyword = key === 'hat' ? 'nón lá' : key === 'ao' ? 'áo dài' : 'ruột tượng';
      expect(ACCESSORY_STORIES[key].vi).toContain(keyword);
      const enKey = key === 'hat' ? 'conical' : key === 'ao' ? 'Lemur' : 'ruột tượng';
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

    it('hat is above ao, ao is above dayDeoEo', () => {
      expect(ACCESSORY_ZONES.hat.topPct).toBeLessThan(ACCESSORY_ZONES.ao.topPct);
      expect(ACCESSORY_ZONES.ao.topPct).toBeLessThan(ACCESSORY_ZONES.dayDeoEo.topPct);
    });
  });

  describe('ALL_ACCESSORY_KEYS', () => {
    it('exposes the 3 keys', () => {
      expect([...ALL_ACCESSORY_KEYS].sort()).toEqual(
        [...VALID_KEYS].sort(),
      );
    });
  });

  describe('getAccessoryPrompt', () => {
    it('returns vi prompt by default', () => {
      expect(getAccessoryPrompt('hat', 'vi')).toBe(ACCESSORY_STORIES.hat.vi);
    });
    it('returns en prompt when language=en', () => {
      expect(getAccessoryPrompt('hat', 'en')).toBe(ACCESSORY_STORIES.hat.en);
    });
    it('falls back to vi for unknown language', () => {
      expect(getAccessoryPrompt('ao', 'fr')).toBe(ACCESSORY_STORIES.ao.vi);
    });
    it('throws on unknown key', () => {
      expect(() => getAccessoryPrompt('xx' as AccessoryKey, 'vi')).toThrow(/Unknown accessory key/);
    });
  });

  describe('getAccessoryDisplay', () => {
    it('returns correct display for vi and en', () => {
      expect(getAccessoryDisplay('hat', 'vi')).toBe('Nón lá');
      expect(getAccessoryDisplay('hat', 'en')).toBe('Conical hat');
      expect(getAccessoryDisplay('ao', 'vi')).toBe('Áo dài');
      expect(getAccessoryDisplay('ao', 'en')).toBe('Áo dài');
      expect(getAccessoryDisplay('dayDeoEo', 'vi')).toBe('Dây đeo eo');
      expect(getAccessoryDisplay('dayDeoEo', 'en')).toBe('Waist sash');
    });
  });
});
