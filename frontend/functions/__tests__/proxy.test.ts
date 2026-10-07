/**
 * @jest-environment node
 */
import { onRequest } from '../api/v1/[[path]]';

const env = { API_ORIGIN: 'https://vitale-api-abc123.a.run.app/', PROXY_SECRET: 'proxy-secret-test' };

describe('Pages Function proxy /api/v1/*', () => {
  let fetchMock: jest.Mock;
  beforeEach(() => {
    fetchMock = jest.fn();
    global.fetch = fetchMock as unknown as typeof fetch;
  });

  it('giữ method, path, query, body; thêm header bí mật + IP; bỏ hop-by-hop và header giả mạo', async () => {
    fetchMock.mockResolvedValue(new Response('{"ok":true}', { status: 201 }));
    const req = new Request('https://vitale.com.vn/api/v1/requests?x=1', {
      method: 'POST',
      body: '{"a":1}',
      headers: {
        'Content-Type': 'application/json',
        Connection: 'keep-alive',
        'CF-Connecting-IP': '203.0.113.7',
        'CF-IPCountry': 'VN',
        'X-ViTale-Proxy': 'gia-mao',
        'X-Real-IP': '6.6.6.6',
      },
    });

    const res = await onRequest({ request: req, env });

    expect(res.status).toBe(201);
    const [url, init] = fetchMock.mock.calls[0];
    expect(url).toBe('https://vitale-api-abc123.a.run.app/api/v1/requests?x=1');
    expect(init.method).toBe('POST');
    expect(init.redirect).toBe('manual');
    expect(await new Response(init.body).text()).toBe('{"a":1}');
    const h = init.headers as Headers;
    expect(h.get('X-ViTale-Proxy')).toBe('proxy-secret-test');
    expect(h.get('X-Real-IP')).toBe('203.0.113.7');
    expect(h.get('X-Country')).toBe('VN');
    expect(h.get('X-Forwarded-Host')).toBe('vitale.com.vn');
    expect(h.get('X-Request-Id')).toBeTruthy();
    expect(h.has('connection')).toBe(false);
    expect(h.has('host')).toBe(false);
  });

  it('GET không gửi body', async () => {
    fetchMock.mockResolvedValue(new Response('[]'));
    await onRequest({ request: new Request('https://vitale.com.vn/api/v1/dolls'), env });
    expect(fetchMock.mock.calls[0][1].body).toBeUndefined();
  });

  it('giữ đủ 2 Set-Cookie và body stream', async () => {
    const headers = new Headers();
    headers.append('Set-Cookie', 'vitale_jwt=a; Path=/; HttpOnly');
    headers.append('Set-Cookie', 'vitale_refresh_token=b; Path=/api/v1/auth; HttpOnly');
    headers.set('Content-Type', 'text/event-stream');
    fetchMock.mockResolvedValue(new Response('event: content\ndata: {}\n\n', { status: 200, headers }));

    const res = await onRequest({ request: new Request('https://vitale.com.vn/api/v1/auth/login', { method: 'POST', body: '{}' }), env });

    expect(res.headers.getSetCookie()).toHaveLength(2);
    expect(await res.text()).toContain('event: content');
  });

  it('lỗi mạng upstream ⇒ 502 UPSTREAM_UNAVAILABLE, không lộ run.app', async () => {
    fetchMock.mockRejectedValue(new TypeError('connect ECONNREFUSED vitale-api-abc123.a.run.app'));

    const res = await onRequest({ request: new Request('https://vitale.com.vn/api/v1/health'), env });

    expect(res.status).toBe(502);
    const body = await res.text();
    expect(body).toContain('UPSTREAM_UNAVAILABLE');
    expect(body).not.toContain('run.app');
  });

  it('thiếu cấu hình ⇒ 502, không gọi upstream', async () => {
    const res = await onRequest({ request: new Request('https://vitale.com.vn/api/v1/health'), env: { API_ORIGIN: '', PROXY_SECRET: '' } });
    expect(res.status).toBe(502);
    expect(fetchMock).not.toHaveBeenCalled();
  });
});
