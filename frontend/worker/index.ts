/**
 * V4-09: Worker `vitale` = file tĩnh (out/) + proxy /api/v1/* tới Cloud Run.
 * wrangler.jsonc `run_worker_first: ["/api/*"]` ⇒ file tĩnh có sẵn không chạy code này (không tính request Worker).
 */
import { onRequest, type ProxyEnv } from './proxy';

interface Env extends ProxyEnv { ASSETS: { fetch(req: Request): Promise<Response> } }

export default {
  fetch(request: Request, env: Env): Promise<Response> {
    const { pathname } = new URL(request.url);
    if (pathname === '/api/v1' || pathname.startsWith('/api/v1/')) return onRequest({ request, env });
    return env.ASSETS.fetch(request);
  },
};
