import { act, fireEvent, render, screen, waitFor } from '@testing-library/react';
import '@testing-library/jest-dom';
import PremiumScreen from '../PremiumScreen';
import { ApiError } from '../../../lib/api';

const mockPay = {
  getOffer: jest.fn(),
  createPayPalOrder: jest.fn(),
  createQrOrder: jest.fn(),
  cancelPayPal: jest.fn(),
};
jest.mock('../../../lib/payments', () => {
  const actual = jest.requireActual('../../../lib/payments');
  return {
    ...actual,
    getOffer: () => mockPay.getOffer(),
    createPayPalOrder: (...a: unknown[]) => mockPay.createPayPalOrder(...a),
    createQrOrder: (...a: unknown[]) => mockPay.createQrOrder(...a),
    cancelPayPal: (...a: unknown[]) => mockPay.cancelPayPal(...a),
  };
});
jest.mock('../../../context/LanguageContext', () => ({ useLanguage: () => ({ language: 'vi' }) }));
jest.mock('../../../context/AuthContext', () => ({ useAuth: () => ({ user: { id: 't1', email: 'a@b.c', isRegistered: true } }) }));
const assign = jest.fn();
jest.mock('../../dolls/PendingClaimRunner', () => ({ navigateTo: (url: string) => assign(url) }));
jest.mock('../../dolls/UnlockCelebration', () => ({ __esModule: true, default: () => <div data-testid="unlock" /> }));

const offer = (o: object = {}) => ({
  enabled: true, priceUsd: '4.99', priceVnd: 100000, days: 30, eligible: true, reason: null, premiumUntil: null, premiumDailyLimit: 42, ...o,
});
const setActiveScreen = jest.fn();
const renderScreen = () => render(<PremiumScreen setActiveScreen={setActiveScreen} />);

beforeEach(() => {
  jest.clearAllMocks();
  window.history.pushState(null, '', '/vi/premium');
});

describe('PremiumScreen (V4-18)', () => {
  it.each([
    ['tắt', () => mockPay.getOffer.mockResolvedValue(offer({ enabled: false, eligible: false }))],
    ['API lỗi', () => mockPay.getOffer.mockRejectedValue(new ApiError(404, 'x', 'NOT_FOUND'))],
  ])('%s ⇒ "sẽ sớm có mặt" + Liên hệ, không nút mua', async (_, arrange) => {
    arrange();
    renderScreen();
    expect(await screen.findByText('Premium sẽ sớm có mặt')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /PayPal/ })).not.toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Liên hệ' }));
    expect(setActiveScreen).toHaveBeenCalledWith('contact');
  });

  it('chưa đăng nhập ⇒ "Đăng nhập để mua" (sang màn đăng nhập, Canvas gắn returnTo)', async () => {
    mockPay.getOffer.mockResolvedValue(offer({ eligible: false, reason: 'LOGIN_REQUIRED' }));
    renderScreen();
    fireEvent.click(await screen.findByRole('button', { name: 'Đăng nhập để mua' }));
    expect(setActiveScreen).toHaveBeenCalledWith('auth');
  });

  it('email chưa xác minh ⇒ hướng dẫn + nút gửi lại', async () => {
    mockPay.getOffer.mockResolvedValue(offer({ eligible: false, reason: 'EMAIL_UNVERIFIED' }));
    renderScreen();
    expect(await screen.findByText('Xác minh email để mua')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Gửi lại email xác minh' })).toBeEnabled();
  });

  it('có búp bê ⇒ "Premium vĩnh viễn", không nút mua', async () => {
    mockPay.getOffer.mockResolvedValue(offer({ eligible: false, reason: 'OWNS_DOLL' }));
    renderScreen();
    expect(await screen.findByText('Bạn đã có búp bê — Premium vĩnh viễn')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /PayPal/ })).not.toBeInTheDocument();
  });

  it('đủ điều kiện: số câu lấy từ API; chưa tick ⇒ 2 nút khoá; tick ⇒ PayPal tạo đơn rồi chuyển trang', async () => {
    mockPay.getOffer.mockResolvedValue(offer({ premiumUntil: '2026-11-14T03:00:00Z' }));
    mockPay.createPayPalOrder.mockResolvedValue({ code: 'VTLABCDEFGH', approveUrl: 'https://www.sandbox.paypal.com/checkoutnow?token=X' });
    renderScreen();

    expect(await screen.findByText('Hỏi Nàng Tấm tới 42 câu mỗi ngày trong 30 ngày.')).toBeInTheDocument();
    expect(screen.getByText('Premium đến 14/11/2026 — mua thêm để cộng 30 ngày.')).toBeInTheDocument();
    const paypal = screen.getByRole('button', { name: 'PayPal · 4.99 USD' });
    const qr = screen.getByRole('button', { name: /Chuyển khoản QR · 100\.000/ });
    expect(paypal).toBeDisabled();
    expect(qr).toBeDisabled();
    // V4-21: link điều khoản ngay dưới ô đồng ý
    expect(screen.getByRole('link', { name: 'Xem điều khoản Premium & hoàn tiền' })).toHaveAttribute('href', '/terms#premium');

    fireEvent.click(screen.getByRole('checkbox', { name: /Tôi muốn dùng Premium ngay/ }));
    expect(qr).toBeEnabled();
    fireEvent.click(paypal);
    await waitFor(() => expect(assign).toHaveBeenCalledWith('https://www.sandbox.paypal.com/checkoutnow?token=X'));
    expect(mockPay.createPayPalOrder).toHaveBeenCalledWith(true, 'vi');

    // Back từ PayPal (trang khôi phục từ bfcache) ⇒ nút không kẹt "Đang xử lý…".
    expect(screen.getByRole('button', { name: 'Đang xử lý…' })).toBeDisabled();
    act(() => { window.dispatchEvent(Object.assign(new Event('pageshow'), { persisted: true })); });
    expect(screen.getByRole('button', { name: 'PayPal · 4.99 USD' })).toBeEnabled();
  });

  it('PayPal lỗi ⇒ câu thân thiện, không lộ chuỗi server', async () => {
    mockPay.getOffer.mockResolvedValue(offer());
    mockPay.createPayPalOrder.mockRejectedValue(new ApiError(502, 'upstream 503 at api-m.paypal.com', 'PAYMENT_PROVIDER_ERROR'));
    renderScreen();
    fireEvent.click(await screen.findByRole('checkbox'));
    fireEvent.click(screen.getByRole('button', { name: /PayPal/ }));
    expect(await screen.findByRole('alert')).toHaveTextContent('PayPal đang bận, vui lòng thử lại sau vài phút.');
    expect(screen.queryByText(/upstream/)).not.toBeInTheDocument();
    expect(assign).not.toHaveBeenCalled();
  });

  it('?cancelled=CODE ⇒ gọi huỷ, báo "Bạn đã huỷ thanh toán", bỏ query', async () => {
    window.history.pushState(null, '', '/vi/premium?cancelled=VTLABCDEFGH');
    mockPay.getOffer.mockResolvedValue(offer());
    mockPay.cancelPayPal.mockResolvedValue({});
    renderScreen();
    expect(await screen.findByText('Bạn đã huỷ thanh toán.')).toBeInTheDocument();
    expect(mockPay.cancelPayPal).toHaveBeenCalledWith('VTLABCDEFGH');
    expect(window.location.search).toBe('');
  });
});
