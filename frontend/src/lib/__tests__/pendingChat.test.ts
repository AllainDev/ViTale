import { clearPendingChat, getPendingChat, savePendingChat, subscribePendingChat } from '../pendingChat';

const KEY = 'vitale:pendingChat';
const DAY_MS = 24 * 60 * 60 * 1000;

describe('pendingChat (V4-05: localStorage, 24 giờ)', () => {
  beforeEach(() => {
    localStorage.clear();
    sessionStorage.clear();
    jest.useFakeTimers();
    jest.setSystemTime(new Date('2026-10-07T12:00:00Z'));
  });
  afterEach(() => {
    jest.useRealTimers();
    jest.restoreAllMocks();
  });

  it('lưu vào localStorage rồi đọc lại', () => {
    savePendingChat('Kể chuyện Hồ Gươm');
    expect(getPendingChat()).toBe('Kể chuyện Hồ Gươm');
    expect(localStorage.getItem(KEY)).not.toBeNull();
    expect(sessionStorage.getItem(KEY)).toBeNull();
  });

  it('còn hạn tới đúng 24 giờ; quá 24 giờ + 1 ms ⇒ null và xoá key', () => {
    savePendingChat('câu hỏi');
    jest.setSystemTime(Date.now() + DAY_MS);
    expect(getPendingChat()).toBe('câu hỏi');
    jest.setSystemTime(Date.now() + 1);
    expect(getPendingChat()).toBeNull();
    expect(localStorage.getItem(KEY)).toBeNull();
  });

  it('key cũ trong sessionStorage được chuyển sang localStorage, giữ createdAt', () => {
    const createdAt = Date.now() - 60_000;
    sessionStorage.setItem(KEY, JSON.stringify({ text: 'cũ', createdAt }));

    expect(getPendingChat()).toBe('cũ');
    expect(sessionStorage.getItem(KEY)).toBeNull();
    expect(JSON.parse(localStorage.getItem(KEY)!)).toEqual({ text: 'cũ', createdAt });
  });

  it('clear xoá câu chờ', () => {
    savePendingChat('x');
    clearPendingChat();
    expect(getPendingChat()).toBeNull();
  });

  it('dữ liệu hỏng ⇒ null', () => {
    localStorage.setItem(KEY, 'not json');
    expect(getPendingChat()).toBeNull();
  });

  it('subscribePendingChat chỉ gọi lại với sự kiện storage đúng key; huỷ đăng ký được', () => {
    const cb = jest.fn();
    const off = subscribePendingChat(cb);

    window.dispatchEvent(new StorageEvent('storage', { key: 'other' }));
    expect(cb).not.toHaveBeenCalled();
    window.dispatchEvent(new StorageEvent('storage', { key: KEY }));
    expect(cb).toHaveBeenCalledTimes(1);

    off();
    window.dispatchEvent(new StorageEvent('storage', { key: KEY }));
    expect(cb).toHaveBeenCalledTimes(1);
  });

  it('trình duyệt chặn lưu trữ ⇒ không văng lỗi', () => {
    jest.spyOn(Storage.prototype, 'setItem').mockImplementation(() => { throw new Error('blocked'); });
    jest.spyOn(Storage.prototype, 'getItem').mockImplementation(() => { throw new Error('blocked'); });
    expect(() => savePendingChat('x')).not.toThrow();
    expect(getPendingChat()).toBeNull();
    expect(() => clearPendingChat()).not.toThrow();
  });
});
