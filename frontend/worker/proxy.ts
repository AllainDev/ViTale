/**
 * V3-04 / V4-09: proxy `vitale.com.vn/api/v1/*` ⇒ Cloud Run (`env.API_ORIGIN`), gọi từ Worker `vitale` (worker/index.ts).
 * Một domain cho cả site + API (cookie host-only, không CORS); request đi qua Cloudflare (rate limit, chống bot).
 * Backend chỉ tin request có `X-ViTale-Proxy` khớp bí mật (REQUIRE_PROXY_SECRET).
 * Kiểu tự khai báo tối thiểu — không kéo @cloudflare/workers-types (thư mục này bị loại khỏi tsc của Next).
 */
export interface ProxyEnv {
  API_ORIGIN: string;
  PROXY_SECRET: string;
}

export interface ProxyContext {
  request: Request;
  env: ProxyEnv;
}

/** Header hop-by-hop + header do proxy tự đặt (client không được gửi giả). */
const DROP = [
  'connection', 'keep-alive', 'transfer-encoding', 'upgrade', 'te', 'trailer',
  'proxy-authorization', 'proxy-authenticate', 'proxy-connection', 'host',
  'x-vitale-proxy', 'x-real-ip', 'x-country', 'x-forwarded-host', 'x-forwarded-proto',
];

function unavailable(status: number): Response {
  // Không bao giờ lộ URL *.run.app hay chi tiết lỗi mạng.
  return new Response(JSON.stringify({ errorCode: 'UPSTREAM_UNAVAILABLE', message: 'Service temporarily unavailable.' }), {
    status,
    headers: { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' },
  });
}

export async function onRequest({ request, env }: ProxyContext): Promise<Response> {
  if (!env.API_ORIGIN || !env.PROXY_SECRET) return unavailable(502);

  const url = new URL(request.url);
  const target = env.API_ORIGIN.replace(/\/+$/, '') + url.pathname + url.search;

  const headers = new Headers(request.headers);
  for (const h of DROP) headers.delete(h);
  headers.set('X-ViTale-Proxy', env.PROXY_SECRET);
  headers.set('X-Real-IP', request.headers.get('CF-Connecting-IP') ?? '');
  headers.set('X-Country', request.headers.get('CF-IPCountry') ?? '');
  headers.set('X-Forwarded-Host', url.host);
  headers.set('X-Forwarded-Proto', 'https');
  if (!headers.has('X-Request-Id')) headers.set('X-Request-Id', crypto.randomUUID());

  const hasBody = request.method !== 'GET' && request.method !== 'HEAD';
  let upstream: Response;
  try {
    upstream = await fetch(target, {
      method: request.method,
      headers,
      body: hasBody ? request.body : undefined,
      redirect: 'manual',
      // Body dạng stream (không đọc hết vào bộ nhớ) — Node/undici bắt buộc khai báo duplex.
      ...(hasBody ? { duplex: 'half' } : {}),
    } as RequestInit);
  } catch {
    return unavailable(502);
  }

  // Giữ nguyên body dạng stream (SSE chảy qua) + mọi header kể cả nhiều Set-Cookie.
  return new Response(upstream.body, { status: upstream.status, statusText: upstream.statusText, headers: upstream.headers });
}
