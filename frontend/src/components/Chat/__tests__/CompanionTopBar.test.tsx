import { render, screen, fireEvent } from '@testing-library/react';
import '@testing-library/jest-dom';
import { CompanionTopBar } from '../CompanionTopBar';
import { isVoiceMuted } from '../../../lib/tts';

describe('CompanionTopBar', () => {
  it('renders hamburger; theme toggle now lives in the site header', () => {
    render(<CompanionTopBar onHistoryClick={jest.fn()} />);
    expect(screen.getByTestId('hamburger-button')).toBeInTheDocument();
    expect(screen.queryByTestId('theme-toggle')).not.toBeInTheDocument();
  });

  it('calls onHistoryClick when hamburger pressed', () => {
    const onHistoryClick = jest.fn();
    render(<CompanionTopBar onHistoryClick={onHistoryClick} />);
    fireEvent.click(screen.getByTestId('hamburger-button'));
    expect(onHistoryClick).toHaveBeenCalledTimes(1);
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
