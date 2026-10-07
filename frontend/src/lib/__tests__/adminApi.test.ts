/**
 * @jest-environment node
 */
import { adminFetch, adminErrorText, AdminApiError, setAdminApiHandlers } from '../adminApi';

function jsonResponse(status: number, body: unknown): Response {
  return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
}

describe('adminFetch', () => {
  let fetchMock: jest.Mock;
  const onUnauthenticated = jest.fn();
  const onPasswordChangeRequired = jest.fn();

  beforeEach(() => {
    fetchMock = jest.fn();
    global.fetch = fetchMock as unknown as typeof fetch;
    onUnauthenticated.mockReset();
    onPasswordChangeRequired.mockReset();
    setAdminApiHandlers({ onUnauthenticated, onPasswordChangeRequired });
  });

  it('gửi cookie (credentials include) + header X-ViTale-Staff, không có Authorization', async () => {
    fetchMock.mockResolvedValue(jsonResponse(200, { ok: true }));
    await adminFetch('/admin/products', { method: 'POST', json: { a: 1 } });

    const [url, init] = fetchMock.mock.calls[0];
    expect(String(url)).toMatch(/\/api\/v1\/admin\/products$/);
    expect(init.credentials).toBe('include');
    const headers = init.headers as Headers;
    expect(headers.get('X-ViTale-Staff')).toBe('1');
    expect(headers.get('Content-Type')).toBe('application/json');
    expect(headers.has('Authorization')).toBe(false);
    expect(init.body).toBe(JSON.stringify({ a: 1 }));
  });

  it('401 ở trang thường gọi onUnauthenticated', async () => {
    fetchMock.mockResolvedValue(jsonResponse(401, { errorCode: 'STAFF_UNAUTHENTICATED', error: 'x' }));
    await expect(adminFetch('/admin/products')).rejects.toBeInstanceOf(AdminApiError);
    expect(onUnauthenticated).toHaveBeenCalledTimes(1);
  });

  it('401 ở /admin/auth/login KHÔNG gọi onUnauthenticated', async () => {
    fetchMock.mockResolvedValue(jsonResponse(401, { errorCode: 'INVALID_CREDENTIALS', error: 'x' }));
    await expect(adminFetch('/admin/auth/login', { method: 'POST', json: {} })).rejects.toMatchObject({ code: 'INVALID_CREDENTIALS' });
    expect(onUnauthenticated).not.toHaveBeenCalled();
  });

  it('403 PASSWORD_CHANGE_REQUIRED gọi onPasswordChangeRequired', async () => {
    fetchMock.mockResolvedValue(jsonResponse(403, { errorCode: 'PASSWORD_CHANGE_REQUIRED', error: 'x' }));
    await expect(adminFetch('/admin/products')).rejects.toMatchObject({ status: 403 });
    expect(onPasswordChangeRequired).toHaveBeenCalledTimes(1);
    expect(onUnauthenticated).not.toHaveBeenCalled();
  });

  it('204 trả undefined', async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 204 }));
    await expect(adminFetch('/admin/auth/logout', { method: 'POST' })).resolves.toBeUndefined();
  });
});

describe('adminErrorText', () => {
  it('lỗi 500 có mã tra cứu 8 ký tự', () => {
    const err = new AdminApiError(500, 'INTERNAL_ERROR', 'boom', '00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01');
    const text = adminErrorText(err);
    const m = text.match(/Mã tra cứu: ([A-Z0-9]+)/);
    expect(m).not.toBeNull();
    expect(m![1]).toHaveLength(8);
    expect(m![1]).toBe('4BF92F35');
  });

  it('mã đã biết trả câu tiếng Việt', () => {
    expect(adminErrorText(new AdminApiError(401, 'INVALID_CREDENTIALS', 'x'))).toBe('Sai tên đăng nhập hoặc mật khẩu.');
  });

  // V3-02: chỉ lỗi mạng mới là "không kết nối"; lỗi JS khác không bị che.
  it('TypeError Failed to fetch → không kết nối được', () => {
    expect(adminErrorText(new TypeError('Failed to fetch'))).toBe('Không kết nối được máy chủ.');
  });

  it('lỗi JS khác → câu có mã tra cứu, không phải "không kết nối"', () => {
    const text = adminErrorText(new TypeError('Cannot read properties of undefined'));
    expect(text).not.toBe('Không kết nối được máy chủ.');
    expect(text).toMatch(/^Có lỗi hiển thị\. Mã tra cứu: [A-Z0-9]+$/);
  });
});
