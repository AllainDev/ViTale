import { render, screen, fireEvent } from '@testing-library/react';
import { QuotaExhaustedModal } from '../QuotaExhaustedModal';
import type { QuotaStatus } from '@/lib/api/quota';

// F-044 fix: Modal dùng project i18n qua useLanguage()/tr() thay vì next-intl.
// jest không resolve @/ alias, dùng relative path.
jest.mock('../../../context/LanguageContext', () => ({
  useLanguage: () => ({ language: 'vi', setLanguage: () => {}, isLoaded: true }),
}));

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
});