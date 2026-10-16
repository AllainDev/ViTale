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

describe('QuotaExhaustedModal', () => {
  it('calls onUpgrade when upgrade button clicked', () => {
    const onUpgrade = jest.fn();
    render(
      <QuotaExhaustedModal
        status={mockStatus}
        onClose={() => {}}
        onUpgrade={onUpgrade}
        onAskGreeting={async () => {}}
      />
    );
    // vi.ts template: "Nâng cấp Premium"
    fireEvent.click(screen.getByText('Nâng cấp Premium'));
    expect(onUpgrade).toHaveBeenCalled();
  });

  it('calls onClose when later button clicked', () => {
    const onClose = jest.fn();
    render(
      <QuotaExhaustedModal
        status={mockStatus}
        onClose={onClose}
        onUpgrade={() => {}}
        onAskGreeting={async () => {}}
      />
    );
    // vi.ts template: "Để sau"
    fireEvent.click(screen.getByText('Để sau'));
    expect(onClose).toHaveBeenCalled();
  });
  it('hides upgrade for Premium users (they already have the higher limit)', () => {
    render(
      <QuotaExhaustedModal
        status={{ ...mockStatus, isPremium: true }}
        onClose={() => {}}
        onUpgrade={() => {}}
        onAskGreeting={async () => {}}
      />
    );
    expect(screen.queryByText('Nâng cấp Premium')).toBeNull();
  });
  it('V3-15: tài khoản thường hết lượt ⇒ mời quét QR + hướng dẫn mở khoá; Premium ⇒ hẹn lượt mới, không hướng dẫn', () => {
    const { unmount } = render(
      <QuotaExhaustedModal status={mockStatus} onClose={() => {}} onUpgrade={() => {}} onAskGreeting={async () => {}} />
    );
    expect(screen.getByRole('heading', { name: 'Quét mã QR trên thẻ câu chuyện để trò chuyện tiếp' })).toBeInTheDocument();
    expect(screen.getByTestId('unlock-guide')).toBeInTheDocument();
    unmount();
    render(
      <QuotaExhaustedModal status={{ ...mockStatus, isPremium: true }} onClose={() => {}} onUpgrade={() => {}} onAskGreeting={async () => {}} />
    );
    expect(screen.getByRole('heading', { name: 'Hết lượt hỏi hôm nay' })).toBeInTheDocument();
    expect(screen.queryByTestId('unlock-guide')).toBeNull();
  });

  it('V4-004: số câu búp bê mở lấy từ API (premiumLimit); chưa có ⇒ câu chung, không hứa con số', () => {
    const { unmount } = render(
      <QuotaExhaustedModal status={{ ...mockStatus, premiumLimit: 30 }} onClose={() => {}} onUpgrade={() => {}} onAskGreeting={async () => {}} />
    );
    expect(screen.getByText(/Mỗi búp bê ViTale mở 30 câu mỗi ngày/)).toBeInTheDocument();
    unmount();
    render(<QuotaExhaustedModal status={mockStatus} onClose={() => {}} onUpgrade={() => {}} onAskGreeting={async () => {}} />);
    expect(screen.getByText(/Bạn đã dùng hết 10 câu hỏi hôm nay/)).toBeInTheDocument();
    expect(screen.queryByText(/premiumLimit|búp bê ViTale mở/)).toBeNull();
  });

  it('Escape ⇒ đóng', () => {
    const onClose = jest.fn();
    render(<QuotaExhaustedModal status={mockStatus} onClose={onClose} onUpgrade={() => {}} onAskGreeting={async () => {}} />);
    fireEvent.keyDown(window, { key: 'Escape' });
    expect(onClose).toHaveBeenCalled();
  });
});