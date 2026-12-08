import { ELEMENTS, findStop, journeyPath, parseJourneyPath, REGIONS, seasonForMonth, SEASONS, TOURS } from '../journey';
import { screenFromPath } from '../routes';

describe('journey', () => {
  it('seasonForMonth', () => {
    expect([1, 2, 4, 5, 8, 9, 11, 12].map(seasonForMonth)).toEqual(['winter', 'spring', 'spring', 'summer', 'summer', 'autumn', 'autumn', 'winter']);
  });

  it('paths', () => {
    expect(journeyPath('vi')).toBe('/vi/journey');
    expect(journeyPath('en', 'north-spring', 'van-mieu')).toBe('/en/journey/north-spring/van-mieu');
    expect(parseJourneyPath('/vi/journey/north-spring/van-mieu')).toEqual({ tour: 'north-spring', stop: 'van-mieu' });
    expect(parseJourneyPath('/vi/journey')).toEqual({});
    expect(screenFromPath('/en/journey/north-spring').screen).toBe('journey');
    expect(screenFromPath('/en/journeyx').screen).toBe('assistant');
    expect(findStop('north-spring', 'nope')).toBeUndefined();
  });

  it('published tours are complete in both languages', () => {
    const seen = new Set<string>();
    const filled = (v: { en: string; vi: string }) => v.en.trim() !== '' && v.vi.trim() !== '';
    for (const t of TOURS) {
      expect(REGIONS).toContain(t.region);
      expect(SEASONS).toContain(t.season);
      expect(seen.has(`${t.region}-${t.season}`)).toBe(false);
      seen.add(`${t.region}-${t.season}`);
      expect(t.stops).toHaveLength(4);
      expect(t.highlights).toHaveLength(5);
      expect(new Set(t.stops.map((s) => s.slug)).size).toBe(4);
      expect([t.name, t.intro].every(filled)).toBe(true);
      for (const h of t.highlights) {
        expect(filled(h.title) && filled(h.text)).toBe(true);
        if (h.stop) expect(t.stops.map((s) => s.slug)).toContain(h.stop);
      }
      for (const s of t.stops) {
        expect([s.name, s.area, s.teaser, s.tamStory, s.weather].every(filled)).toBe(true);
        expect(s.province).toMatch(/^[A-Z]{2,4}$/);
        expect(s.gallery.length).toBeGreaterThanOrEqual(5);
        // 5 giác quan, đúng thứ tự vòng tương sinh, đủ 2 ngôn ngữ
        expect(s.senses.map((x) => x.element)).toEqual(ELEMENTS);
        for (const x of s.senses) expect([x.title, x.text, x.tam].every(filled)).toBe(true);
      }
    }
  });
});
