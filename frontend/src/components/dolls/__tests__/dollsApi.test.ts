/**
 * P04 — fetchDolls / fetchDoll:
 * - 200 → trả dữ liệu nhận được
 * - lỗi mạng / 5xx → fallback (chỉ với slug "nang-tam")
 * - 404 → null (KHÔNG fallback)
 * - AbortError → throw lại
 */
import { fetchDoll, fetchDolls } from '../dollsApi';
import { FALLBACK_NANG_TAM_DETAIL, FALLBACK_NANG_TAM_SUMMARY } from '../dollsFallback';

const originalFetch = global.fetch;

afterEach(() => {
  global.fetch = originalFetch;
});

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

describe('fetchDolls', () => {
  it('trả mảng DollSummary khi 200', async () => {
    global.fetch = jest.fn(() => Promise.resolve(jsonResponse([FALLBACK_NANG_TAM_SUMMARY]))) as unknown as typeof fetch;
    const list = await fetchDolls();
    expect(list).toEqual([FALLBACK_NANG_TAM_SUMMARY]);
  });

  it('fallback về Nàng Tấm khi fetch ném lỗi mạng', async () => {
    global.fetch = jest.fn(() => Promise.reject(new Error('network down'))) as unknown as typeof fetch;
    const list = await fetchDolls();
    expect(list).toEqual([FALLBACK_NANG_TAM_SUMMARY]);
  });

  it('fallback khi response không phải array', async () => {
    global.fetch = jest.fn(() => Promise.resolve(jsonResponse({ not: 'an array' }))) as unknown as typeof fetch;
    const list = await fetchDolls();
    expect(list).toEqual([FALLBACK_NANG_TAM_SUMMARY]);
  });

  it('fallback khi 5xx', async () => {
    global.fetch = jest.fn(() => Promise.resolve(jsonResponse({}, 500))) as unknown as typeof fetch;
    const list = await fetchDolls();
    expect(list).toEqual([FALLBACK_NANG_TAM_SUMMARY]);
  });

  it('throw lại AbortError (KHÔNG nuốt thành fallback)', async () => {
    const abortErr = new Error('aborted');
    abortErr.name = 'AbortError';
    global.fetch = jest.fn(() => Promise.reject(abortErr)) as unknown as typeof fetch;
    await expect(fetchDolls(new AbortController().signal)).rejects.toBe(abortErr);
  });
});

describe('fetchDoll', () => {
  it('trả DollDetail khi 200', async () => {
    global.fetch = jest.fn(() => Promise.resolve(jsonResponse(FALLBACK_NANG_TAM_DETAIL))) as unknown as typeof fetch;
    const d = await fetchDoll('nang-tam');
    expect(d).toEqual(FALLBACK_NANG_TAM_DETAIL);
  });

  it('trả null khi 404 (KHÔNG fallback)', async () => {
    global.fetch = jest.fn(() => Promise.resolve(jsonResponse({}, 404))) as unknown as typeof fetch;
    const d = await fetchDoll('khong-ton-tai');
    expect(d).toBeNull();
  });

  it('fallback về Nàng Tấm khi lỗi mạng VÀ slug = "nang-tam"', async () => {
    global.fetch = jest.fn(() => Promise.reject(new Error('network'))) as unknown as typeof fetch;
    const d = await fetchDoll('nang-tam');
    expect(d).toEqual(FALLBACK_NANG_TAM_DETAIL);
  });

  it('trả null (KHÔNG fallback) khi lỗi mạng nhưng slug khác "nang-tam"', async () => {
    global.fetch = jest.fn(() => Promise.reject(new Error('network'))) as unknown as typeof fetch;
    const d = await fetchDoll('con-gai-quan-ho');
    expect(d).toBeNull();
  });

  it('fallback khi 5xx và slug = "nang-tam"', async () => {
    global.fetch = jest.fn(() => Promise.resolve(jsonResponse({}, 503))) as unknown as typeof fetch;
    const d = await fetchDoll('nang-tam');
    expect(d).toEqual(FALLBACK_NANG_TAM_DETAIL);
  });
});