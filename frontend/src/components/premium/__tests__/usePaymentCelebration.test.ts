import { renderHook, waitFor } from '@testing-library/react';
import { UNSEEN_CHECKED_KEY, usePaymentCelebration } from '../usePaymentCelebration';

const mockGetUnseen = jest.fn();
const mockMarkSeen = jest.fn();
jest.mock('../../../lib/payments', () => ({
  getUnseen: () => mockGetUnseen(),
  markSeen: (c: string) => mockMarkSeen(c),
}));

const order = { code: 'VTLABCDEFGH', provider: 'sepay', status: 'paid', premiumUntil: '2026-11-14T03:00:00Z' };

beforeEach(() => {
  jest.clearAllMocks();
  sessionStorage.clear();
  mockMarkSeen.mockResolvedValue(undefined);
});

describe('usePaymentCelebration (V4-18)', () => {
  it('đăng nhập ⇒ có đơn chưa chiếu ⇒ trả đơn + ghi seen; lần mở sau trong phiên không hỏi lại', async () => {
    mockGetUnseen.mockResolvedValue(order);
    const { result } = renderHook(() => usePaymentCelebration(true));
    await waitFor(() => expect(result.current.order).toEqual(order));
    expect(mockMarkSeen).toHaveBeenCalledWith('VTLABCDEFGH');
    expect(sessionStorage.getItem(UNSEEN_CHECKED_KEY)).toBe('1');

    renderHook(() => usePaymentCelebration(true));
    expect(mockGetUnseen).toHaveBeenCalledTimes(1);
  });

  it('chưa đăng nhập ⇒ không hỏi; lỗi API ⇒ im lặng', async () => {
    renderHook(() => usePaymentCelebration(false));
    expect(mockGetUnseen).not.toHaveBeenCalled();

    mockGetUnseen.mockRejectedValue(new Error('500'));
    const { result } = renderHook(() => usePaymentCelebration(true));
    await waitFor(() => expect(mockGetUnseen).toHaveBeenCalled());
    expect(result.current.order).toBeNull();
  });
});
