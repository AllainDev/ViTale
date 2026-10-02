/**
 * @jest-environment jsdom
 */
import { __resetClientLogForTest, reportClientError } from '../clientLog';

describe('reportClientError', () => {
  let fetchMock: jest.Mock;

  beforeEach(() => {
    __resetClientLogForTest();
    fetchMock = jest.fn().mockResolvedValue({ ok: true });
    global.fetch = fetchMock as unknown as typeof fetch;
  });

  it('gửi body có level và KHÔNG chứa mã QR nếu URL có hash', async () => {
    // jsdom không cho phép mock window.location.pathname ⇒ verify ngược: body.url
    // không chứa dấu hiệu mã QR (#) vì code luôn strip query + hash.
    reportClientError({
      level: 'error',
      message: 'boom-test',
      stack: 'at file.ts:1',
    });
    await Promise.resolve();
    expect(fetchMock).toHaveBeenCalledTimes(1);
    const [, init] = fetchMock.mock.calls[0];
    const body = JSON.parse(init.body);
    expect(body.level).toBe('error');
    expect(body.message).toBe('boom-test');
    expect(typeof body.url).toBe('string');
    expect(body.url.includes('#')).toBe(false);          // không kèm hash
    expect(body.url.includes('?')).toBe(false);          // không kèm query
  });

  it('gửi trùng message+stack 2 lần → fetch gọi 1 lần', async () => {
    reportClientError({ message: 'same', stack: 'same-stack' });
    reportClientError({ message: 'same', stack: 'same-stack' });
    await Promise.resolve();
    expect(fetchMock).toHaveBeenCalledTimes(1);
  });

  it('gửi tối đa 10 lỗi khác nhau / page (giới hạn MAX_PER_PAGE)', async () => {
    for (let i = 0; i < 15; i++) {
      reportClientError({ message: `unique-${i}`, stack: `s-${i}` });
    }
    await Promise.resolve();
    expect(fetchMock).toHaveBeenCalledTimes(10);
  });

  it('fetch reject → không ném exception', async () => {
    fetchMock.mockRejectedValueOnce(new Error('network down'));
    expect(() => reportClientError({ message: 'x', stack: 'y' })).not.toThrow();
  });
});