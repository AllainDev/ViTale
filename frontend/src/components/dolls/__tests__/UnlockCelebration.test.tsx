import { act, fireEvent, render, screen } from '@testing-library/react';
import '@testing-library/jest-dom';
import UnlockCelebration, { type CelebrationVariant } from '../UnlockCelebration';

const setReducedMotion = (reduce: boolean) => {
  window.matchMedia = jest.fn((q: string) => ({
    matches: reduce && q.includes('prefers-reduced-motion'), media: q, addEventListener: jest.fn(), removeEventListener: jest.fn(),
  })) as unknown as typeof window.matchMedia;
};

const renderIt = (props: Partial<Parameters<typeof UnlockCelebration>[0]> = {}) => {
  const onContinue = jest.fn();
  render(<UnlockCelebration variant="qr" language="vi" name="Nàng Tấm" imageUrl="/images/x.webp" onContinue={onContinue} {...props} />);
  return onContinue;
};
const chatButton = () => screen.queryByRole('button', { name: 'Trò chuyện với Nàng Tấm' });

beforeEach(() => {
  jest.useFakeTimers();
  setReducedMotion(false);
});
afterEach(() => jest.useRealTimers());

describe('UnlockCelebration (V4-19)', () => {
  it.each<[CelebrationVariant, 'vi' | 'en', string]>([
    ['qr', 'vi', 'Búp bê của bạn đã được mở khoá'],
    ['qr', 'en', 'Your doll is unlocked'],
    ['qr-owned', 'vi', 'Búp bê này đã có trong bộ sưu tập của bạn.'],
    ['online', 'vi', 'Premium đến 14/11/2026'],
    ['online', 'en', 'Premium until 14/11/2026'],
  ])('%s · %s ⇒ dòng phụ đúng', (variant, language, text) => {
    renderIt({ variant, language, premiumUntil: '2026-11-14T03:00:00Z' });
    act(() => { jest.advanceTimersByTime(1400); });
    expect(screen.getByRole('status')).toHaveTextContent(language === 'vi' ? 'Chúc mừng!' : 'Congratulations!');
    expect(screen.getByRole('status')).toHaveTextContent(text);
  });

  it('chạy hết kịch bản: chữ vào vùng status ở 1,4 s; nút ở 3 s và nhận focus', () => {
    renderIt();
    expect(screen.getByRole('status')).toBeEmptyDOMElement();
    expect(chatButton()).toBeNull();
    act(() => { jest.advanceTimersByTime(1400); });
    expect(screen.getByRole('status')).toHaveTextContent('Chúc mừng!');
    expect(chatButton()).toBeNull();
    act(() => { jest.advanceTimersByTime(1600); });
    expect(chatButton()).toHaveFocus();
  });

  it('giảm chuyển động ⇒ nút có ngay', () => {
    setReducedMotion(true);
    renderIt();
    expect(chatButton()).toBeInTheDocument();
    act(() => { jest.advanceTimersByTime(50); });
    expect(screen.getByRole('status')).toHaveTextContent('Chúc mừng!');
  });

  it('chạm ⇒ nhảy khung cuối', () => {
    renderIt();
    fireEvent.click(screen.getByTestId('unlock-celebration'));
    expect(chatButton()).toBeInTheDocument();
    expect(screen.getByRole('status')).toHaveTextContent('Chúc mừng!');
  });

  it('Esc ⇒ nhảy khung cuối; Esc lần nữa ⇒ đóng (khi có onClose)', () => {
    const onClose = jest.fn();
    renderIt({ onClose });
    fireEvent.keyDown(window, { key: 'Escape' });
    expect(chatButton()).toBeInTheDocument();
    expect(onClose).not.toHaveBeenCalled();
    fireEvent.keyDown(window, { key: 'Escape' });
    expect(onClose).toHaveBeenCalledTimes(1);
    fireEvent.click(screen.getByRole('button', { name: 'Đóng' }));
    expect(onClose).toHaveBeenCalledTimes(2);
  });

  it('nút cuối gọi onContinue; không có onClose ⇒ không có nút Đóng', () => {
    const onContinue = renderIt();
    act(() => { jest.advanceTimersByTime(3000); });
    expect(screen.queryByRole('button', { name: 'Đóng' })).toBeNull();
    fireEvent.click(chatButton()!);
    expect(onContinue).toHaveBeenCalledTimes(1);
  });
});
