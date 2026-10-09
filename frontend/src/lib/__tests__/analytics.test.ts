import { track, trackOnce } from '../analytics';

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

  it('trackOnce sends only once per tab session', () => {
    trackOnce('login'); trackOnce('login');
    expect(beacon).toHaveBeenCalledTimes(1);
  });
});
