import { render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';

let mockQuota: Record<string, unknown> = {};
jest.mock('../../../context/ChatContext', () => ({
  useChat: () => ({ quota: mockQuota, refreshQuota: jest.fn() }),
}));
jest.mock('../../../context/LanguageContext', () => ({
  useLanguage: () => ({ language: 'vi' }),
}));

import { GuestQuotaBanner } from '../GuestQuotaBanner';

const base = { remaining: 2, limit: 3, used: 1, windowResetsAt: null };

it('tài khoản thường: có link "Nâng cấp Premium" ngay khi còn lượt', () => {
  mockQuota = { ...base, mode: 'member_trial', isPremium: false };
  render(<GuestQuotaBanner />);
  expect(screen.getByRole('link', { name: 'Nâng cấp Premium' })).toHaveAttribute('href', '/vi/premium');
});

it('đã Premium / có búp bê: không mời nâng cấp', () => {
  mockQuota = { ...base, limit: 30, mode: 'premium', isPremium: true };
  render(<GuestQuotaBanner />);
  expect(screen.queryByRole('link', { name: 'Nâng cấp Premium' })).not.toBeInTheDocument();
});
