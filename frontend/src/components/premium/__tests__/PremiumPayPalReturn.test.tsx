import { act, fireEvent, render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import PremiumPayPalReturn from '../PremiumPayPalReturn';
import { ApiError } from '../../../lib/api';

const mockCapture = jest.fn();
const mockGetOrder = jest.fn();
jest.mock('../../../lib/payments', () => {
  const actual = jest.requireActual('../../../lib/payments');
  return { ...actual, capturePayPal: (c: string) => mockCapture(c), getOrder: (c: string) => mockGetOrder(c) };
});

const CODE = 'VTLABCDEFGH';
const state = (status: string) => ({ code: CODE, provider: 'paypal', status, premiumUntil: null });
const advance = (ms: number) => act(async () => { await jest.advanceTimersByTimeAsync(ms); });

beforeEach(() => {
  jest.useFakeTimers();
  mockCapture.mockReset();
  mockGetOrder.mockReset();
});
afterEach(() => jest.useRealTimers());

describe('PremiumPayPalReturn (V4-18, mục 7.5)', () => {
  it('capture paid ⇒ onPaid', async () => {
    mockCapture.mockResolvedValue(state('paid'));
    const onPaid = jest.fn();
    render(<PremiumPayPalReturn code={CODE} lang="vi" onPaid={onPaid} onRetry={jest.fn()} />);
    await advance(0);
    expect(mockCapture).toHaveBeenCalledWith(CODE);
    expect(onPaid).toHaveBeenCalledWith(state('paid'));
  });

  it('pending mãi ⇒ hỏi 3 giây/lần, sau 2 phút báo "PayPal đang xử lý" và ngừng', async () => {
    mockCapture.mockResolvedValue(state('pending'));
    mockGetOrder.mockResolvedValue(state('pending'));
    render(<PremiumPayPalReturn code={CODE} lang="vi" onPaid={jest.fn()} onRetry={jest.fn()} />);
    expect(screen.getByText('Đang xác nhận thanh toán…')).toBeInTheDocument();
    await advance(60_000);
    expect(mockGetOrder).toHaveBeenCalledTimes(20);
    await advance(63_000);
    expect(screen.getByText('PayPal đang xử lý, bạn sẽ nhận email khi xong.')).toBeInTheDocument();
    const calls = mockGetOrder.mock.calls.length;
    await advance(30_000);
    expect(mockGetOrder).toHaveBeenCalledTimes(calls);
  });

  it('capture lỗi server / mất mạng ⇒ không báo thất bại, hỏi lại tới khi paid (tránh mua 2 lần)', async () => {
    mockCapture.mockRejectedValue(new ApiError(502, 'down'));
    mockGetOrder.mockRejectedValueOnce(new TypeError('Failed to fetch')).mockResolvedValue(state('paid'));
    const onPaid = jest.fn();
    render(<PremiumPayPalReturn code={CODE} lang="vi" onPaid={onPaid} onRetry={jest.fn()} />);
    await advance(0);
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    await advance(6_000);
    expect(onPaid).toHaveBeenCalledWith(state('paid'));
  });

  it('failed ⇒ thông báo + "Thử lại"', async () => {
    mockCapture.mockResolvedValue(state('failed'));
    const onRetry = jest.fn();
    render(<PremiumPayPalReturn code={CODE} lang="vi" onPaid={jest.fn()} onRetry={onRetry} />);
    await advance(0);
    expect(screen.getByRole('alert')).toHaveTextContent('Thanh toán chưa thành công.');
    fireEvent.click(screen.getByRole('button', { name: 'Thử lại' }));
    expect(onRetry).toHaveBeenCalled();
  });
});
