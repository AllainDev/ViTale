import { track, trackOnce, visitorId, normalizePath, trackPageView } from '../analytics';

describe('analytics', () => {
  let beacon: jest.Mock;
  beforeEach(() => {
    sessionStorage.clear();
    beacon = jest.fn(() => true);
    Object.defineProperty(navigator, 'sendBeacon', { value: beacon, configurable: true });
  });

  const sent = (i: number) => new Promise<Record<string, unknown> & { sessionId: string }>(res => {
    const r = new FileReader();
    r.onload = () => res(JSON.parse(String(r.result)));
    r.readAsText(beacon.mock.calls[i][1] as Blob);
  });

  it('sends name, stable session id and props via beacon as text/plain', async () => {
    track('checkin_attempt', { result: 'rejected', reason: 'TOO_FAR' });
    track('demo_question');
    expect(beacon).toHaveBeenCalledTimes(2);
    expect(beacon.mock.calls[0][0]).toMatch(/\/api\/v1\/events$/);
    expect((beacon.mock.calls[0][1] as Blob).type).toContain('text/plain');
    const a = await sent(0), b = await sent(1);
    expect(a).toMatchObject({ name: 'checkin_attempt', lang: 'en', props: { result: 'rejected', reason: 'TOO_FAR' } });
    expect(a.sessionId).toBeTruthy();
    expect(b.sessionId).toBe(a.sessionId);
  });

  it('sends visitorId only with page_view (not linkable to account events)', async () => {
    track('login');
    trackPageView('/vi/discover');
    expect((await sent(0)).visitorId ?? null).toBeNull();
    expect(typeof (await sent(1)).visitorId).toBe('string');
  });

  it('trackOnce sends only once per tab session', () => {
    trackOnce('login'); trackOnce('login');
    expect(beacon).toHaveBeenCalledTimes(1);
  });

  it('normalizePath strips lang, trailing slash, admin; caps 40', () => {
    expect(normalizePath('/vi/discover')).toBe('/discover');
    expect(normalizePath('/en')).toBe('/');
    expect(normalizePath('/vi')).toBe('/');
    expect(normalizePath('/scan')).toBe('/scan');
    expect(normalizePath('/admin/traffic')).toBeNull();
    expect(normalizePath('/vi/dolls/')).toBe('/dolls');
    expect(normalizePath('/' + 'a'.repeat(59))).toHaveLength(40);
  });

  it('trackPageView never sends hash', async () => {
    location.hash = '#t=SECRET';
    trackPageView('/scan');
    const b = await sent(0);
    expect(JSON.stringify(b)).toContain('"path":"/scan"');
    expect(JSON.stringify(b)).not.toContain('SECRET');
    expect(b.name).toBe('page_view');
    location.hash = '';
  });

  it('visitorId is stable; storage failure gives null and still sends', async () => {
    expect(visitorId()).toBe(visitorId());
    const spy = jest.spyOn(Storage.prototype, 'getItem').mockImplementation(() => { throw new Error('x'); });
    expect(visitorId()).toBeNull();
    trackPageView('/vi');
    spy.mockRestore();
    expect((await sent(0)).visitorId).toBeNull();
  });
});
