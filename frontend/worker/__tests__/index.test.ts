/**
 * @jest-environment node
 */
import worker from '../index';

describe('Worker vitale: /api/v1/* ⇒ proxy, còn lại ⇒ file tĩnh', () => {
  const assets = { fetch: jest.fn(async () => new Response('static')) };
  const env = { API_ORIGIN: 'https://vitale-api-abc123.a.run.app', PROXY_SECRET: 's', ASSETS: assets };
  let fetchMock: jest.Mock;
  beforeEach(() => {
    assets.fetch.mockClear();
    fetchMock = jest.fn(async () => new Response('{"ok":true}'));
    global.fetch = fetchMock as unknown as typeof fetch;
  });

  it('/api/v1/collections ⇒ gọi API_ORIGIN, không đụng ASSETS', async () => {
    await worker.fetch(new Request('https://vitale.com.vn/api/v1/collections'), env);

    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(String(fetchMock.mock.calls[0][0])).toBe('https://vitale-api-abc123.a.run.app/api/v1/collections');
    expect(assets.fetch).not.toHaveBeenCalled();
  });

  it.each(['/vi/', '/api-docs', '/api/v10'])('%s ⇒ ASSETS, không gọi fetch', async (p) => {
    const res = await worker.fetch(new Request(`https://vitale.com.vn${p}`), env);

    expect(await res.text()).toBe('static');
    expect(assets.fetch).toHaveBeenCalledTimes(1);
    expect(fetchMock).not.toHaveBeenCalled();
  });
});
