import { render, screen } from '@testing-library/react';
import { QuotaIndicator } from '../QuotaIndicator';
import type { QuotaStatus } from '@/lib/api/quota';

// F-044 fix: QuotaIndicator dùng project i18n qua useLanguage()/tr() thay vì
// next-intl. Mock useLanguage để trả về 'vi' (locale mặc định trong test).
// jest không resolve @/ alias, dùng relative path.
jest.mock('../../../context/LanguageContext', () => ({
  useLanguage: () => ({ language: 'vi', setLanguage: () => {}, isLoaded: true }),
}));

const mockStatus: QuotaStatus = {
  used: 3,
  limit: 10,
  remaining: 7,
  windowStartedAt: '2026-10-07T00:00:00Z',
  windowResetsAt: new Date(Date.now() + 3_600_000).toISOString(),
  isPremium: false,
  isRegistered: true,
  isAnonymous: false,
};

describe('QuotaIndicator', () => {
  it('renders used/limit when status present', () => {
    render(<QuotaIndicator status={mockStatus} />);
    // vi.ts template: "{used} / {limit} câu hôm nay"
    expect(screen.getByTestId('quota-indicator')).toHaveTextContent('3 / 10');
  });

  it('renders premium badge when isPremium', () => {
    render(<QuotaIndicator status={{ ...mockStatus, isPremium: true }} />);
    expect(screen.getByText('Premium')).toBeInTheDocument();
  });

  it('renders nothing when status null', () => {
    const { container } = render(<QuotaIndicator status={null} />);
    expect(container.firstChild).toBeNull();
  });
});