const load = async (url: string | undefined) => {
  const prev = process.env.NEXT_PUBLIC_API_URL;
  if (url === undefined) delete process.env.NEXT_PUBLIC_API_URL; else process.env.NEXT_PUBLIC_API_URL = url;
  let base = '';
  await jest.isolateModulesAsync(async () => { base = (await import('../apiBase')).API_BASE_URL; });
  if (prev === undefined) delete process.env.NEXT_PUBLIC_API_URL; else process.env.NEXT_PUBLIC_API_URL = prev;
  return base;
};

describe('API_BASE_URL', () => {
  it.each([
    ['https://api.vitale.com.vn', 'https://api.vitale.com.vn/api/v1'],
    ['https://api.vitale.com.vn/', 'https://api.vitale.com.vn/api/v1'],
    ['https://api.vitale.com.vn/api/v1', 'https://api.vitale.com.vn/api/v1'],
    ['https://api.vitale.com.vn/api/v1/', 'https://api.vitale.com.vn/api/v1'],
    [undefined, 'http://localhost:5000/api/v1'],
    // V3-04: production sau proxy Cloudflare dùng đường dẫn tương đối.
    ['/api/v1', '/api/v1'],
    ['/api/v1/', '/api/v1'],
  ])('%s ⇒ %s', async (env, expected) => {
    expect(await load(env)).toBe(expected);
  });
});
