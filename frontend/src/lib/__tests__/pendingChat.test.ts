import { clearPendingChat, getPendingChat, savePendingChat } from '../pendingChat';

describe('pendingChat (V3-08)', () => {
  beforeEach(() => {
    sessionStorage.clear();
    jest.useFakeTimers();
    jest.setSystemTime(new Date('2026-10-07T12:00:00Z'));
  });
  afterEach(() => {
    jest.useRealTimers();
  });

  it('lưu rồi đọc ra', () => {
    savePendingChat('Kể chuyện Hồ Gươm');
    expect(getPendingChat()).toBe('Kể chuyện Hồ Gươm');
  });

  it('quá 30 phút thì bị xoá và trả null', () => {
    savePendingChat('câu hỏi');
    jest.setSystemTime(new Date('2026-10-07T12:31:00Z'));
    expect(getPendingChat()).toBeNull();
    expect(sessionStorage.getItem('vitale:pendingChat')).toBeNull();
  });

  it('clear xoá hẳn', () => {
    savePendingChat('x'); clearPendingChat(); expect(getPendingChat()).toBeNull();
  });

  it('JSON hỏng ⇒ null, không ném ném', () => {
    sessionStorage.setItem('vitale:pendingChat', 'not json');
    expect(getPendingChat()).toBeNull();
  });
});