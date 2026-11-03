import { render, screen, fireEvent } from '@testing-library/react';
import '@testing-library/jest-dom';
import { CompanionTopBar } from '../CompanionTopBar';
import { isVoiceMuted } from '../../../lib/tts';

const useThemeMock = jest.fn(() => ({ theme: 'light', toggleTheme: jest.fn() }));

jest.mock('../../../context/ThemeContext', () => ({
  useTheme: () => useThemeMock(),
}));

describe('CompanionTopBar', () => {
  beforeEach(() => {
    useThemeMock.mockReturnValue({ theme: 'light', toggleTheme: jest.fn() });
  });

  it('renders hamburger and theme toggle', () => {
    render(<CompanionTopBar onHistoryClick={jest.fn()} />);
    expect(screen.getByTestId('hamburger-button')).toBeInTheDocument();
    expect(screen.getByTestId('theme-toggle')).toBeInTheDocument();
  });

  it('calls onHistoryClick when hamburger pressed', () => {
    const onHistoryClick = jest.fn();
    render(<CompanionTopBar onHistoryClick={onHistoryClick} />);
    fireEvent.click(screen.getByTestId('hamburger-button'));
    expect(onHistoryClick).toHaveBeenCalledTimes(1);
  });

  it('calls toggleTheme when toggle pressed', () => {
    const toggleTheme = jest.fn();
    useThemeMock.mockReturnValue({ theme: 'light', toggleTheme });
    render(<CompanionTopBar onHistoryClick={jest.fn()} />);
    fireEvent.click(screen.getByTestId('theme-toggle'));
    expect(toggleTheme).toHaveBeenCalledTimes(1);
  });

  it('shows moon icon when theme is dark', () => {
    useThemeMock.mockReturnValue({ theme: 'dark', toggleTheme: jest.fn() });
    render(<CompanionTopBar onHistoryClick={jest.fn()} />);
    const slider = screen.getByTestId('theme-toggle').querySelector('span');
    expect(slider?.getAttribute('style')).toContain('translateX(24px)');
  });

  it('nút loa bật / tắt giọng Nàng Tấm', () => {
    render(<CompanionTopBar onHistoryClick={jest.fn()} />);
    const btn = screen.getByTestId('voice-toggle');
    expect(btn).toHaveAttribute('aria-pressed', 'false');
    fireEvent.click(btn);
    expect(isVoiceMuted()).toBe(true);
    expect(btn).toHaveAttribute('aria-pressed', 'true');
    fireEvent.click(btn);
    expect(isVoiceMuted()).toBe(false);
    expect(btn).toHaveAttribute('aria-pressed', 'false');
  });
});
