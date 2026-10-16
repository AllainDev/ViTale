import { act, fireEvent, render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import PremiumQrPanel from '../PremiumQrPanel';

const mockGetOrder = jest.fn();
jest.mock('../../../lib/payments', () => {
  const actual = jest.requireActual('../../../lib/payments');
  return { ...actual, getOrder: (code: string) => mockGetOrder(code) };
});

const CODE = 'VTLABCDEFGH';
const state = (status: string) => ({ code: CODE, provider: 'sepay', status, premiumUntil: status === 'paid' ? '2026-11-14T03:00:00Z' : null });
let hidden = false;
const setHidden = (v: boolean) => { hidden = v; document.dispatchEvent(new Event('visibilitychange')); };
const advance = (ms: number) => act(async () => { await jest.advanceTimersByTimeAsync(ms); });

const renderPanel = (onPaid = jest.fn()) => {
  render(<PremiumQrPanel lang="vi" onPaid={onPaid} order={{
    code: CODE, amount: 100000, bankName: 'MB Bank', accountNo: '0123456789', accountName: 'NGUYEN VAN A', content: CODE,
    qrImageUrl: `https://vietqr.app/img?acc=0123456789&bank=MBBank&amount=100000&des=${CODE}&template=compact`,
    expiresAt: new Date(Date.now() + 30 * 60_000).toISOString(),
  }} />);
  return onPaid;
};

beforeAll(() => Object.defineProperty(document, 'hidden', { configurable: true, get: () => hidden }));
beforeEach(() => {
  jest.useFakeTimers();
  mockGetOrder.mockReset().mockResolvedValue(state('pending'));
  hidden = false;
});
afterEach(() => jest.useRealTimers());

describe('PremiumQrPanel (V4-18)', () => {
  it('hiện đủ thông tin chuyển khoản + người nhận', () => {
    renderPanel();
    expect(screen.getByRole('img', { name: /Mã QR chuyển khoản 100\.000\s₫ tới MB Bank/ })).toHaveAttribute('src', expect.stringContaining('des=VTLABCDEFGH'));
    expect(screen.getByText('Giữ nguyên nội dung chuyển khoản')).toBeInTheDocument();
    expect(screen.getByText('Người nhận: NGUYEN VAN A (tài khoản nhận thanh toán của ViTale)')).toBeInTheDocument();
    expect(screen.getByText('Còn 30:00')).toBeInTheDocument();
  });

  it('hỏi mỗi 3 giây; tab ẩn ⇒ ngừng; hiện lại ⇒ hỏi tiếp', async () => {
    renderPanel();
    await advance(9000);
    expect(mockGetOrder).toHaveBeenCalledTimes(3);
    setHidden(true);
    await advance(30_000);
    expect(mockGetOrder).toHaveBeenCalledTimes(3);
    setHidden(false);
    await advance(3000);
    expect(mockGetOrder).toHaveBeenCalledTimes(4);
  });

  it('paid ⇒ ngừng hẳn + gọi hiệu ứng 1 lần', async () => {
    const onPaid = renderPanel();
    await advance(3000);
    mockGetOrder.mockResolvedValue(state('paid'));
    await advance(3000);
    expect(onPaid).toHaveBeenCalledTimes(1);
    expect(onPaid).toHaveBeenCalledWith(state('paid'));
    const calls = mockGetOrder.mock.calls.length;
    await advance(30_000);
    expect(mockGetOrder).toHaveBeenCalledTimes(calls);
  });

  it('quá 30 phút ⇒ ngừng hỏi, hiện nút kiểm tra lại (+5 phút)', async () => {
    renderPanel();
    await advance(3000);
    // Đồng hồ nhảy 30 phút (như máy ngủ) — các timer chạy tiếp từ mốc mới.
    jest.setSystemTime(Date.now() + 30 * 60_000);
    await advance(3000);
    const btn = screen.getByRole('button', { name: 'Tôi đã chuyển khoản — kiểm tra lại' });
    expect(screen.getByText(/gửi phiếu Hỗ trợ tài khoản kèm mã VTLABCDEFGH/)).toBeInTheDocument();
    const calls = mockGetOrder.mock.calls.length;
    await advance(30_000);
    expect(mockGetOrder).toHaveBeenCalledTimes(calls);

    fireEvent.click(btn);
    await advance(6000);
    expect(mockGetOrder).toHaveBeenCalledTimes(calls + 2);
    jest.setSystemTime(Date.now() + 5 * 60_000);
    await advance(3000);
    expect(screen.getByRole('button', { name: 'Tôi đã chuyển khoản — kiểm tra lại' })).toBeInTheDocument();
  });
});
