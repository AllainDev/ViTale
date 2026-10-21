import { render, screen, fireEvent } from '@testing-library/react';
import { QuotaExhaustedModal } from '../QuotaExhaustedModal';
import type { QuotaStatus } from '@/lib/api/quota';

// F-044 fix: Modal dùng project i18n qua useLanguage()/tr() thay vì next-intl.
// jest không resolve @/ alias, dùng relative path.
jest.mock('../../../context/LanguageContext', () => ({
  useLanguage: () => ({ language: 'vi', setLanguage: () => {}, isLoaded: true }),
}));

// UnlockGuide (gsap + AuthContext) đã có test riêng.
jest.mock('../../dolls/UnlockGuide', () => ({ __esModule: true, default: () => <div data-testid="unlock-guide" /> }));

const mockStatus: QuotaStatus = {
  used: 10,
  limit: 10,
  remaining: 0,
  windowStartedAt: null,
  windowResetsAt: null,
  isPremium: false,
  isRegistered: true,
  isAnonymous: false,
};

const renderModal = (status: QuotaStatus, onClose = () => {}, onUpgrade = () => {}) =>
  render(<QuotaExhaustedModal status={status} onClose={onClose} onUpgrade={onUpgrade} />);

describe('QuotaExhaustedModal', () => {
  it('calls onUpgrade when upgrade button clicked', () => {
    const onUpgrade = jest.fn();
    renderModal(mockStatus, () => {}, onUpgrade);
    fireEvent.click(screen.getByText('Nâng cấp Premium'));
    expect(onUpgrade).toHaveBeenCalled();
  });

  it('calls onClose when later button clicked', () => {
    const onClose = jest.fn();
    renderModal(mockStatus, onClose);
    fireEvent.click(screen.getByText('Để sau'));
    expect(onClose).toHaveBeenCalled();
  });

  it('không còn nút "Xin lời chào"', () => {
    renderModal(mockStatus);
    expect(screen.queryByText(/lời chào/i)).toBeNull();
  });

  it('tài khoản thường hết lượt ⇒ hình động mở khoá + nút nâng cấp, không nhãn "Đã mở khoá"', () => {
    renderModal(mockStatus);
    expect(screen.getByRole('heading', { name: 'Bạn đã hết lượt trò chuyện' })).toBeInTheDocument();
    expect(screen.getByTestId('unlock-guide')).toBeInTheDocument();
    expect(screen.queryByText('Đã mở khoá Premium')).toBeNull();
  });

  it('Premium / chủ búp bê hết lượt ⇒ màn riêng: "Đã mở khoá Premium", không hình động, không nút mua', () => {
    const onClose = jest.fn();
    renderModal({ ...mockStatus, limit: 30, isPremium: true }, onClose);
    expect(screen.getByRole('heading', { name: 'Tạm nghỉ một chút nhé' })).toBeInTheDocument();
    expect(screen.getByText('Đã mở khoá Premium')).toBeInTheDocument();
    expect(screen.getByText(/Bạn đã dùng hết 30 câu/)).toBeInTheDocument();
    expect(screen.queryByTestId('unlock-guide')).toBeNull();
    expect(screen.queryByText('Nâng cấp Premium')).toBeNull();
    fireEvent.click(screen.getByText('Hẹn gặp lại'));
    expect(onClose).toHaveBeenCalled();
  });

  it('V4-004: số câu búp bê mở lấy từ API (premiumLimit); chưa có ⇒ câu chung, không hứa con số', () => {
    const { unmount } = renderModal({ ...mockStatus, premiumLimit: 30 });
    expect(screen.getByText(/Mở khoá 30 câu mỗi ngày/)).toBeInTheDocument();
    unmount();
    renderModal(mockStatus);
    expect(screen.getByText(/Quét mã QR trên thẻ câu chuyện để trò chuyện tiếp/)).toBeInTheDocument();
    expect(screen.queryByText(/premiumLimit|Mở khoá \d+ câu/)).toBeNull();
  });

  it('Escape ⇒ đóng', () => {
    const onClose = jest.fn();
    renderModal(mockStatus, onClose);
    fireEvent.keyDown(window, { key: 'Escape' });
    expect(onClose).toHaveBeenCalled();
  });
});
